using Oathx.Rpc;

public sealed class ServerHarness : IDisposable
{
    readonly LocalServer server;
    Action<int, HostResponse> hostReply;
    Action<int, LoginResponse> loginReply;
    readonly Dictionary<string, TaskCompletionSource<HomeServerReply>> waiting = new();
    readonly int owner = Environment.CurrentManagedThreadId;
    public int responses;
    public static readonly string accountId = Guid.NewGuid().ToString("N");
    public LoginResponse login;
    public static readonly int serverId = Config.Excel.loginServerConfig.Values.First(value => value.State != 2).ID;

    public ServerHarness(string path, HeroData defaults, string legacy, bool authenticate = true)
    {
        XNetRpc.Startup(new object[] { new RpcInterface() }, flag: XRpcSessionFlag.Local);
        XNetRpc.RegisterProtocol(this);
        var constants = (Dictionary<int, Config.Const>)Config.Excel.constConfig;
        var original = constants[Config.Excel.CONST_LOCAL_DATABASE_FILE];
        try
        {
            constants[Config.Excel.CONST_LOCAL_DATABASE_FILE] = Newtonsoft.Json.JsonConvert.DeserializeObject<Config.Const>(
                Newtonsoft.Json.JsonConvert.SerializeObject(new { ID = Config.Excel.CONST_LOCAL_DATABASE_FILE, Value = Path.GetFileName(path) }));
            server = new LocalServer(Path.GetDirectoryName(path));
        }
        finally { constants[Config.Excel.CONST_LOCAL_DATABASE_FILE] = original; }
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        if (authenticate)
            Authenticate();
    }

    public Task<HomeServerReply> Send(int characterId)
    {
        return Send(new ReqEnterHome {
            requestId = Guid.NewGuid().ToString("N"),
            pid = login?.pid ?? 0, serverId = login?.serverId ?? serverId, sessionToken = login?.sessionToken
        });
    }

    public Task<HomeServerReply> Send(ReqEnterHome request)
    {
        var completion = new TaskCompletionSource<HomeServerReply>();
        waiting.Add(request.requestId, completion);
        Rpc.EnterHome(request);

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

    public (int code, HostResponse reply) Host(ReqHost request)
    {
        var task = new TaskCompletionSource<(int code, HostResponse reply)>();
        var id = request.requestId;
        hostReply = (code, reply) => {
            if (Environment.CurrentManagedThreadId != owner || reply.requestId != id)
                task.SetException(new Exception("Host callback thread or request identity mismatch."));
            else
                task.SetResult((code, reply));
        };
        Rpc.Host(request, null);
        if (task.Task.IsCompleted) throw new Exception("Response delivered before RPC Update.");
        Pump(task.Task);

        return task.Task.Result;
    }

    public (int code, LoginResponse reply) Login(ReqLogin request)
    {
        var task = new TaskCompletionSource<(int code, LoginResponse reply)>();
        var id = request.requestId;
        loginReply = (code, reply) => {
            if (Environment.CurrentManagedThreadId != owner || reply.requestId != id)
                task.SetException(new Exception("Login callback thread or request identity mismatch."));
            else
                task.SetResult((code, reply));
        };
        Rpc.Login(request, null);
        if (task.Task.IsCompleted) throw new Exception("Response delivered before RPC Update.");
        Pump(task.Task);

        return task.Task.Result;
    }

    [RpcServerCallClient(XRpcType.Http)]
    public void Host(int code, HostResponse response) { hostReply(code, response); }

    [RpcServerCallClient(XRpcType.Http)]
    public void Login(int code, LoginResponse response) { loginReply(code, response); }

    public ReqHost HostRequest(string account = null, int selected = 0, string version = "1.0")
    {
        return new ReqHost {
            requestId = Guid.NewGuid().ToString("N"), accountId = account ?? accountId,
            serverId = selected == 0 ? serverId : selected, version = version
        };
    }

    public ReqLogin LoginRequest(string ticket, string account = null, int selected = 0, string version = "1.0")
    {
        return new ReqLogin {
            requestId = Guid.NewGuid().ToString("N"), accountId = account ?? accountId,
            serverId = selected == 0 ? serverId : selected, version = version, ticket = ticket
        };
    }

    public LoginResponse Authenticate()
    {
        var host = Host(HostRequest());
        if (host.code != 0)
            throw new Exception("Fixture host failed: " + host.reply.message);
        var result = Login(LoginRequest(host.reply.ticket));
        if (result.code != 0)
            throw new Exception("Fixture login failed: " + result.reply.message);

        login = result.reply;

        return login;
    }

    /// <summary>Expire an already-delivered grant while this isolated fixture has no outstanding worker requests.</summary>
    public void ExpireDeliveredGrant(string ticket)
    {
        var field = typeof(LocalServer).GetField("grants",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var grants = (System.Collections.IDictionary)field.GetValue(server);
        var grant = grants[ticket];
        grant.GetType().GetProperty("expiresAt").SetValue(grant,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1);
    }

    public void RestoreLocalRoute()
    {
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
    }

    public void UpdateServer()
    {
        
    }

    public void Pump(params Task[] tasks)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (tasks.Any(task => !task.IsCompleted))
        {
            if (timer.Elapsed > TimeSpan.FromSeconds(10))
                throw new TimeoutException("Serialized RPC did not complete.");

            
            XNetRpc.Update(0);
            Thread.Sleep(1);
        }
    }

    public void Dispose()
    {
        server.Dispose();
        server.Dispose();
        var storage = (DataBaseService)typeof(LocalServer).GetField("database", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(server);
        try { storage.EnterHome(); throw new Exception("Server did not dispose owned storage."); }
        catch (ObjectDisposedException) { }
        XNetRpc.UnregisterProtocol(this);
        XNetRpc.DestroyServer(XRpcType.Tcp);
        XNetRpc.Shutdown();
    }
}


