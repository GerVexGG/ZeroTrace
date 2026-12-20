using Bcu.ReadAdapter;
using System.IO.Pipes;
using System.Security.Principal;
using ZeroTrace.Contracts;

if (args.Length != 2 || new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
    return 2;

try
{
    using var input = new AnonymousPipeClientStream(PipeDirection.In, args[0]);
    using var output = new AnonymousPipeClientStream(PipeDirection.Out, args[1]);
    void Send(Message m) => Protocol.Write(output, m, default).GetAwaiter().GetResult();
    Send(new Hello(1, "hello"));
    if (await Protocol.Read(input, default) is not Control { Type: "scan" } start) return 3;
    var job = start.JobId;
    using var stop = new CancellationTokenSource();
    // Только этот поток читает канал после запуска. Закрытие хоста отменяет просмотр.
    _ = Task.Run(async () =>
    {
        try { await Protocol.Read(input, default); }
        catch (Exception) { /* Потеря связи также завершает задачу. */ }
        finally { await stop.CancelAsync(); }
    });
    long seq = 0;
    void Emit<T>(string type, T payload) => Send(new Event<T>(1, type, job, ++seq, payload));
    Finished outcome;
    try
    {
        var snapshot = RegistryInventory.Scan(new WindowsCatalog(), p => Emit("progress", p), stop.Token);
        if (snapshot.Skipped > 0) Emit("warning", new Warning("PartialRead", "Registry/MSI"));
        // При очень длинных полях ограничиваем как размер, так и число записей.
        void Batch(AppSummary[] entries)
        {
            stop.Token.ThrowIfCancellationRequested();
            var next = new Event<Items>(1, "items", job, seq + 1, new(entries));
            if (System.Text.Encoding.UTF8.GetByteCount(Protocol.Encode(next)) > Protocol.MaxBytes && entries.Length > 1)
            {
                Batch(entries[..(entries.Length / 2)]);
                Batch(entries[(entries.Length / 2)..]);
                return;
            }
            Send(next);
            seq++;
        }
        foreach (var batch in snapshot.Entries.Chunk(100)) Batch(batch);
        outcome = new(snapshot.Skipped > 0 ? "Partial" : "Succeeded", snapshot.Entries.Count,
            snapshot.Coverage.ToArray(), null);
    }
    catch (OperationCanceledException) { outcome = new("Cancelled", 0, [], null); }
    catch (Exception) { outcome = new("Failed", 0, [], "ReadError"); }
    Emit("finished", outcome);
    return 0;
}
catch (Exception) { return 4; }
