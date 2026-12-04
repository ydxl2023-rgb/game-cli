using Oathx.Core;
var module = new Module();
var evt = new Signal();
var seen = new List<string>();
bool Reject(Signal value) { seen.Add("false"); return false; }
bool Accept(Signal value) { seen.Add("true"); return true; }
void Observe(Signal value) { seen.Add("void"); }
void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
var id = module.Subscribe<Signal>(Reject);
module.Subscribe<Signal>(Accept);
module.Subscribe<Signal>(Observe);
module.Trigger(evt);
Check(string.Join(",", seen) == "false,true,void", "mixed method groups preserve order and false does not stop dispatch");
Check(module.Unsubscribe<Signal>(id), "bool subscription returns usable identity");
seen.Clear(); module.Trigger(evt);
Check(string.Join(",", seen) == "true,void", "unsubscribed bool callback is not invoked");
module.UnsubscribeAll();
Check(!module.HasEvent(evt), "unsubscribe all clears adapted callbacks");
var pending = new Module();
int invoked = 0;
bool Added(Signal value) { invoked++; return true; }
bool Register(Signal value) { pending.Subscribe<Signal>(Added); return false; }
var first = pending.Subscribe<Signal>(Register);
pending.Trigger(evt);
Check(invoked == 0, "registration during dispatch is deferred");
pending.Unsubscribe<Signal>(first);
pending.Trigger(evt);
Check(invoked == 1, "deferred bool callback runs on following dispatch");
Console.WriteLine("PASS ALL");
class Signal : IEvent { }
class Module : XEventModule { public override bool OnActive() { return true; } public override void OnDetive() { } }
namespace UnityEngine { }
namespace Oathx.Core { public class XEventDispatcher { } }
