using System;
using System.Collections.Generic;
using System.Diagnostics;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
class Program
{
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
 static GridMap Map(bool wall=false)
 {
  var data=new bool[128*128];Array.Fill(data,true);if(wall)for(int z=45;z<80;z++)data[z*128+64]=false;
  return new GridMap(128,128,f64.One,F64Vector3D.Zero,data,new f64[data.Length],f64.One,true);
 }
 static GridCrowd Crowd(GridMap map,DynamicGrid layer,bool round)
 {
  return new GridCrowd(map,layer,new PartitionedPathfinder(map,32,layer),true,null,0,round);
 }
 static bool OffCenter(GridMap map,List<F64Vector3D> points)
 {
  foreach(var point in points){map.TryWorldToCell(point,out var x,out var z);if(point!=map.GetCenter(x,z))return true;}return false;
 }
 static void Main()
 {
  var map=Map();var layer=new DynamicGrid(map);var buffer=new List<F64Vector3D>();
  var path=new GridPath(PathStatus.Success,new[]{new GridCell(10,10),new GridCell(18,10),new GridCell(18,18)},new[]{map.GetCenter(10,10),map.GetCenter(18,10),map.GetCenter(18,18)},f64.Zero,0);
  Check(GridCornerRounder.TryBuild(map,layer,path,new List<int>{1,2},path.points[0],buffer,out var rounded),"open right angle creates bounded round corner");
  Check(rounded.points.Count==11&&rounded.points[0]==path.points[0]&&rounded.points[10]==path.points[2],"bounded sample count and exact endpoints");
  var baseline=rounded.points;
  for(int run=0;run<10;run++){GridCornerRounder.TryBuild(map,layer,path,new List<int>{1,2},path.points[0],buffer,out var repeat);for(int i=0;i<baseline.Count;i++)if(baseline[i]!=repeat.points[i])throw new Exception("nondeterministic");}
  Check(true,"repeated rounder results are bit-identical");
  layer.SetObstacle(1,new[]{new GridCell(17,11)});
  Check(!GridCornerRounder.TryBuild(map,layer,path,new List<int>{1,2},path.points[0],buffer,out rounded),"unsafe control hull rejects rounding without changing source");
  map=Map(true);layer=new DynamicGrid(map);var crowd=Crowd(map,layer,true);var actor=crowd.AddAgent(1,10,64,f64.FromInt(20));crowd.SetDestination(1,118,64);crowd.Update(f64.Ratio(1,30),1);crowd.CopyPath(1,buffer);
  Check(OffCenter(map,buffer)&&buffer.Count>10,"production crowd uses actual rounded points");
  var middle=buffer[buffer.Count/2];map.TryWorldToCell(middle,out var mx,out var mz);
  Check(!crowd.TrySetObstacle(8,new[]{new GridCell(mx,mz)}),"full rounded route reservation protects its interior");
  var before=actor.position;var steps=0;var hash=0L;
  while(crowd.HasDestination(1)&&steps++<1000)
  {
   crowd.Update(f64.Ratio(1,30),1);map.TryWorldToCell(actor.position,out var x,out var z);
   if(!map.IsWalkable(x,z))throw new Exception("entered obstacle");
   if(F64Vector3D.Distance(before,actor.position)>f64.Ratio(67,100))throw new Exception("speed jump");
   before=actor.position;unchecked{hash=hash*31+actor.position.RawX;hash=hash*31+actor.position.RawZ;}
  }
  Check(!crowd.HasDestination(1)&&actor.position==map.GetCenter(118,64),"rounded follower respects movement budget and reaches exact goal");
  Console.WriteLine("trajectory hash="+hash);
  crowd.SetDestination(1,10,64);crowd.Update(f64.Ratio(1,30),1);before=actor.position;
  crowd.SetDestination(1,118,100);crowd.Update(f64.Ratio(1,30),1);
  Check(F64Vector3D.Distance(before,actor.position)<=f64.Ratio(67,100),"mid-curve retarget preserves continuous position");
  crowd.StopImmediately(1);crowd.CopyPath(1,buffer);Check(buffer.Count==0,"immediate stop clears curve");
  actor.SetFreePosition(map.GetCenter(10,64));crowd.SetDestination(1,118,64);crowd.Update(f64.Ratio(1,30),1);
  Check(crowd.TrySetObstacle(9,new[]{new GridCell(1,1)}),"unrelated obstacle can be placed");
  int replans=crowd.replanCount;crowd.Update(f64.Ratio(1,30),1);Check(crowd.replanCount==replans,"safe obstacle placement outside reservation does not replan curves");
  crowd.CopyPath(1,buffer);var future=buffer[buffer.Count/2];map.TryWorldToCell(future,out var fx,out var fz);layer.SetObstacle(10,new[]{new GridCell(fx,fz)});crowd.Update(f64.Ratio(1,30),1);
  Check(crowd.replanCount==replans+1,"unprotected dynamic revision discards the sampled route before moving");
  crowd.AddAgent(2,30,64,f64.One);crowd.Update(f64.Ratio(1,30),2);
  Check(crowd.HasDestination(1),"adding a peer retains the original destination while returning to crowd mode");
  var stopCrowd=Crowd(map,new DynamicGrid(map),true);stopCrowd.AddAgent(1,10,64,f64.One);stopCrowd.SetDestination(1,118,64);stopCrowd.Update(f64.Ratio(1,30),1);stopCrowd.StopAgent(1);stopCrowd.CopyPath(1,buffer);
  Check(buffer.Count==0,"public stop does not finish the whole curved route");
  Measure(map,false);Measure(map,true);
  var first=Group(false);var second=Group(true);Check(first==second,"200-agent opt-in fallback keeps the default trajectory hash");
 }
 static long Group(bool round)
 {
  var map=Map();var layer=new DynamicGrid(map);var crowd=new GridCrowd(map,layer,new PartitionedPathfinder(map,32,layer),true,null,round?0:8,round);
  var agents=new GridAIAgent[200];for(int i=0;i<agents.Length;i++){int x=4+(i%20)*5,z=4+(i/20)*5;agents[i]=crowd.AddAgent(i,x,z,f64.FromInt(4));crowd.SetDestination(i,x+3,z+2);}
  var ticks=new double[180];long hash=0;
  for(int tick=0;tick<ticks.Length;tick++)
  {
   var watch=Stopwatch.StartNew();crowd.Update(f64.Ratio(1,30),8);ticks[tick]=watch.Elapsed.TotalMilliseconds;
   foreach(var actor in agents)unchecked{hash=hash*31+actor.position.RawX;hash=hash*31+actor.position.RawZ;}
  }
  Array.Sort(ticks);Console.WriteLine($"200-agent crowd roundOptIn={round}: median={ticks[90]:F6}ms p95={ticks[171]:F6}ms hash={hash}");return hash;
 }
 static void Measure(GridMap map,bool round)
 {
  var layer=new DynamicGrid(map);var crowd=Crowd(map,layer,round);var actor=crowd.AddAgent(1,10,64,f64.FromInt(4));
  Action plan=()=>{crowd.StopImmediately(1);actor.SetFreePosition(map.GetCenter(10,64));crowd.SetDestination(1,118,64);crowd.Update(f64.Zero,1);};
  for(int i=0;i<100;i++)plan();var samples=new double[7];long bytes=0;
  for(int pass=0;pass<7;pass++)
  {
   long start=GC.GetAllocatedBytesForCurrentThread();var watch=Stopwatch.StartNew();for(int i=0;i<300;i++)plan();samples[pass]=watch.Elapsed.TotalMilliseconds/300;bytes=(GC.GetAllocatedBytesForCurrentThread()-start)/300;
  }
  Array.Sort(samples);Console.WriteLine($"production planning round={round}: median={samples[3]:F6}ms allocated={bytes}bytes/path");
  var dt=f64.Ratio(1,30);var points=new List<F64Vector3D>(100);
  plan();crowd.Update(dt,0);crowd.CopyPath(1,points);Console.WriteLine($"remaining points round={round}: {points.Count}");
  for(int warm=0;warm<100;warm++){crowd.Update(dt,0);crowd.CopyPath(1,points);}
  plan();crowd.Update(dt,0);var allocation=GC.GetAllocatedBytesForCurrentThread();var ticking=Stopwatch.StartNew();
  for(int tick=0;tick<600;tick++){crowd.Update(dt,0);crowd.CopyPath(1,points);}
  Console.WriteLine($"600 ticks update+path copy round={round}: {ticking.Elapsed.TotalMilliseconds:F6}ms allocation={GC.GetAllocatedBytesForCurrentThread()-allocation}bytes");
 }
}
