using System;
namespace UnityEngine
{
    public static class Time { public static int frameCount = 0; }
    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
        public static void LogError(object message) { }
    }
}
namespace Oathx.Rpc
{
    public class XNetCallMethod { }
    public abstract class UnusedFactory : XNetSessionFactory
    {
        public override XNetSession Create(XRpcServerInfo configuration)
        {
            throw new NotSupportedException("Socket transport is outside this test boundary.");
        }
        public override void Destroy(XNetSession session) { session.Close(); }
    }
    public sealed class XTcpSessionFactory : UnusedFactory { }
    public sealed class XWebSessionFactory : UnusedFactory { }
    public sealed class XHttpSessionFactory : UnusedFactory { }
    public static class XHttp
    {
        public static void IgnoreCertificate(bool ignore) { }
        public static void PostJson(string url, string body, Action<bool, string> complete)
        {
            throw new NotSupportedException("No actual HTTP network request is allowed in this local test.");
        }
    }
}
