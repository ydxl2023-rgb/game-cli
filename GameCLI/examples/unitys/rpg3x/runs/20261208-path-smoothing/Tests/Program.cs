using System;
using System.Collections.Generic;
using System.Diagnostics;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
class Program
{
 static void Check(bool ok,string text) { if(!ok) throw new Exception(text); Console.WriteLine("PASS " + text); }
 static GridMap Map(int size,bool[] cells=null,f64[] heights=null)
 {
  if(cells==null){cells=new bool[size*size];Array.Fill(cells,true);}
  return new GridMap(size,size,f64.One,F64Vector3D.Zero,cells,heights??new f64[size*size],f64.One,true);
 }
 static void Main()
 {
  var map=Map(128); var service=new PathfinderService(map,new PathfinderOptions { algorithm=PathfinderAlgorithm.Partitioned,smoothPaths=true,shortcutLookAhead=0 });
  service.AddAgent(1,10,10,f64.FromInt(12)); service.SetDestination(1,110,73); service.Update(f64.Ratio(1,30),1);
  var points=new List<F64Vector3D>(); service.CopyAgentPath(1,points);
  Check(points.Count==2,"100x63-cell open route has only current position and goal");
  double maxError=0; int ticks=0;
  while(service.HasDestination(1)&&ticks++<1000)
  {
   service.Update(f64.Ratio(1,30),1);service.TryGetAgentState(1,out var actor);
   double x=actor.position.X.Double-10.5,z=actor.position.Z.Double-10.5;
   maxError=Math.Max(maxError,Math.Abs(x*63-z*100)/Math.Sqrt(10000+3969));
  }
  Check(!service.HasDestination(1)&&maxError<0.00001,"actual long-route motion stays straight; max deviation="+maxError);
  Check(!service.CopyAgentPath(1,points)&&points.Count==0,"arrival clears route");
  service.SetDestination(1,10,10);service.Update(f64.Ratio(1,30),1);
  service.TryGetAgentState(1,out var before);service.SetDestination(1,100,100);service.Update(f64.Ratio(1,30),1);
  service.CopyAgentPath(1,points);
  Check(points.Count==2&&points[1]==map.GetCenter(100,100),"mid-route retarget immediately replaces the old endpoint");
  service.TryGetAgentState(1,out var after);
  Check(F64Vector3D.Distance(before.position,after.position)<=f64.Ratio(41,100),"retarget preserves speed without snapping to cell center");
  var layer=new DynamicGrid(map);
  layer.SetObstacle(1,new[]{new GridCell(10,90)});
  Check(GridPathSmoother.CanShortcut(map,layer,new GridCell(10,10),new GridCell(110,73)),"unrelated obstacle inside broad rectangle does not block straight corridor");
  layer.SetObstacle(1,new[]{new GridCell(60,42)});
  Check(!GridPathSmoother.CanShortcut(map,layer,new GridCell(10,10),new GridCell(110,73)),"obstacle on swept line blocks shortcut");
  layer.SetObstacle(1,new[]{new GridCell(30,11)});
  Check(!GridPathSmoother.CanShortcut(map,layer,new GridCell(10,10),new GridCell(100,10)),"half-cell agent clearance prevents wall grazing");
  layer.SetObstacle(1,new[]{new GridCell(12,9)});
  Check(!GridPathSmoother.CanShortcut(map,layer,new GridCell(10,10),new GridCell(20,12),null,true),"off-center retarget footprint cannot graze a neighboring obstacle");
  var cells=new bool[128*128];Array.Fill(cells,true);for(int z=5;z<95;z++)cells[z*128+60]=false;
  var wall=Map(128,cells);var around=new PathfinderService(wall);around.AddAgent(1,10,10,f64.FromInt(20));around.SetDestination(1,110,73);
  int steps=0;while(around.HasDestination(1)&&steps++<1000)
  {
   around.Update(f64.Ratio(1,30),1);around.TryGetAgentState(1,out var actor);
   int x=(int)Math.Floor(actor.position.X.Double),z=(int)Math.Floor(actor.position.Z.Double);
   if(!wall.IsWalkable(x,z))throw new Exception("crossed wall");
  }
  Check(!around.HasDestination(1),"wall detour reaches goal without entering blocked cells");
  var big=Map(1024);var bigLayer=new DynamicGrid(big);var watch=Stopwatch.StartNew();
  for(int i=0;i<100;i++)if(!GridPathSmoother.CanShortcut(big,bigLayer,new GridCell(5,5),new GridCell(1018,777)))throw new Exception("long visibility");
  Console.WriteLine("PERF 100 visibility checks across 1024 grid: "+watch.Elapsed.TotalMilliseconds+" ms");
 }
}
