using Oathx.Rpc;

public sealed class ServerHarness : IDisposable
{
    readonly LocalServer server;
    readonly Dictionary<string, TaskCompletionSource<HomeServerReply>> waiting = new();
    readonly int owner = Environment.CurrentManagedThreadId;
    public int responses;

    public ServerHarness(string path, HeroData defaults, string legacy)
    {
        XNetRpc.Startup(new object[] { new RpcInterface() }, flag: XRpcSessionFlag.Local);
        XNetRpc.RegisterProtocol(this);
        server = new LocalServer(path, defaults, legacy);
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
    }

    public Task<HomeServerReply> Send(int characterId)
    {
        return Send(new ReqEnterHome {
            requestId = Guid.NewGuid().ToString("N"), characterId = characterId
        });
    }

    public Task<HomeServerReply> Send(ReqEnterHome request)
    {
        var completion = new TaskCompletionSource<HomeServerReply>();
        waiting.Add(request.requestId, completion);
        XRpc.EnterHome(request);

        return completion.Task;
    }

    public HomeServerReply Invoke(int characterId)
    {
        var task = Send(characterId);
        Pump(task);

        return task.GetAwaiter().GetResult();
    }

    [RpcServerCallClient(XRpcType.Tcp)]
    public void EnterHome(HomeServerReply reply)
    {
        if (Environment.CurrentManagedThreadId != owner)
            throw new Exception("Reply handler left the owner thread.");
        if (!waiting.Remove(reply.requestId, out var completion))
            throw new Exception("Duplicate or unknown request response.");

        responses++;
        completion.SetResult(reply);
    }

    public void RestoreLocalRoute()
    {
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
    }

    public void UpdateServer()
    {
        server.Update();
    }

    public void Pump(params Task<HomeServerReply>[] tasks)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (tasks.Any(task => !task.IsCompleted))
        {
            if (timer.Elapsed > TimeSpan.FromSeconds(10))
                throw new TimeoutException("Serialized RPC did not complete.");

            server.Update();
            XNetRpc.Update(0);
            Thread.Sleep(1);
        }
    }

    public void Dispose()
    {
        server.Dispose();
        XNetRpc.Update(0);
        XNetRpc.UnregisterProtocol(this);
        XNetRpc.DestroyServer(XRpcType.Tcp);
        XNetRpc.Shutdown();
    }
}
