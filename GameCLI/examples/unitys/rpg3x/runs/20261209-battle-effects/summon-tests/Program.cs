using Oathx.Battle;
using Oathx.Battle.Maths;
class Program{
static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
static void Main(){var w=new World();w.Startup(new WorldConfigure{fightId=1,deltaTime=f64.One});w.Run();w.Update(f64.One);Check(w.summoned!=null&&w.GetActorPosition(w.summoned.actorId).X==f64.FromInt(3),"same-tick factory summon with authoritative position");Check(w.counts[w.summoned.actorId].updates==0,"OnUpdate summon not advanced in birth tick");Check(w.frames.Last().commands.Any(c=>c.op==RenderOp.Spawn&&c.actorId==w.summoned.actorId),"spawn published in birth frame");w.Update(f64.One);Check(w.counts[w.summoned.actorId].updates==1,"summon starts next tick");Check(w.duringActor!=null&&w.counts[w.duringActor.actorId].updates==0,"actor callback summon excluded from current actor snapshot");w.Update(f64.One);Check(w.counts[w.duringActor.actorId].updates==1,"actor callback summon advances next tick");Check(!w.TrySummonActor(999,1,F64Vector3D.Zero,out _),"missing factory rejects");var count=w.counts.Count;w.Shutdown();Check(w.factory.destroyed==count&&w.counts.Values.All(x=>x.disposed),"Shutdown releases all summoned inputs and factory actors");Console.WriteLine("PASS ALL");}
class World:VirtualWorld{
public Factory factory;public Dictionary<int,Input> counts=new();public IActor summoned;public IActor duringActor;public List<FightFrame> frames=new();
protected override void OnStartup(){factory=new Factory(this);RegisterActorFactory(1,factory);AddActor(1,1,1);frameProduced+=frames.Add;}
protected override void OnUpdate(f64 dt){if(currentTick==0)TrySummonActor(1,1,new F64Vector3D(f64.FromInt(3),f64.Zero,f64.Zero),out summoned);}
public void ActorTick(IActor a){if(currentTick==1&&a.actorId==1)TrySummonActor(1,1,F64Vector3D.Zero,out duringActor);}
}
class Factory:IActorFactory{World w;public int destroyed;public Factory(World world){w=world;}public IActor CreateActor(int id,int team){var a=new XActor(id,team);var i=new Input(a,w);w.counts[id]=i;a.SetInput(i);return a;}public void DestroyActor(IActor a){destroyed++;}}
class Input:IInput{public IActor owner{get;}World w;public int updates;public bool disposed;public Input(IActor a,World world){owner=a;w=world;}public void Update(f64 dt){updates++;w.ActorTick(owner);}public void Reset(){}public void Dispose(){disposed=true;}}
}
