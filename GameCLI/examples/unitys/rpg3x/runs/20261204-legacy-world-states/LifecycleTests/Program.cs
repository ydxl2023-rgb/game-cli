using System;
using System.Collections.Generic;
namespace Oathx.Battle {public interface ILogicWorld{}}
namespace Oathx.Battle.Render {public interface IRenderWorld{}}
class Probe:PlayWorld{
 public List<string> calls=new();public int ticks,closes;public bool throwPrepare,throwLoad,throwTick,cancelPrepare,cancelLoadExit;
 protected override void PrepareActors(){calls.Add("actors");if(cancelPrepare)Close();if(throwPrepare)throw new Exception("actors");}
 protected override void BeginLoad(){calls.Add("load");if(throwLoad)throw new Exception("load");}
 protected override void Advance(float dt){ticks++;if(throwTick)throw new Exception("tick");}
 protected override void BeginClose(){closes++;}
 public void Gates(int mask){sceneLoadComplete=(mask&1)!=0;fightWidgetComplete=(mask&2)!=0;herosComplete=(mask&4)!=0;preloadComplete=(mask&8)!=0;}
 protected override void OnLoadExit(){if(cancelLoadExit)Close();}
 public void Closed(){CompleteClose();}
}
class Program{
 static int checks;static void Check(bool v,string n){if(!v)throw new Exception(n);checks++;Console.WriteLine("PASS "+n);}
 static void Main(){var p=new Probe();Check(p.state==PlayWorldState.None,"initial None");foreach(var s in new[]{PlayWorldState.Load,PlayWorldState.Ready,PlayWorldState.Fight,PlayWorldState.Dead,PlayWorldState.Reset,PlayWorldState.Over})Check(p.IsExist(s),"registered "+s);Check((int)PlayWorldState.Over==6&&(int)PlayWorldState.Reset==8,"legacy enum values");p.Start();Check(string.Join(",",p.calls)=="actors,load","actors prepared before Load");for(int i=0;i<4;i++){p.Gates(15^(1<<i));p.Update(.1f);Check(p.state==PlayWorldState.Load,"missing gate "+i+" blocks Ready");}int ready=0;p.ready+=()=>ready++;p.Gates(15);p.Update(.1f);p.Update(.1f);Check(p.state==PlayWorldState.Ready&&ready==1&&p.ticks==0,"Ready does not auto Fight");p.Run();p.Update(.1f);Check(p.ticks==1,"Run enables Advance");foreach(var s in new[]{PlayWorldState.Dead,PlayWorldState.Reset,PlayWorldState.Over}){p.SetState(s);p.Update(.1f);Check(p.ticks==1&&!p.isClosing&&!p.isClosed,"passive "+s+" is not disposal");}int closed=0;p.closed+=()=>closed++;p.Close();p.Close();Check(p.state==PlayWorldState.None&&p.closes==1&&closed==0,"Close clears gameplay once and waits");p.Closed();p.Closed();Check(closed==1&&p.isClosed&&!p.isClosing,"closed exactly once");p=new Probe();p.Start();p.Close();p.Gates(15);p.Update(.1f);Check(p.state==PlayWorldState.None&&p.isClosing,"late gates cannot revive cancelled Load");p=new Probe{throwPrepare=true};p.Start();Check(p.isClosing&&p.closes==1,"actor preparation failure closes");p=new Probe{throwLoad=true};p.Start();Check(p.isClosing&&p.closes==1,"load failure closes");p=new Probe{throwTick=true};p.Start();p.Gates(15);p.Update(.1f);p.Run();p.Update(.1f);Check(p.isClosing&&p.closes==1,"fight failure closes");p=new Probe();p.ready+=()=>p.Close();p.Start();p.Gates(15);p.Update(.1f);Check(p.isClosing&&p.state==PlayWorldState.None,"ready observer may close reentrantly");p=new Probe{cancelPrepare=true};p.Start();Check(p.isClosing&&p.state==PlayWorldState.None&&!p.calls.Contains("load"),"preparation cancellation does not start Load");p=new Probe{cancelLoadExit=true};int cancelledReady=0;p.ready+=()=>cancelledReady++;p.Start();p.Gates(15);p.Update(.1f);Check(p.isClosing&&p.state==PlayWorldState.None&&cancelledReady==0,"Load exit cancellation suppresses Ready");Console.WriteLine("PASS ALL "+checks);}
}

