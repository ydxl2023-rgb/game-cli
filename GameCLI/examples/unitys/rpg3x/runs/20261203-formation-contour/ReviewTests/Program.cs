using System;
using System.Collections.Generic;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static void Main(){
 var walk=new bool[100];Array.Fill(walk,true);var map=new GridMap(10,10,f64.One,F64Vector3D.Zero,walk,new f64[100],f64.One,true);var nav=new PathfinderService(map);
 foreach(var shape in Enum.GetValues<FormationShape>()){
 var o=new FormationOptions{shape=shape,nodeCount=4096,radius=f64.Ratio(2,1000),innerRadius=f64.Ratio(1,1000),width=f64.Ratio(1,1000),depth=f64.Ratio(1,1000),topWidth=f64.Ratio(1,1000)};
 var nodes=nav.GetFormationContour(F64Vector3D.FromFloat(5.5f,12,5.5f),o);var unique=new HashSet<(long,long)>();
 foreach(var n in nodes){unique.Add((n.position.RawX,n.position.RawZ));Check(n.sharesCell,"duplicate cells flagged");Check(n.position.RawY==f64.FromInt(12).Raw,"height preserved");}
 Check(nodes.Count==4096&&unique.Count==4096,"tiny contour duplicate positions "+shape+" "+unique.Count);
 Console.WriteLine("PASS tiny4096 "+shape);
 }
 var settings=new FormationOptions{radius=f64.One,nodeCount=4};var center=F64Vector3D.FromFloat(.5f,10,.5f);var a=nav.GetFormationContour(center,settings);Check(a[0].status==FormationNodeStatus.Walkable,"walkable");Check(a[2].status==FormationNodeStatus.OutsideMap,"outside");
 nav.TrySetObstacle(1,new[]{a[0].cell});var b=nav.GetFormationContour(center,settings);Check(b[0].status==FormationNodeStatus.Blocked&&a[0].status==FormationNodeStatus.Walkable,"snapshot");
 bool rejected=false;try{((IList<FormationNode>)a)[0]=default;}catch(NotSupportedException){rejected=true;}Check(rejected,"readonly list");
 rejected=false;try{nav.GetFormationContour(F64Vector3D.FromRaw(long.MaxValue,0,long.MaxValue),settings);}catch(OverflowException){rejected=true;}Check(rejected,"checked center overflow");
 rejected=false;try{nav.GetFormationContour(center,new FormationOptions{shape=FormationShape.Star,radius=f64.FromInt(5),innerRadius=f64.FromInt(4)+f64.Ratio(9,10)});}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"convex star rejected");
 Console.WriteLine("PASS immutable slots, statuses, checked center overflow, convex star rejected");
 }
}