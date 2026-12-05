using System;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Rpc;
namespace UnityEngine {public static class Debug {public static void Log(object value) {}}}
public class Payload {public string text; public JObject equipment;}
public class Server {
 public Payload received; public bool flag; public int thread;
 [RpcOfflineCallLocal] public void EnterHome(Payload data, bool enabled) {
  received=data;flag=enabled;thread=Environment.CurrentManagedThreadId;
 }
 [RpcOfflineCallLocal] public void Fail() {throw new InvalidOperationException("failure");}
 public void Hidden() {}
}
class Program {
 static int count;
 static void Check(bool value,string name) {if(!value)throw new Exception(name);count++;Console.WriteLine("PASS "+name);}
 static void Main() {
 XNetUtility.SetParser(new XNetInternalParser());
 var server=new Server();var session=new XLocalSession(server);
 decimal amount=123456789.123456789123456789m;
 var request=new Payload {text=new string('x',70000),equipment=new JObject { ["value"]=amount }};
 var packet=XNetUtility.Serialize(XRpcType.Tcp,"EnterHome",request,true);
 Check(packet.RealSize>65536,"large packet dynamically grows");
 session.SendPacket(packet);
 Check(server.received.text==request.text && server.flag,"original parser DTO and bool roundtrip");
 Check((decimal)server.received.equipment["value"]==amount,"JObject decimal retains exact precision");
 Check(server.thread==Environment.CurrentManagedThreadId,"handler executes on caller thread");
 Check(packet.Type==0 && packet.Size==0,"session recycles successful packet");
 var next=XNetUtility.Serialize(XRpcType.Tcp,"EnterHome",request,false);
 Check(ReferenceEquals(packet,next),"pool reuses outgoing packet");session.SendPacket(next);
 try {session.Send("Missing");throw new Exception("expected missing");}catch(MissingMethodException) {Check(true,"missing handler explicit failure");}
 var failure=XNetUtility.Serialize(XRpcType.Tcp,"Fail");
 try {session.SendPacket(failure);throw new Exception("expected failure");}catch(TargetInvocationException ex) {Check(ex.InnerException.Message=="failure","handler failure preserved");}
 Check(failure.Type==0,"failed request is recycled");
 XNetMessageQueue.PostPacket(XNetUtility.Serialize(XRpcType.Tcp,"EnterHome",request,true));
 XNetMessageQueue.SendPacket(XNetUtility.Serialize(XRpcType.Tcp,"EnterHome",request,true));
 XNetMessageQueue.Clear();Check(XNetMessageQueue.GetRecvQueue().Count==0 && XNetMessageQueue.GetSendQueue().Count==0,"shutdown queue clear drains both directions");
 session.Send(123456,request,true);Check(server.flag,"custom registered protocol hash resolves handler name");
 session.Close();session.Close();Check(!session.Connected(),"close is idempotent");
 try {session.Send("EnterHome",request,true);throw new Exception("expected closed");}catch(InvalidOperationException){Check(true,"closed session rejects requests");}
 Console.WriteLine("TOTAL "+count+" passed");
 }
}
namespace LitJson { public static class JsonMapper { public static string ToJson(object value) { throw new NotSupportedException("Unexercised legacy LitJson API"); } public static object ToObject(string value) { throw new NotSupportedException("Unexercised legacy LitJson API"); } } }

namespace Oathx.Rpc { public static class XNetRpc { public static string GetProtocolNameByHash(int hash) {return hash == 123456 ? "EnterHome" : hash.ToString();}}}
