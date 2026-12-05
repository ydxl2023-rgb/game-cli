using Oathx.Rpc;
[RpcInterface]
public interface IRpcInterface
{
    [RpcClientCallServer(XRpcType.Tcp)]
    void EnterHome(Oathx.Protocols.ReqEnterHome request);
}
namespace Oathx.Protocols
{
    public sealed class ReqEnterHome { }
}
namespace Oathx.Rpc
{
    public enum XRpcType { Local, Tcp, Kcp, Web, Http, All }
    public sealed class RpcInterfaceAttribute : System.Attribute { }
    public sealed class RpcClientCallServer : System.Attribute
    {
        public RpcClientCallServer(XRpcType type, int hash = 0) { }
    }
    public static class XNetRpc
    {
        public static void CallTcpHash(int hash, params object[] args) { }
    }
}

