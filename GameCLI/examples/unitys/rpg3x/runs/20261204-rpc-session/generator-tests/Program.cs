using System;
using Oathx.Rpc;

namespace Oathx.Rpc
{
    /// <summary>Transport values matching the framework contract.</summary>
    public enum XRpcType
    {
        Local,
        Tcp,
        Kcp,
        Web,
        Http,
        All
    }

    /// <summary>Mark a source-generated RPC contract.</summary>
    public class RpcInterfaceAttribute : Attribute
    {
    }

    /// <summary>Protocol metadata used by the original generator.</summary>
    public class RpcClientCallServer : Attribute
    {
        /// <summary>Configured transport.</summary>
        public XRpcType session;

        /// <summary>Explicit protocol hash, or zero for a calculated hash.</summary>
        public int hash;

        /// <summary>Store source protocol metadata.</summary>
        public RpcClientCallServer(XRpcType sessionType, int hashCode = 0)
        {
            session = sessionType;
            hash = hashCode;
        }
    }

    /// <summary>Capture generated transport calls without network access.</summary>
    public static class XNetRpc
    {
        /// <summary>Last dispatched hash.</summary>
        public static int lastHash;

        /// <summary>Last dispatched arguments.</summary>
        public static object[] lastArguments;

        /// <summary>Capture the TCP send arguments.</summary>
        public static void CallTcpHash(int hash, params object[] arguments)
        {
            lastHash = hash;
            lastArguments = arguments;
        }
    }
}

/// <summary>Detached request for the generated send test.</summary>
public class ReqEnterHome
{
}

/// <summary>Original product RPC contract naming.</summary>
[RpcInterface]
public interface IRpcInterface
{
    /// <summary>Send a request with a calculated protocol hash.</summary>
    [RpcClientCallServer(XRpcType.Tcp)]
    void EnterHome(ReqEnterHome request);

    /// <summary>Send a request with an explicit protocol hash.</summary>
    [RpcClientCallServer(XRpcType.Tcp, 73)]
    void SaveHome(ReqEnterHome request);
}

/// <summary>Product entry may inherit generated static sends.</summary>
public class XRpc : Rpc
{
}

/// <summary>Execute actual generated source acceptance checks.</summary>
public class Program
{
    /// <summary>Total verified assertions.</summary>
    private static int checks;

    /// <summary>Verify send routing and absence of interface-handle lifecycle.</summary>
    public static void Main()
    {
        var request = new ReqEnterHome();
        Rpc.EnterHome(request);
        Check(XNetRpc.lastHash == CalculateHash("EnterHome"));
        Check(XNetRpc.lastArguments.Length == 1);
        Check(ReferenceEquals(XNetRpc.lastArguments[0], request));
        XRpc.SaveHome(request);
        Check(XNetRpc.lastHash == 73);
        Check(ReferenceEquals(XNetRpc.lastArguments[0], request));
        Check(typeof(IRpcInterface).IsAssignableFrom(typeof(RpcInterface)));
        Check(typeof(Rpc).GetMethod("Initialize") == null);
        Check(typeof(Rpc).GetMethod("Shutdown") == null);
        Check(typeof(Program).Assembly.GetType("XRpcRemote") == null);
        var metadata = (RpcClientCallServer)Attribute.GetCustomAttribute(
            typeof(RpcInterface).GetMethod("EnterHome"), typeof(RpcClientCallServer));
        Check(metadata != null && metadata.session == XRpcType.Tcp && metadata.hash == 0);
        var explicitMetadata = (RpcClientCallServer)Attribute.GetCustomAttribute(
            typeof(RpcInterface).GetMethod("SaveHome"), typeof(RpcClientCallServer));
        Check(explicitMetadata != null && explicitMetadata.hash == 73);
        Console.WriteLine("PASS " + checks + " original generator assertions; deployed analyzer compiled and executed.");
    }

    /// <summary>Verify one observable contract.</summary>
    private static void Check(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Failed assertion " + checks);
        }

        checks++;
    }

    /// <summary>Calculate the framework FNV-1a protocol hash.</summary>
    private static int CalculateHash(string value)
    {
        uint hash = 2166136261U;
        foreach (char character in value)
        {
            hash ^= character;
            hash = unchecked(hash * 16777619U);
        }

        return (int)(hash & 0x7FFFFFFF);
    }
}
