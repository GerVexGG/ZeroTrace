using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZeroTrace.Contracts;
using ZeroTrace.Session;

[TestClass]
public class SessionTests
{
    [TestMethod]
    public void ClosedBridge()
    {
        var start = Protocol.Encode(new Start(1,"inventory.start",Protocol.Id()));
        Assert.IsTrue(WebBridge.TryRead(WebBridge.Page, start, out _));
        Assert.IsFalse(WebBridge.TryRead("https://zt.local.bad/", start, out _));
        Assert.IsFalse(WebBridge.TryRead(WebBridge.Page, start.Replace("inventory.start","uninstall"), out _));
        Assert.IsFalse(WebBridge.TryRead(WebBridge.Page, Protocol.Encode(new Hello(1,"hello")), out _));
    }

    [TestMethod]
    public void RejectsOutOfOrder()
    {
        string job = Protocol.Id();
        var guard = new Sequence(job);
        var msg = new Event<ProgressInfo>(1,"progress",job,1,new("MSI",0,5));
        guard.Validate(msg);
        Assert.ThrowsExactly<InvalidDataException>(()=>guard.Validate(msg));
        Assert.ThrowsExactly<InvalidDataException>(()=>guard.Validate(msg with {Seq=3}));
        Assert.ThrowsExactly<InvalidDataException>(()=>guard.Validate(msg with {Seq=2,JobId=Protocol.Id()}));
    }

    [TestMethod,TestCategory("WindowsReadOnly")]
    public async Task WorkerRoundTrip()
    {
        var worker = Path.GetFullPath("../../../../../engine/ZeroTrace.Inventory/bin/" +
            new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name + "/net10.0-windows/ZeroTrace.Inventory.exe", AppContext.BaseDirectory);
        List<Message> events = [];
        var result = await WorkerClient.Run(worker, Protocol.Id(), events.Add, default).WaitAsync(TimeSpan.FromSeconds(15));
        Assert.IsTrue(result.Status is "Succeeded" or "Partial",result.Status);
        Assert.AreEqual(result.Count, events.OfType<Event<Items>>().Sum(x=>x.Payload.Entries.Length));
        Assert.IsTrue(result.Count > 0);
    }

    [TestMethod]
    public async Task CancelBusyAndReplay()
    {
        var log = new List<Message>();
        using var bridge = new WebBridge(log.Add, a=>a(), async (_, _, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new IOException();
        });
        var request = Protocol.Encode(new Start(1,"inventory.start",Protocol.Id()));
        var active = bridge.Receive(WebBridge.Page, request);
        var job = ((Accepted)log.Single()).JobId;
        await bridge.Receive(WebBridge.Page, request);
        await bridge.Receive(WebBridge.Page, Protocol.Encode(new Start(1,"inventory.start",Protocol.Id())));
        Assert.AreEqual(log[0],log[1]);
        Assert.AreEqual("Busy", ((Rejected)log[2]).Code);
        await bridge.Receive(WebBridge.Page, Protocol.Encode(new Cancel(1,"inventory.cancel",Protocol.Id(),job)));
        await active.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.AreEqual("Cancelled", log.OfType<Event<Finished>>().Single().Payload.Status);
    }

    [TestMethod]
    public async Task WorkerFailure()
    {
        var log = new List<Message>();
        using var bridge = new WebBridge(log.Add, a=>a(), (_,_,_)=>throw new IOException());
        await bridge.Receive(WebBridge.Page, Protocol.Encode(new Start(1,"inventory.start",Protocol.Id())));
        Assert.AreEqual("Failed",log.OfType<Event<Finished>>().Single().Payload.Status);
    }

    [TestMethod]
    public async Task CancelHungHandshake()
    {
        var config = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var path = Path.GetFullPath($"../../../../SlowWorker/bin/{config}/net10.0-windows/SlowWorker.exe", AppContext.BaseDirectory);
        Assert.IsTrue(File.Exists(path));
        using var cancel = new CancellationTokenSource();
        var worker = Task.Run(() => WorkerClient.Run(path, Protocol.Id(), _=>{}, cancel.Token));
        await Task.Delay(300);
        Assert.IsFalse(worker.IsCompleted);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        await cancel.CancelAsync();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async ()=>await worker);
        Assert.IsTrue(timer.Elapsed < TimeSpan.FromSeconds(4.5));
    }

    [TestMethod]
    public async Task CloseWaitsForWorker()
    {
        var log = new List<Message>();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = false;
        using var bridge = new WebBridge(log.Add, a=>a(), async (_,_,token) =>
        {
            started.SetResult();
            try { await Task.Delay(Timeout.Infinite,token); }
            finally { await Task.Delay(20); stopped = true; }
            throw new IOException();
        });
        var scan = bridge.Receive(WebBridge.Page,Protocol.Encode(new Start(1,"inventory.start",Protocol.Id())));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        await bridge.ShutdownAsync().WaitAsync(TimeSpan.FromSeconds(3));
        await scan;
        Assert.IsTrue(stopped);
        Assert.IsFalse(log.OfType<Event<Finished>>().Any());
    }

    [TestMethod]
    public async Task RetryIgnoresLateEventFromFailedWorker()
    {
        List<Message> log = [];
        Action? stale = null;
        using var bridge = new WebBridge(log.Add, a=>a(), (job, push, _) =>
        {
            if (stale == null)
            {
                stale = () => push(new Event<Warning>(1, "warning", job, 1, new("Old","MSI")));
                throw new IOException();
            }
            stale();
            return Task.FromResult(new Finished("Succeeded",0,[],null));
        });
        for (int i=0; i<2; i++)
            await bridge.Receive(WebBridge.Page, Protocol.Encode(new Start(1,"inventory.start",Protocol.Id())));
        Assert.AreEqual(4, log.Count);
        Assert.AreEqual("Failed", ((Event<Finished>)log[1]).Payload.Status);
        Assert.AreEqual("Succeeded", ((Event<Finished>)log[3]).Payload.Status);
        Assert.AreNotEqual(((Accepted)log[0]).JobId, ((Accepted)log[2]).JobId);
    }
}
