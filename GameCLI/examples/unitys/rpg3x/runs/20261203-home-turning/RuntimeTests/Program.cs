using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program {
static void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("PASS "+n);}
static GridMap Map(){var cells=new bool[400];Array.Fill(cells,true);return new GridMap(20,20,f64.One,F64Vector3D.Zero,cells,new f64[400],f64.One,false);}
static GridCrowd Crowd(GridMap m){var d=new DynamicGrid(m);return new GridCrowd(m,d,new AStarPathfinder(m,d));}
static void Main(){
var m=Map();var c=Crowd(m);var a=c.AddAgent(1,1,1,f64.FromInt(3));c.SetDestination(1,18,1);
for(int i=0;i<100;i++){var p=a.position;c.Update(f64.Ratio(1,30),1);var d=(a.position.X-p.X).Double;if(d<.09999||d>.10001)throw new Exception("segment stall/overspeed "+i+" "+d);}
Check(Math.Abs(a.position.X.Double-11.5)<.0001,"100 consecutive ticks preserve speed across ten cells");
var before=a.position;c.SetDestination(1,11,18);c.Update(f64.One,1);Check(F64Vector3D.Distance(before,a.position).Double>2.0&&F64Vector3D.Distance(before,a.position).Double<=3.00001,"retarget mid-edge spends remaining budget same tick");
c.StopAgent(1);c.Update(f64.FromInt(5),1);var stopped=a.position;c.Update(f64.One,1);Check(a.position==stopped&&!c.HasDestination(1),"stop finishes only reserved edge");
var big=Crowd(m);var b=big.AddAgent(2,1,1,f64.FromInt(3));big.SetDestination(2,18,1);big.Update(f64.FromInt(2),1);Check(Math.Abs(b.position.X.Double-7.5)<.00001,"large delta traverses six cells without overspeed");
var conflict=Crowd(m);var x=conflict.AddAgent(1,1,5,f64.FromInt(3));var y=conflict.AddAgent(2,9,5,f64.FromInt(3));conflict.SetDestination(1,9,5);conflict.SetDestination(2,1,5);
for(int i=0;i<40;i++){var old=conflict.totalSearches;conflict.Update(f64.One,1);if(conflict.totalSearches-old>1)throw new Exception("budget");if(F64Vector3D.Distance(x.position,y.position)<f64.Ratio(7,10))throw new Exception("collision");}
Check(true,"large-delta opposing crowd separation and shared search budget");
}
}
