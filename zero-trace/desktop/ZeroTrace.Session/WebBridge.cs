using System.Text.Json;
using ZeroTrace.Contracts;

namespace ZeroTrace.Session;

// Управление сессией и отправка ответов всегда выполняются в потоке окна.
public sealed class WebBridge(Action<Message> send, Action<Action> dispatch,
    Func<string, Action<Message>, CancellationToken, Task<Finished>> run) : IDisposable
{
    public const string Page = "https://zt.local/index.html";
    private readonly Dictionary<string, Message> _responses = [];
    private CancellationTokenSource? _stop;
    private string? _job;
    private bool _closed;
    private TaskCompletionSource? _drained;
    public static bool TryRead(string source, string json, out Message? message)
    {
        message = null;
        if (source != Page || json.Length > 512) return false;
        try { message = Protocol.Parse(json); return message is Start or Cancel; }
        catch (JsonException) { return false; }
    }

    public async Task Receive(string source, string json)
    {
        if (_closed || !TryRead(source, json, out var request)) return;
        var id = request is Start s ? s.RequestId : ((Cancel)request!).RequestId;
        if (_responses.TryGetValue(id, out var previous)) { send(previous); return; }
        void Reply(Message response)
        {
            _responses[id] = response;
            send(response);
        }
        if (request is Cancel cancel)
        {
            if (_job != cancel.JobId || _stop == null) Reply(new Rejected(1, "rejected", id, "StaleJob"));
            else
            {
                Reply(new Accepted(1, "accepted", id, _job));
                await _stop.CancelAsync();
            }
            return;
        }
        if (_job != null) { Reply(new Rejected(1, "rejected", id, "Busy")); return; }

        using var stop = new CancellationTokenSource();
        _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _stop = stop;
        string job = _job = Protocol.Id();
        long sequence = 0;
        Reply(new Accepted(1, "accepted", id, job));
        void Forward(Message m) => dispatch(() =>
        {
            if (!_closed && !stop.IsCancellationRequested && _job == job)
            {
                sequence++;
                send(m);
            }
        });
        Finished result;
        try { result = await Task.Run(() => run(job, Forward, stop.Token)); }
        catch (Exception e)
        {
            result = new("Failed", 0, [], e is InvalidDataException or JsonException ? "ProtocolMismatch" : "WorkerUnavailable");
        }
        if (stop.IsCancellationRequested) result = new("Cancelled", 0, [], null);
        _job = null;
        _stop = null;
        _drained.TrySetResult();
        if (!_closed) send(new Event<Finished>(1, "finished", job, sequence + 1, result));
    }

    public async Task ShutdownAsync()
    {
        _closed = true;
        var pending = _drained?.Task;
        if (_stop != null) await _stop.CancelAsync();
        if (pending != null) await pending;
    }

    public void Dispose() => _ = ShutdownAsync();
}
