using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program{
static F64Vector3D V(double x,double z)=>new F64Vector3D(f64.FromDouble(x),f64.Zero,f64.FromDouble(z));
static void Check(bool b,string n){if(!b)throw new Exception(n);Console.WriteLine("PASS "+n);}
static F64Vector3D P(PathfinderService n){n.TryGetAgentState(1,out var a);return a.position;}
static PathfinderService Create(){var a=new bool[100];Array.Fill(a,true);for(int z=0;z<10;z++)a[z*10+5]=false;return new PathfinderService(new GridMap(10,10,f64.One,F64Vector3D.Zero,a,new f64[100],f64.One,true),new PathfinderOptions{smoothPaths=false});}
static void Main(){
var n=Create();n.AddAgent(1,1,1,f64.FromInt(3));var a=P(n);n.MoveAgent(1,V(1,1),f64.Ratio(1,10));Check(Math.Abs(F64Vector3D.Distance(a,P(n)).Double-.3)<.00001,"diagonal normalized speed");a=P(n);n.MoveAgent(1,V(-1,0),f64.Ratio(1,10));Check(P(n).X<a.X&&P(n).Z==a.Z,"instant non-center turn");
n.MoveAgent(1,V(1,0),f64.FromInt(10));Check(P(n).X<f64.FromInt(5),"large delta cannot cross wall");a=P(n);n.MoveAgent(1,V(1,1),f64.One);Check(P(n).X<f64.FromInt(5)&&P(n).Z>a.Z,"wall sliding");n.MoveAgent(1,V(-1,0),f64.FromInt(10));Check(P(n).X>=f64.Zero,"world bound");Check(n.totalSearches==0,"direct movement never searches");a=P(n);n.StopAgentImmediately(1);Check(P(n)==a&&!n.HasDestination(1),"immediate stop preserves position");
n.SetDestination(1,3,3);Check(P(n)==a,"switch to path does not teleport");for(int i=0;i<100;i++)n.Update(f64.Ratio(1,30),1);Check(n.totalSearches>0,"path mode searches normally");a=P(n);n.MoveAgent(1,V(0,-1),f64.Ratio(1,10));Check(!n.HasDestination(1)&&P(n).Z<a.Z,"path to direct clears route");
var blocked=Create();blocked.AddAgent(1,1,1,f64.FromInt(3));blocked.TrySetObstacle(7,new[]{new GridCell(2,1)});blocked.MoveAgent(1,V(1,0),f64.One);Check(P(blocked).X<f64.FromInt(2),"dynamic block");
var crowd=Create();crowd.AddAgent(1,1,1,f64.FromInt(3));crowd.AddAgent(2,2,1,f64.One);crowd.MoveAgent(1,V(1,0),f64.One);Check(P(crowd).X<f64.FromInt(2),"other agent reservation");
var tiles=new bool[25];Array.Fill(tiles,true);tiles[1*5+2]=false;tiles[2*5+1]=false;
var corners=new PathfinderService(new GridMap(5,5,f64.One,F64Vector3D.Zero,tiles,new f64[25],f64.One,true));corners.AddAgent(1,1,1,f64.FromInt(3));corners.MoveAgent(1,V(1,1),f64.FromInt(3));Check(P(corners).X<f64.FromInt(2)&&P(corners).Z<f64.FromInt(2),"blocked corner cannot be cut");
Array.Fill(tiles,true);var heights=new f64[25];for(int z=0;z<5;z++)heights[z*5+2]=f64.FromInt(4);var cliff=new PathfinderService(new GridMap(5,5,f64.One,F64Vector3D.Zero,tiles,heights,f64.One,true));cliff.AddAgent(1,1,1,f64.FromInt(3));cliff.MoveAgent(1,V(1,0),f64.FromInt(2));Check(P(cliff).X<f64.FromInt(2),"step limit enforced");
var stoppedPath=Create();stoppedPath.AddAgent(1,1,1,f64.One);stoppedPath.SetDestination(1,4,1);stoppedPath.Update(f64.Ratio(1,10),1);a=P(stoppedPath);stoppedPath.StopAgentImmediately(1);stoppedPath.Update(f64.One,1);Check(P(stoppedPath)==a,"immediate stop during reserved segment has no drift");

}
}
