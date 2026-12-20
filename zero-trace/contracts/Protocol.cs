using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ZeroTrace.Contracts;

public sealed record Flags(bool Protected, bool System, bool Update, bool MsiVerified);
public sealed record AppSummary(string Id, string Name, string? Publisher, string? Version,
    string? InstallDate, string? EstimatedBytes, string SizeSource, string? InstallLocation,
    string Source, string Scope, string RegistryView, string Kind, Flags Flags, string[] Warnings);

public record Message(int V, string Type);
public sealed record Hello(int V, string Type) : Message(V, Type);
public sealed record Start(int V, string Type, string RequestId) : Message(V, Type);
public sealed record Cancel(int V, string Type, string RequestId, string JobId) : Message(V, Type);
public sealed record Accepted(int V, string Type, string RequestId, string JobId) : Message(V, Type);
public sealed record Rejected(int V, string Type, string RequestId, string Code) : Message(V, Type);
public sealed record Control(int V, string Type, string JobId) : Message(V, Type);
public sealed record Event<T>(int V, string Type, string JobId, long Seq, T Payload) : Message(V, Type);
public sealed record ProgressInfo(string Stage, int Done, int? Total);
public sealed record Items(AppSummary[] Entries);
public sealed record Warning(string Code, string Source);
public sealed record Finished(string Status, int Count, string[] Coverage, string? Error);

public static class Protocol
{
    public const int MaxBytes = 1 << 20;
    public static string Id() => Guid.NewGuid().ToString("N");
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        MaxDepth = 12
    };

    public static string Encode(Message message) => JsonSerializer.Serialize(message, message.GetType(), Options);

    private static bool ValidId(string s) => s.Length == 32 && Guid.TryParseExact(s, "N", out var g) && g.ToString("N") == s;
    private static bool Strings(string[] s) => s.Length <= 100 && s.All(x => x != null);
    private static bool ValidApp(AppSummary a) => a != null && ValidId(a.Id) && a.Source == "Registry" &&
        a.Scope is "HKCU" or "HKLM" && a.RegistryView is "32" or "64" && Strings(a.Warnings) &&
        a.SizeSource is "Registry" or "Unknown" &&
        (a.EstimatedBytes == null || Regex.IsMatch(a.EstimatedBytes, "^[0-9]+$"));

    public static Message Parse(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes) throw new JsonException();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            !doc.RootElement.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String)
            throw new JsonException();
        T ReadAs<T>() where T : Message => doc.RootElement.Deserialize<T>(Options) ?? throw new JsonException();
        Event<T> ReadEvent<T>(Func<T, bool> check)
        {
            var e = ReadAs<Event<T>>();
            if (e.Seq <= 0 || !ValidId(e.JobId) || e.Payload == null || !check(e.Payload)) throw new JsonException();
            return e;
        }
        Message m = type.GetString() switch
        {
            "inventory.start" => ReadAs<Start>(),
            "inventory.cancel" => ReadAs<Cancel>(),
            "accepted" => ReadAs<Accepted>(),
            "rejected" => ReadAs<Rejected>(),
            "hello" => ReadAs<Hello>(),
            "scan" or "cancel" => ReadAs<Control>(),
            "progress" => ReadEvent<ProgressInfo>(p => p.Done >= 0 && p.Total is null or >= 0),
            "items" => ReadEvent<Items>(p => p.Entries.Length <= 100 && p.Entries.All(ValidApp)),
            "warning" => ReadEvent<Warning>(_ => true),
            "finished" => ReadEvent<Finished>(p => p.Count >= 0 && Strings(p.Coverage) &&
                p.Status is "Succeeded" or "Partial" or "Cancelled" or "Failed"),
            _ => throw new JsonException()
        };
        if (m.V != 1 || m switch
        {
            Start x => !ValidId(x.RequestId),
            Cancel x => !ValidId(x.RequestId) || !ValidId(x.JobId),
            Accepted x => !ValidId(x.RequestId) || !ValidId(x.JobId),
            Rejected x => !ValidId(x.RequestId),
            Control x => !ValidId(x.JobId),
            _ => false
        }) throw new JsonException();
        return m;
    }

    public static async Task Write(Stream stream, Message value, CancellationToken token)
    {
        var body = Encoding.UTF8.GetBytes(Encode(value));
        if (body.Length > MaxBytes) throw new InvalidDataException();
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, body.Length);
        await stream.WriteAsync(header, token);
        await stream.WriteAsync(body, token);
        await stream.FlushAsync(token);
    }

    public static async Task<Message> Read(Stream stream, CancellationToken token)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        var size = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (size is <= 0 or > MaxBytes) throw new InvalidDataException();
        var body = new byte[size];
        await stream.ReadExactlyAsync(body, token);
        return Parse(new UTF8Encoding(false, true).GetString(body));
    }
}
