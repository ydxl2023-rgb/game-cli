using System;
namespace Oathx.Battle {public interface ILogicWorld{}}
namespace Oathx.Battle.Render {public interface IRenderWorld{}}
class Probe:PlayWorld{
 public int loads,closes,ticks;public bool throwLoad,throwAdvance,throwClose;
 protected override void BeginLoad(){loads++;if(throwLoad)throw new Exception("load");}
 protected override void BeginClose(){closes++;if(throwClose)throw new Exception("close");}
 protected override void Advance(float dt){ticks++;if(throwAdvance)throw new Exception("advance");}
 public void Loaded(){CompleteLoad();} public void Closed(){CompleteClose();}
}
class Program{
 static int checks;static void Check(bool v,string name){if(!v)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
 static void Main(){var p=new Probe();int ready=0,closed=0,failed=0;p.ready+=()=>ready++;p.closed+=()=>closed++;p.failed+=e=>failed++;Check(p.state==PlayWorldState.Created,"created");p.Start();p.Update(.1f);Check(p.loads==1&&p.ticks==0,"loading not ticking");bool duplicate=false;try{p.Start();}catch(InvalidOperationException){duplicate=true;}Check(duplicate,"duplicate start rejected");p.Loaded();p.Loaded();p.Update(.1f);Check(ready==1&&p.ticks==1,"one ready and one advance per update");p.Close();p.Close();Check(p.closes==1&&closed==0,"close idempotent waits completion");p.Update(.1f);Check(p.ticks==1,"closing no tick");p.Closed();p.Closed();Check(closed==1&&p.state==PlayWorldState.Closed,"closed only on completion");p=new Probe();p.Start();p.Close();p.Loaded();Check(p.state==PlayWorldState.Closing,"late load cannot revive cancelled world");p.Closed();p=new Probe{throwAdvance=true};p.Start();p.Loaded();p.Update(.1f);Check(p.state==PlayWorldState.Closing&&p.closes==1,"advance failure closes");p=new Probe{throwLoad=true};p.Start();Check(p.state==PlayWorldState.Closing&&p.closes==1,"synchronous load failure closes");p=new Probe{throwClose=true};p.Start();p.Close();Check(p.state==PlayWorldState.Closing,"cleanup failure does not claim closed");p.Close();Check(p.closes==1,"cleanup failure repeated close remains idempotent");p=new Probe{throwAdvance=true};p.failed+=e=>throw new Exception("observer");p.Start();p.Loaded();try{p.Update(.1f);}catch(Exception){}Check(p.state==PlayWorldState.Closing&&p.closes==1,"failure observer exception still starts cleanup");Console.WriteLine("PASS ALL "+checks);}
}

