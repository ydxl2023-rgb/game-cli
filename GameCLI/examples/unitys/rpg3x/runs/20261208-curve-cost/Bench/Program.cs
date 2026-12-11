using System;
using System.Collections.Generic;
using System.Diagnostics;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
class Program
{
 static double Bench(Action action,int count)
 {
  for(int i=0;i<20;i++)action();
  var samples=new double[7];
  for(int j=0;j<samples.Length;j++){var watch=Stopwatch.StartNew();for(int i=0;i<count;i++)action();samples[j]=watch.Elapsed.TotalMilliseconds/count;}
  Array.Sort(samples);return samples[3];
 }
 static void Main()
 {
  var data=new bool[128*128];Array.Fill(data,true);
  var map=new GridMap(128,128,f64.One,F64Vector3D.Zero,data,new f64[data.Length],f64.One,true);
  var layer=new DynamicGrid(map);var finder=new PartitionedPathfinder(map,32,layer);
  var route=new List<F64Vector3D>{map.GetCenter(10,10),map.GetCenter(18,10),map.GetCenter(18,18),map.GetCenter(26,18),map.GetCenter(26,26)};
  var rounded=new List<F64Vector3D>(128);
  var raw=Bench(()=>finder.FindPath(10,10,26,26),1000);
  var math=Bench(()=>Candidate.Build(map,layer,route,rounded,false),1000);
  var safe=Bench(()=>Candidate.Build(map,layer,route,rounded,true),1000);
  Console.WriteLine($"3 corners: search={raw:F6}ms curve_math={math:F6}ms curve_safe={safe:F6}ms points={rounded.Count} ratio={safe/raw:P1}");
  Console.WriteLine("hull safe 3 corners="+Bench(()=>Candidate.Build(map,layer,route,rounded,true,true),1000).ToString("F6")+" ms");
  foreach(string scenario in new[]{"short_wall","long_wall","zigzag"})
  {
   var occupied=new bool[128*128];Array.Fill(occupied,true);
   if(scenario=="zigzag")
   {
    for(int x=24;x<112;x+=20)for(int z=2;z<126;z++)
      if(((x/20)%2==0&&z<110)||((x/20)%2!=0&&z>16))occupied[z*128+x]=false;
   }
   else for(int z=45;z<80;z++)occupied[z*128+64]=false;
   var world=new GridMap(128,128,f64.One,F64Vector3D.Zero,occupied,new f64[occupied.Length],f64.One,true);
   var obstacle=new DynamicGrid(world);var search=new PartitionedPathfinder(world,32,obstacle);
   int sx=scenario=="short_wall"?58:10;int gx=scenario=="short_wall"?70:118;
   var corners=new List<int>();var input=new List<F64Vector3D>();GridPath path=null;
   Action baseline=()=>{path=search.FindPath(sx,64,gx,64);GridPathSmoother.BuildCorners(world,obstacle,path,null,corners,0,0);};
   double plan=Bench(baseline,300);input.Add(path.points[0]);foreach(int corner in corners)input.Add(path.points[corner]);
   int arcs=Candidate.Build(world,obstacle,input,rounded,true,true);
   double curve=Bench(()=>Candidate.Build(world,obstacle,input,rounded,true,true),300);
   double full=Bench(()=>{baseline();input.Clear();input.Add(path.points[0]);foreach(int corner in corners)input.Add(path.points[corner]);Candidate.Build(world,obstacle,input,rounded,true,true);},300);
   Console.WriteLine($"{scenario}: baseline={plan:F6}ms hullCurve={curve:F6}ms full={full:F6}ms delta={(full/plan-1):P1} corners={corners.Count} arcs={arcs} points={rounded.Count}");
  }
  long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<1000;i++)Candidate.Build(map,layer,route,rounded,true);
  Console.WriteLine("safe generation allocation bytes/path="+(GC.GetAllocatedBytesForCurrentThread()-bytes)/1000);
  var origin=rounded[0];var cells=new GridCell[rounded.Count];for(int i=0;i<cells.Length;i++){map.TryWorldToCell(rounded[i],out var x,out var z);cells[i]=new GridCell(x,z);}
  var curvePath=new GridPath(PathStatus.Success,cells,rounded.ToArray(),f64.Zero,0);
  var routeCells=new GridCell[route.Count];for(int i=0;i<routeCells.Length;i++){map.TryWorldToCell(route[i],out var x,out var z);routeCells[i]=new GridCell(x,z);}
  var linePath=new GridPath(PathStatus.Success,routeCells,route.ToArray(),f64.Zero,0);
  foreach(var selected in new[]{linePath,curvePath})
  {
   var agents=new GridAIAgent[500];for(int i=0;i<500;i++){agents[i]=new GridAIAgent(map,10,10,f64.FromInt(4));agents[i].SetReservedSegment(selected);}
   var budget=f64.Ratio(4,30);
   var cost=Bench(()=>{foreach(var agent in agents){if(agent.needsPath){agent.SetFreePosition(origin);agent.SetReservedSegment(selected);}agent.AdvanceDistance(budget);}},300);
   Console.WriteLine($"500 independent followers points={selected.points.Count}: {cost:F6}ms/frame (no crowd, rendering or path copy)");
  }
 }
}
