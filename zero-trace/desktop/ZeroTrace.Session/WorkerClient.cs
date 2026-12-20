using System.Diagnostics;
using System.IO.Pipes;
using ZeroTrace.Contracts;

namespace ZeroTrace.Session;

public sealed class Sequence(string job)
{
    private long _next = 1;
    private readonly HashSet<string> _ids = [];
    public void Validate(Message m)
    {
        bool IsNext<T>(Event<T> e) => e.JobId == job && e.Seq == _next;
        if (!(m switch
        {
            Event<ProgressInfo> p => IsNext(p),
            Event<Warning> w => IsNext(w),
            Event<Items> i => IsNext(i) && i.Payload.Entries.All(a => _ids.Add(a.Id)),
            Event<Finished> f => IsNext(f) && (f.Payload.Status is "Failed" or "Cancelled" || f.Payload.Count == _ids.Count),
            _ => false
        })) throw new InvalidDataException();
        _next++;
    }
}

public static class WorkerClient
{
    public static async Task<Finished> Run(string executable, string job, Action<Message> push, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        using var tx = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.Inheritable);
        using var rx = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(executable)!
        };
        info.ArgumentList.Add(tx.GetClientHandleAsString());
        info.ArgumentList.Add(rx.GetClientHandleAsString());
        using var child = Process.Start(info) ?? throw new IOException();
        tx.DisposeLocalCopyOfClientHandle();
        rx.DisposeLocalCopyOfClientHandle();

        void Stop()
        {
            try { if (!child.HasExited) child.Kill(); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        }

        // Синхронные каналы Windows могут игнорировать отмену уже начатого чтения.
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var timeout = watchdog.Token.Register(Stop);
        // Дедлайн отмены независим от смены стадии hello → scan.
        using var deadline = new CancellationTokenSource();
        using var forceStop = deadline.Token.Register(Stop);
        using var onCancel = cancel.Register(() => deadline.CancelAfter(TimeSpan.FromSeconds(3)));
        try
        {
            if (await Protocol.Read(rx, default) is not Hello) throw new InvalidDataException();
            cancel.ThrowIfCancellationRequested();
            var sequence = new Sequence(job);
            watchdog.CancelAfter(TimeSpan.FromSeconds(90));
            await Protocol.Write(tx, new Control(1, "scan", job), default);
            using var registration = cancel.Register(() =>
            {
                try { Protocol.Write(tx, new Control(1, "cancel", job), default).GetAwaiter().GetResult(); }
                catch (IOException) { }
            });
            while (true)
            {
                var message = await Protocol.Read(rx, default);
                sequence.Validate(message);
                if (message is Event<Finished> end) return end.Payload;
                if (!cancel.IsCancellationRequested) push(message);
            }
        }
        catch (IOException) when (cancel.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancel);
        }
        finally
        {
            if (!child.HasExited && !child.WaitForExit(300)) Stop();
            await child.WaitForExitAsync();
        }
    }
}
