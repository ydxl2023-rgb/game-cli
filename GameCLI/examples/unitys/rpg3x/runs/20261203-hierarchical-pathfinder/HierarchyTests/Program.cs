using System;
using System.Diagnostics;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program
{
 static void Main()
 {
  var random=new Random(731); double stretch=0,maxStretch=1; int successes=0,checks=0;
  for(int test=0;test<150;test++)
  {
   int w=32,h=29; var cells=new bool[w*h];var heights=new f64[cells.Length];
   for(int i=0;i<cells.Length;i++){cells[i]=random.NextDouble()>.25;heights[i]=f64.FromInt(random.Next(3));}
   var map=new GridMap(w,h,f64.One,F64Vector3D.Zero,cells,heights,f64.One,test%2==0);
   var full=new AStarPathfinder(map);var hierarchy=new HierarchicalPathfinder(map,8);
   for(int query=0;query<20;query++)
   {
    int sx=random.Next(w),sz=random.Next(h),gx=random.Next(w),gz=random.Next(h);
    var a=full.FindPath(sx,sz,gx,gz);var b=hierarchy.FindPath(sx,sz,gx,gz);
    if(a.status!=b.status)throw new Exception("Reachability mismatch");
    if(b.status==PathStatus.Success){var agent=new GridAIAgent(map,sx,sz,f64.One);agent.SetPath(b);double ratio=a.cost.Raw==0?1:b.cost.Double/a.cost.Double;stretch+=ratio;maxStretch=Math.Max(maxStretch,ratio);successes++;} checks++;
   }
  }
  Console.WriteLine($"PASS random checks={checks} successful={successes} meanStretch={stretch/successes} maxStretch={maxStretch}");
  int size=500;var walk=new bool[size*size];var elev=new f64[walk.Length];
  for(int z=0;z<size;z++)for(int x=0;x<size;x++)walk[z*size+x]=!(x>0&&x%12==0&&z%24>=5);
  var big=new GridMap(size,size,f64.One,F64Vector3D.Zero,walk,elev,f64.One,true);
  var clock=Stopwatch.StartNew();var fine=new AStarPathfinder(big);var hier=new HierarchicalPathfinder(big);Console.WriteLine($"Preprocess combined {clock.Elapsed.TotalMilliseconds}ms regions={hier.regionCount}");
  double fullMs=0,hierMs=0;stretch=0;maxStretch=1;long fullVisited=0,hierVisited=0;
  for(int i=0;i<200;i++)
  {
   int start,goal;do{start=random.Next(walk.Length);}while(!walk[start]);do{goal=random.Next(walk.Length);}while(!walk[goal]);
   clock.Restart();var a=fine.FindPath(start%size,start/size,goal%size,goal/size);fullMs+=clock.Elapsed.TotalMilliseconds;
   clock.Restart();var b=hier.FindPath(start%size,start/size,goal%size,goal/size);hierMs+=clock.Elapsed.TotalMilliseconds;
   if(a.status!=b.status)throw new Exception("Large reachability");new GridAIAgent(big,start%size,start/size,f64.One).SetPath(b);
   double ratio=a.cost.Raw==0?1:b.cost.Double/a.cost.Double;stretch+=ratio;maxStretch=Math.Max(maxStretch,ratio);fullVisited+=a.visitedCount;hierVisited+=b.visitedCount;
  }
  Console.WriteLine($"500x500 200 queries full={fullMs/200}ms hier={hierMs/200}ms meanStretch={stretch/200} maxStretch={maxStretch} expanded={fullVisited}/{hierVisited}");
 }
}
