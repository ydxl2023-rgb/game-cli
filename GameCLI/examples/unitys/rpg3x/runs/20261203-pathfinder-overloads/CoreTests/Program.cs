using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program
{
 static void Check(bool b,string name){if(!b)throw new Exception(name);}
 static void Main()
 {
  var walk=new bool[64];Array.Fill(walk,true);
  var map=new GridMap(8,8,f64.FromInt(2),F64Vector3D.FromFloat(-10,0,20),walk,new f64[64],f64.One,true);
  var nav=new PathfinderService(map);
  var start=F64Vector3D.FromFloat(-8.5f,99,22.5f);var goal=F64Vector3D.FromFloat(3,77,33);
  Check(nav.TryWorldToCell(start,out var cell)&&cell.x==0&&cell.z==1,"offset floor conversion");
  Check(nav.TryFindPath(start,goal,out var world)&&world.cells[0].x==0,"world path");
  Check(nav.TryFindPath(new GridCell(0,1),new GridCell(6,6),out var cells)&&cells.cost==world.cost,"cell equivalence");
  Check(nav.TryFindPath(0,1,6,6,out var ints)&&ints.cost==world.cost,"int equivalence");
  Check(!nav.TryFindPath(F64Vector3D.FromFloat(-11,0,20),goal,out var bad)&&bad.status==PathStatus.InvalidStart,"invalid start");
  Check(!nav.TryFindPath(start,F64Vector3D.FromFloat(6,0,22),out bad)&&bad.status==PathStatus.InvalidGoal,"exclusive max");
  Check(nav.TryAddAgent(1,start,f64.One),"register world");
  Check(nav.TryGetAgentState(1,out var state)&&state.position==nav.GetCellCenter(cell),"snaps cell center");
  Check(!nav.TryAddAgent(1,goal,f64.One)&&!nav.TryAddAgent(2,start,f64.One),"duplicate occupied");
  Check(!nav.TryAddAgent(2,goal,f64.Zero)&&!nav.TryGetAgentState(2,out _),"invalid speed atomic");
  Check(nav.TrySetDestination(1,goal)&&!nav.TrySetDestination(99,goal),"destination acceptance");
  Check(!nav.TrySetDestination(1,F64Vector3D.FromFloat(6,0,22)),"outside goal rejected");
  var wall=new GridCell[8];for(int i=0;i<8;i++)wall[i]=new GridCell(3,i);
  Check(nav.TrySetObstacle(4,wall),"wall insertion");
  Check(!nav.TryFindPath(start,goal,out bad)&&bad.status==PathStatus.Unreachable,"unreachable diagnostic");
  Check(nav.IsBlocked(new GridCell(3,2))&&nav.IsBlocked(nav.GetCellCenter(3,2)),"blocked overloads");
  var single=new PathfinderService(map,new PathfinderOptions{avoidance=false});
  single.AddAgent(1,cell,f64.One);Check(single.TrySetDestination(1,goal),"independent accepted");
  single.Update(f64.Ratio(1,10),0);Check(!single.TrySetDestination(1,cell),"independent moving rejected");
  Console.WriteLine("PASS integer/cell/world equivalence, negative origin, nonunit size, ignored Y, exclusive bounds, failure statuses, registration atomicity, destination modes");
 }
}
