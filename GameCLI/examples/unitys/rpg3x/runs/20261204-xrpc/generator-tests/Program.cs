using System;
using Oathx.Rpc;
namespace Oathx.Rpc
{
    public enum XRpcType { Local, Tcp, Kcp, Web, Http, All }
    public class RpcInterfaceAttribute : Attribute { }
    public class RpcClientCallServerAttribute : Attribute
    {
        public XRpcType session;
        public int hash;
        public RpcClientCallServerAttribute(XRpcType sessionType, int hashCode = 0)
        {
            session = sessionType;
            hash = hashCode;
        }
    }
    public static class XNetRpc
    {
        public static string Last;
        public static object Body;
        public static void CallHttpServer<T>(string name, object body, Action<int,T> callback)
        { Last=name; Body=body; callback(200, default(T)); }
        public static void CallOffline(string name, params object[] args) { Last=name; Body=args; }
        public static void CallTcpHash(int hash, params object[] args) { Last="tcp:"+hash; }
        public static void CallWebHash(int hash, params object[] args) { Last="web:"+hash; }
        public static void CallKcpHash(int hash, params object[] args) { Last="kcp:"+hash; }
    }
}
namespace Modern
{
    [RpcInterface] public interface IXRpc
    {
        [RpcClientCallServer(XRpcType.Http, 71)] void EnterHome(object request, Action<int,string> callback);
        [RpcClientCallServer(XRpcType.Local, 81)] void Save(int value);
        [RpcClientCallServer(XRpcType.Local)] void Ping();
        [RpcClientCallServer(XRpcType.Tcp,42)] void Tcp();
        [RpcClientCallServer(XRpcType.All)] void Unsupported();
    }
    public class Local : IXRpc, IDisposable
    {
        public bool Disposed;
        public void EnterHome(object request, Action<int,string> callback) { callback(0,"local"); }
        public void Save(int value) { }
        public void Ping() { }
        public void Tcp() { }
        public void Unsupported() { }
        public void Dispose() { Disposed=true; }
    }
}
namespace Legacy
{
    [RpcInterface] public interface IRpcInterface
    {
        [RpcClientCallServer(XRpcType.Http, 71)] void EnterHome(object request, Action<int,string> callback);
    }
}
public class Program
{
    static int checks;
    static void Check(bool result) { if(!result) throw new Exception("Failed check " + checks); checks++; }
    public static void Main()
    {
        bool missing=false;
        try { Modern.XRpc.Ping(); } catch(InvalidOperationException) { missing=true; }
        Check(missing);
        var local = new Modern.Local();
        Modern.XRpc.Initialize(local);
        string response=null;
        Modern.XRpc.EnterHome(null,(code,value)=>response=value);
        Check(response=="local");
        Modern.XRpc.Initialize(new Modern.XRpcRemote());
        Check(!local.Disposed);
        int status=0;
        object body=new object();
        Modern.XRpc.EnterHome(body,(code,value)=>status=code);
        Check(status==200 && XNetRpc.Last=="EnterHome" && ReferenceEquals(body,XNetRpc.Body));
        Modern.XRpc.Save(23);
        Check(XNetRpc.Last=="Save" && (int)((object[])XNetRpc.Body)[0]==23);
        Modern.XRpc.Ping();
        Check(XNetRpc.Last=="Ping" && ((object[])XNetRpc.Body).Length==0);
        Modern.XRpc.Tcp();
        Check(XNetRpc.Last=="tcp:42");
        bool unsupported=false;
        try { Modern.XRpc.Unsupported(); } catch(NotSupportedException) { unsupported=true; }
        Check(unsupported);
        Modern.XRpc.Initialize(local);
        Modern.XRpc.Shutdown();
        Check(!local.Disposed);
        missing=false;
        try { Modern.XRpc.Ping(); } catch(InvalidOperationException) { missing=true; }
        Check(missing);
        bool nullRejected=false;
        try { Modern.XRpc.Initialize(null); } catch(ArgumentNullException) { nullRejected=true; }
        Check(nullRejected);
        Legacy.Rpc.Initialize(new Legacy.RpcInterface());
        Legacy.Rpc.EnterHome(body,(code,value)=>status=code);
        Check(status==200);
        Legacy.Rpc.Shutdown();
        var httpMetadata = (RpcClientCallServerAttribute)Attribute.GetCustomAttribute(
            typeof(Modern.XRpcRemote).GetMethod("EnterHome"), typeof(RpcClientCallServerAttribute));
        Check(httpMetadata != null && httpMetadata.session == XRpcType.Http && httpMetadata.hash == 71);
        var localMetadata = (RpcClientCallServerAttribute)Attribute.GetCustomAttribute(
            typeof(Modern.XRpcRemote).GetMethod("Save"), typeof(RpcClientCallServerAttribute));
        Check(localMetadata != null && localMetadata.session == XRpcType.Local && localMetadata.hash == 81);
        var defaultMetadata = (RpcClientCallServerAttribute)Attribute.GetCustomAttribute(
            typeof(Modern.XRpcRemote).GetMethod("Ping"), typeof(RpcClientCallServerAttribute));
        Check(defaultMetadata != null && defaultMetadata.session == XRpcType.Local && defaultMetadata.hash == 0);
        foreach (var method in typeof(Modern.XRpcRemote).GetMethods(System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
        {
            Check(Attribute.IsDefined(method, typeof(RpcClientCallServerAttribute)));
        }

        foreach (var method in typeof(Modern.XRpc).GetMethods(System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly))
        {
            Check(!Attribute.IsDefined(method, typeof(RpcClientCallServerAttribute)));
        }

        Console.WriteLine("PASS " + checks + " generated RPC assertions; actual analyzer DLL and generated source compiled.");
    }
}
