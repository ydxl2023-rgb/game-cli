using System;
using Oathx.Battle;
using Oathx.Battle.Maths;
class Program {
static int count;
static void Check(bool value,string label){if(!value)throw new Exception(label);count++;Console.WriteLine("PASS "+label);}
static void Main(){
var a=new XActor(1,0);var b=new XActor(2,0);var manual=new AIMaster(a);a.SetInput(manual);a.SetInput(manual);
manual.SetDestination(F64Vector3D.FromRaw(1,2,3));Check(manual.TryTakeDestination(out var p)&&p.RawX==1&&!manual.TryTakeDestination(out _),"consume once");
manual.SetDestination(p);manual.StopMove();Check(!manual.TryTakeDestination(out _)&&manual.TryTakeStop()&&!manual.TryTakeStop(),"stop overrides");
manual.StopMove();manual.SetDestination(p);Check(!manual.TryTakeStop()&&manual.TryTakeDestination(out _),"destination overrides");
bool rejected=false;try{b.SetInput(manual);}catch(ArgumentException){rejected=true;}Check(rejected&&a.input==manual&&b.input==null,"exclusive owner");
var ai=new Agent(a);a.aiAgent=ai;a.Update(f64.One);Check(ai.updates==1&&a.input is AIInput,"compatibility single update");
rejected=false;try{manual.SetDestination(p);}catch(ObjectDisposedException){rejected=true;}Check(rejected,"old manual disposed");
a.SetInput(null);Check(ai.resets==1&&!ai.enabled,"AI released once");a.SetInput(null);Check(ai.resets==1,"null idempotent");
var fs=new XFightSystem();var r=fs.CreateFight(1,Array.Empty<int>());var actor=r.RegisterActor(3,0);var input=new AIMaster(actor);actor.SetInput(input);r.RemoveActor(3);Check(actor.input==null,"remove clears manual");
actor=r.RegisterActor(4,0);actor.SetInput(new AIMaster(actor));fs.DestroyFight(r,out _);Check(actor.input==null,"destroy clears manual");
Console.WriteLine("Assertions="+count);
}
class Agent:IAIAgent{public IActor owner{get;}public bool enabled{get;set;}=true;public int updates,resets;public Agent(IActor a){owner=a;}public void Update(f64 d){updates++;}public void Reset(){resets++;}}
}
