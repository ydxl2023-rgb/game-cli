using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program {
 static void WallRetarget() {
 var cells=new bool[400];Array.Fill(cells,true);
 for(int x=0;x<20;x++)cells[6*20+x]=false;
 var map=new GridMap(20,20,f64.One,F64Vector3D.Zero,cells,new f64[400],f64.One,true);
 var layer=new DynamicGrid(map);var crowd=new GridCrowd(map,layer,new AStarPathfinder(map,layer),true,null,0);
 var a=crowd.AddAgent(1,5,5,f64.One);crowd.SetDestination(1,15,5);
 int backwards=0;for(int tick=0;tick<90;tick++){
 if(tick%6==0)crowd.SetDestination(1,15+(tick/6)%2,5);
 var old=a.position;crowd.Update(f64.Ratio(1,30),1);
 if(a.position.X<old.X)backwards++;
 }
 Console.WriteLine("wall pursuit backwards="+backwards+" x="+a.position.X);
 if(backwards!=0||a.position.X<f64.FromInt(8))throw new Exception("wall pursuit retarget shakes or stalls");
 Console.WriteLine("PASS frequent wall-side retarget preserves adjacent segment");
 }
 static void LongRetarget() {
 var cells=new bool[400];Array.Fill(cells,true);
 var map=new GridMap(20,20,f64.One,F64Vector3D.Zero,cells,new f64[400],f64.One,true);
 var layer=new DynamicGrid(map);var crowd=new GridCrowd(map,layer,new AStarPathfinder(map,layer),true,null,0);
 var a=crowd.AddAgent(1,5,5,f64.One);crowd.SetDestination(1,15,5);crowd.Update(f64.Ratio(1,5),1);
 var old=a.position;crowd.SetDestination(1,5,15);crowd.Update(f64.Ratio(1,30),1);
 if(a.position.Z<=old.Z)throw new Exception("long shortcut ignored replacement target");
 Console.WriteLine("PASS long shortcut retarget turns on next tick");
 }
 static void Main() {
 LongRetarget();
 WallRetarget();
 var cells=new bool[400];Array.Fill(cells,true);
 var map=new GridMap(20,20,f64.One,F64Vector3D.Zero,cells,new f64[400],f64.One,true);
 var layer=new DynamicGrid(map);var crowd=new GridCrowd(map,layer,new AStarPathfinder(map,layer),false);
 var agent=crowd.AddAgent(1,5,5,f64.One);
 crowd.SetDestination(1,15,5);crowd.Update(f64.Ratio(1,5),1);
 var before=agent.position;
 crowd.StopImmediately(1);crowd.SetDestination(1,15,5);crowd.Update(f64.Ratio(1,10),1);
 Console.WriteLine("before="+before.X+" after="+agent.position.X);
 if(agent.position.X<=before.X) throw new Exception("Retarget reverses towards previous center");
 Console.WriteLine("PASS off-center adjacent segment retains forward motion");
 if(GridPathSmoother.CanShortcut(map,layer,new GridCell(5,5),new GridCell(6,6),null,true)==false)throw new Exception("flat shortcut rejected");
 layer.SetObstacle(9,new[]{new GridCell(5,6)});
 if(GridPathSmoother.CanShortcut(map,layer,new GridCell(5,5),new GridCell(6,6),null,true))throw new Exception("blocked corner shortcut accepted");
 Console.WriteLine("PASS conservative blocked corner rejected");
 }
}
