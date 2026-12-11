namespace UnityEngine
{
    public static class Time
    {
        public static int frameCount => 0;
    }
}
namespace Oathx.Rpc
{
    public abstract class UnusedFactory : XNetSessionFactory
    {
        public override XNetSession Create(XRpcServerInfo configure)
        {
            throw new NotSupportedException("Network factory outside acceptance boundary.");
        }

        public override void Destroy(XNetSession session)
        {
            throw new NotSupportedException();
        }
    }
    public sealed class XTcpSessionFactory : UnusedFactory { }
    public sealed class XWebSessionFactory : UnusedFactory { }
    public sealed class XHttpSessionFactory : UnusedFactory { }
    public abstract class XHttpSession : XNetSession
    {
        public bool Post<T>(string name, object body, Action<int, T> complete)
        {
            throw new NotSupportedException("HTTP outside acceptance boundary.");
        }
    }
}
namespace Oathx.Rpc { public class XNetCallMethod { } }
