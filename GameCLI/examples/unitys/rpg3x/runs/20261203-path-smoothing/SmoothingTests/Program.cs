using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program
{
 static long Simulate()
 {
  var cells=new bool[400]; Array.Fill(cells,true);
  var map=new GridMap(20,20,f64.One,F64Vector3D.Zero,cells,new f64[400],f64.One,true);
  var layer=new DynamicGrid(map); var crowd=new GridCrowd(map,layer,new AStarPathfinder(map,layer),true);
  var agents=new GridAIAgent[12]; var random=new Random(411); var taken=new System.Collections.Generic.HashSet<int>();
  for(int i=0;i<agents.Length;i++) { int index; do{index=random.Next(400);}while(!taken.Add(index)); agents[i]=crowd.AddAgent(i,index%20,index/20,f64.FromInt(3)); crowd.SetDestination(i,random.Next(20),random.Next(20)); }
  for(int tick=0;tick<600;tick++) { crowd.Update(f64.Ratio(1,30),2); for(int a=0;a<agents.Length;a++) for(int b=a+1;b<agents.Length;b++) if(F64Vector3D.Distance(agents[a].position,agents[b].position)<f64.Ratio(7,10)) throw new Exception("Random collision"); }
  long hash=0; foreach(var agent in agents) unchecked {hash=hash*31+agent.position.X.Raw;hash=hash*31+agent.position.Z.Raw;} return hash;
 }
 sealed class TrackingFinder : IPathfinder
 {
  public readonly System.Collections.Generic.HashSet<int> starts=new System.Collections.Generic.HashSet<int>();
  readonly IPathfinder finder;
  public TrackingFinder(IPathfinder underlying){finder=underlying;}
  public GridPath FindPath(int sx,int sz,int gx,int gz){starts.Add(sx);return finder.FindPath(sx,sz,gx,gz);}
 }
 static void Main()
 {
  var open=new bool[400];Array.Fill(open,true);
  var flat=new GridMap(20,20,f64.One,F64Vector3D.Zero,open,new f64[400],f64.One,true);
  var dynamicLayer=new DynamicGrid(flat);
  var smooth=new GridCrowd(flat,dynamicLayer,new AStarPathfinder(flat,dynamicLayer),true);
  var follower=smooth.AddAgent(1,1,1,f64.FromInt(4));smooth.SetDestination(1,15,9);
  for(int tick=0;tick<400;tick++) smooth.Update(f64.Ratio(1,30),1);
  if(smooth.completedDestinations!=1 || smooth.skippedWaypoints<=0) throw new Exception("No smoothing");
  Console.WriteLine("PASS flat route skipped waypoints="+smooth.skippedWaypoints);
  dynamicLayer.SetObstacle(1,new[]{new GridCell(4,3)});
  if(GridPathSmoother.CanShortcut(flat,dynamicLayer,new GridCell(1,1),new GridCell(8,5))) throw new Exception("Cut wall");
  Console.WriteLine("PASS dynamic corner obstruction rejects shortcut");
  var heights=new f64[400];heights[3*20+4]=f64.One;
  var hill=new GridMap(20,20,f64.One,F64Vector3D.Zero,open,heights,f64.One,true);
  if(GridPathSmoother.CanShortcut(hill,new DynamicGrid(hill),new GridCell(1,1),new GridCell(8,5))) throw new Exception("Crossed hill");
  var four=new GridMap(20,20,f64.One,F64Vector3D.Zero,open,new f64[400],f64.One,false);
  if(GridPathSmoother.CanShortcut(four,new DynamicGrid(four),new GridCell(1,1),new GridCell(8,5))) throw new Exception("Four direction changed");
  Console.WriteLine("PASS height variation and four-way diagonal rejected");
  var fairCells=new bool[300]; for(int i=0;i<100;i++){fairCells[i]=true;fairCells[200+i]=true;}
  var fairMap=new GridMap(100,3,f64.One,F64Vector3D.Zero,fairCells,new f64[300],f64.One,false);
  var tracking=new TrackingFinder(new AStarPathfinder(fairMap));
  var fair=new GridCrowd(fairMap,new DynamicGrid(fairMap),tracking);
  for(int i=0;i<90;i++){fair.AddAgent(i,i,0,f64.One);fair.SetDestination(i,i,2);}
  for(int tick=0;tick<90;tick++) fair.Update(f64.Ratio(1,30),1);
  if(tracking.starts.Count!=90) throw new Exception("Failed search starvation");
  Console.WriteLine("PASS 90 permanently unreachable agents each searched within90ticks budget1");
  if(Simulate()!=Simulate()) throw new Exception("Nondeterministic");
  Console.WriteLine("PASS 12-agent random crowd600ticks separation and repeatable position hash");
  var cells=new bool[100]; Array.Fill(cells,true);
  var map=new GridMap(10,10,f64.One,F64Vector3D.Zero,cells,new f64[100],f64.One,true);
  var layer=new DynamicGrid(map);
  var crowd=new GridCrowd(map,layer,new AStarPathfinder(map,layer),true);
  var a=crowd.AddAgent(1,1,5,f64.FromInt(3)); var b=crowd.AddAgent(3,8,5,f64.FromInt(3));
  crowd.SetDestination(1,8,5); crowd.SetDestination(3,1,5);
  for(int i=0;i<1500;i++)
  {
   crowd.Update(f64.Ratio(1,30),2);
   if(F64Vector3D.Distance(a.position,b.position)<f64.Ratio(7,10)) throw new Exception("Overlap");
  }
  if(crowd.completedDestinations!=2) throw new Exception("Head on did not resolve");
  if(crowd.TrySetObstacle(10,new[]{new GridCell(a.cellX,a.cellZ)})) throw new Exception("Occupied placement");
  var crossing=new GridCrowd(map,new DynamicGrid(map),new AStarPathfinder(map));
  var c=crossing.AddAgent(10,3,3,f64.FromInt(3)); var d=crossing.AddAgent(20,4,3,f64.FromInt(3));
  crossing.SetDestination(10,4,4); crossing.SetDestination(20,3,4);
  for(int i=0;i<600;i++) { crossing.Update(f64.Ratio(1,30),1); if(F64Vector3D.Distance(c.position,d.position)<f64.Ratio(7,10)) throw new Exception("Diagonal collision"); }
  if(crossing.completedDestinations!=2) throw new Exception("Budget starvation");
  var dyn=new DynamicGrid(map); var replanning=new GridCrowd(map,dyn,new AStarPathfinder(map,dyn));
  var mover=replanning.AddAgent(1,1,1,f64.FromInt(3)); replanning.SetDestination(1,8,1);
  replanning.Update(f64.Ratio(1,30),1);
  if(!replanning.TrySetObstacle(91,new[]{new GridCell(5,1)})) throw new Exception("Future blockage rejected");
  for(int i=0;i<600;i++) replanning.Update(f64.Ratio(1,30),1);
  if(replanning.completedDestinations!=1 || replanning.replanCount<1 || mover.cellX!=8 || mover.cellZ!=1) throw new Exception("Replan lost goal");
  var corridorCells=new bool[10]; Array.Fill(corridorCells,true);
  var corridorMap=new GridMap(10,1,f64.One,F64Vector3D.Zero,corridorCells,new f64[10],f64.One,false);
  var narrow=new GridCrowd(corridorMap,new DynamicGrid(corridorMap),new AStarPathfinder(corridorMap));
  var l=narrow.AddAgent(1,2,0,f64.One); var r=narrow.AddAgent(3,7,0,f64.One);
  narrow.SetDestination(1,7,0); narrow.SetDestination(3,2,0);
  for(int i=0;i<600;i++){ narrow.Update(f64.Ratio(1,30),1); if(F64Vector3D.Distance(l.position,r.position)<f64.Ratio(7,10)) throw new Exception("Narrow overlap"); }
  Console.WriteLine("PASS diagonal crossing, high-ID budget, future blockage replan retains goal, narrow corridor safe");
  Console.WriteLine("PASS opposing agents yield, no overlap, both destinations reached, occupied obstacle rejected");
 }
}




