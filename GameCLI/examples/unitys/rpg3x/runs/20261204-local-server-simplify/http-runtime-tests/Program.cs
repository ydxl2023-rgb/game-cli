using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Oathx.Rpc;

public class ReqHost { public string account; public List<int> values; }
public class HostResponse { public string host; public List<int> values; }
public class DirectServer
{
    public int calls;
    [RpcOfflineCallLocal]
    public void ReqHost(ReqHost request)
    {
        calls++;
        XNetRpc.CallLocal(XRpcType.Http, nameof(ReqHost), 0,
            new HostResponse { host = request.account, values = request.values });
    }
}
public class Server
{
    public ReqHost received;
    public Action<int, HostResponse> pending;
    [RpcOfflineCallLocal]
    public void ReqHost(ReqHost request, Action<int, HostResponse> complete)
    {
        received = request;
        pending = complete;
    }
    [RpcOfflineCallLocal]
    public void Wrong(ReqHost request, Action<int, string> complete) { }
    [RpcOfflineCallLocal]
    public void Tcp(ReqHost request) { received = request; }
}
public class UnsupportedSession : XNetSession
{
    public override void Disconnect() { }
    public override void SendPacket(XNetPacket packet) { throw new NotSupportedException(); }
    public override void Send(int hash, params object[] arguments) { throw new NotSupportedException(); }
    public override void Send(string name, params object[] arguments) { throw new NotSupportedException(); }
    public override void PostPacket(XNetPacket packet) { throw new NotSupportedException(); }
    public override void Close() { }
    public override bool Connected() { return true; }
}
public class Sender
{
    [RpcClientCallServer(XRpcType.Http)]
    public void ReqHost(ReqHost request, Action<int, HostResponse> complete) { }
}
public class Receiver
{
    public int deliveries;
    public HostResponse received;
    public Action replace;
    public bool fail;
    [RpcServerCallClient(XRpcType.Http)]
    public void ReqHost(int code, HostResponse response)
    {
        deliveries++;
        received = response;
        if (replace != null) replace();
        if (fail) throw new InvalidOperationException("Receiver failure");
    }
}
public class RecordingParser : INetParser
{
    private readonly XNetInternalParser parser = new XNetInternalParser();
    public List<XNetPacket> packets = new List<XNetPacket>();
    public int bodySerializations;
    public XNetPacket Serialize(XRpcType type, int hash, params object[] arguments)
    {
        foreach (var argument in arguments)
        {
            if (argument is Delegate) throw new Exception("Delegate entered packet serialization");
        }
        if (arguments.Length == 1 && arguments[0] is ReqHost) bodySerializations++;
        var packet = parser.Serialize(type, hash, arguments);
        packets.Add(packet);
        return packet;
    }
    public object[] Deserialize(XNetPacket packet, Type[] parameters)
    {
        foreach (var parameter in parameters)
        {
            if (typeof(Delegate).IsAssignableFrom(parameter)) throw new Exception("Delegate entered packet schema");
        }
        return parser.Deserialize(packet, parameters);
    }
}
public class Program
{
    private static int checks;
    public static void Main()
    {
        var parser = new RecordingParser();
        var receiver = new Receiver();
        XNetRpc.Startup(new object[] { new Sender(), receiver }, parser, XRpcSessionFlag.Local);
        Expect<InvalidOperationException>(() => XNetRpc.CallHttpServer<HostResponse>("ReqHost", new ReqHost(), null));
        var server = new Server();
        var session = new XLocalSession(server);
        XNetRpc.BindSession(XRpcType.Http, session);
        var request = new ReqHost { account = "first", values = new List<int> { 1 } };
        int count = 0;
        int codeReceived = 0;
        HostResponse completed = null;
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) =>
        {
            count++;
            codeReceived = code;
            completed = body;
        });
        Check(parser.bodySerializations == 1 && count == 0, "one body serialized; callback deferred");
        Check(!ReferenceEquals(request, server.received), "request detached");
        request.values[0] = 8;
        Check(server.received.values[0] == 1, "request nested data detached");
        var response = new HostResponse { host = "local", values = new List<int> { 2 } };
        server.pending(0, response);
        Check(count == 1 && receiver.deliveries == 1, "original receiver and completion delivered");
        Check(!ReferenceEquals(response, completed) && !ReferenceEquals(response, receiver.received), "response detached");
        Check(!ReferenceEquals(completed, receiver.received), "receiver and completion own separate decoded bodies");
        response.values[0] = 9;
        Check(completed.values[0] == 2 && receiver.received.values[0] == 2, "response nested data isolated");
        server.pending(0, response);
        Check(count == 1 && receiver.deliveries == 1, "duplicate callback ignored");
        foreach (var packet in parser.packets) Check(packet.Type == 0, "request and response recycled");
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) => { count++; codeReceived=code; completed=body; });
        server.pending(403, null);
        Check(codeReceived == 403 && completed == null, "failure code and null body preserved");
        Expect<NotSupportedException>(() => XNetRpc.CallHttpServer<HostResponse>("Wrong", request, null));
        Expect<MissingMethodException>(() => XNetRpc.CallHttpServer<HostResponse>("Absent", request, null));
        Expect<ArgumentException>(() => XNetRpc.CallHttpServer<HostResponse>("ReqHost", "wrong body", null));
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) => count++);
        var oldCallback = server.pending;
        int before = count;
        session.Close();
        oldCallback(0, response);
        Check(count == before, "close drops late callback");
        Expect<InvalidOperationException>(() => XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, null));
        session = new XLocalSession(server);
        XNetRpc.BindSession(XRpcType.Http, session);
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) => count++);
        receiver.replace = () => XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        server.pending(0, response);
        Check(count == before + 1, "replacement during receive preserves current completion");
        receiver.replace = null;
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) => count++);
        Exception wrongThread = null;
        var worker = new Thread(() => { try { server.pending(0, response); } catch (Exception exception) { wrongThread = exception; } });
        worker.Start(); worker.Join();
        Check(wrongThread is InvalidOperationException, "worker callback rejected before client mutation");
        before = count;
        server.pending(0, response);
        Check(count == before + 1, "owner callback remains valid after wrong-thread rejection");
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, null);
        receiver.fail = true;
        Expect<TargetInvocationException>(() => server.pending(0, response));
        Check(parser.packets[parser.packets.Count - 1].Type == 0, "response recycled after receiver exception");
        receiver.fail = false;
        session = new XLocalSession(server);
        session.Send("Tcp", request);
        Check(server.received.account == request.account, "TCP packet chain remains available");
        XNetRpc.BindSession(XRpcType.Http, new UnsupportedSession());
        Expect<NotSupportedException>(() => XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, null));
        XNetRpc.Shutdown();
        XNetRpc.Startup(new object[] { new Sender() }, parser, XRpcSessionFlag.Local);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        before = count;
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) => count++);
        server.pending(0, response);
        Check(count == before + 1, "callback-only HTTP works without a registered receiver");
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, body) => { throw new InvalidOperationException("Completion failure"); });
        Expect<InvalidOperationException>(() => server.pending(0, response));
        Check(parser.packets[parser.packets.Count - 1].Type == 0, "response recycled after completion exception");
        XNetRpc.Shutdown();
        var direct = new DirectServer();
        receiver = new Receiver();
        XNetRpc.Startup(new object[] { new Sender(), receiver }, parser, XRpcSessionFlag.Local);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(direct));
        Expect<NotSupportedException>(() => XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, (code, data) => {}));
        Check(direct.calls == 0, "unsupported explicit callback rejected before server execution");
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, null);
        Check(direct.calls == 1 && receiver.deliveries == 0, "direct server posts reply without synchronous client dispatch");
        request.account = "changed after post";
        XNetRpc.Update(0);
        Check(receiver.deliveries == 1 && receiver.received.host != request.account, "queued direct response uses detached data and tagged receiver");
        XNetRpc.Update(0);
        Check(receiver.deliveries == 1, "direct response dispatched once");
        XNetRpc.CallHttpServer<HostResponse>("ReqHost", request, null);
        XNetRpc.Shutdown();
        XNetRpc.Startup(new object[] { new Sender(), receiver }, parser, XRpcSessionFlag.Local);
        XNetRpc.Update(0);
        Check(receiver.deliveries == 1, "shutdown clears queued direct replies before restart");
        XNetRpc.Shutdown();
        Console.WriteLine("TOTAL " + checks + " assertions passed; actual RPC and parser sources.");
    }
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { Check(true, typeof(T).Name); return; }
        throw new Exception("Expected " + typeof(T).Name);
    }
}
