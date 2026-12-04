using System;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program {
static void Main() {
int n=1024; var w=new bool[n*n];Array.Fill(w,true);var h=new f64[w.Length];
for(int z=0;z<n-64;z++) w[z*n+512]=false;
var map=new GridMap(n,n,f64.One,F64Vector3D.Zero,w,h,f64.One,true);
var retained=new List<PathfinderService>();
foreach(var algorithm in new[]{PathfinderAlgorithm.Standard,PathfinderAlgorithm.Hierarchical,PathfinderAlgorithm.Partitioned}) {
GC.Collect();long memory=GC.GetTotalMemory(true);var timer=Stopwatch.StartNew();var nav=new PathfinderService(map,new PathfinderOptions{algorithm=algorithm,clusterSize=32});retained.Add(nav);Console.WriteLine(algorithm+" build "+timer.Elapsed.TotalMilliseconds+" retainedBytes "+(GC.GetTotalMemory(true)-memory));
foreach(var goal in new[]{new GridCell(450,900),new GridCell(1000,1000)}){
var samples=new List<double>();GridPath path=null;for(int i=0;i<100;i++){timer.Restart();path=nav.FindPath(10,10,goal.x,goal.z);timer.Stop();samples.Add(timer.Elapsed.TotalMilliseconds);}samples.Sort();
Console.WriteLine(algorithm+" goal "+goal.x+","+goal.z+" ms "+samples.Average()+" p95 "+samples[94]+" max "+samples[99]+" cost "+path.cost.Float+" visited "+path.visitedCount);
if(path.status!=PathStatus.Success)throw new Exception("path failed");
for(int i=1;i<path.cells.Count;i++){var a=path.cells[i-1];var b=path.cells[i];if(Math.Abs(a.x-b.x)>1||Math.Abs(a.z-b.z)>1||!map.CanCross(a.x,a.z,b.x,b.z))throw new Exception("edge invalid");}
}
}
GC.KeepAlive(retained);
Console.WriteLine("PASS");
}
}