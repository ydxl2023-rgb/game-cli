using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program
{
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static void Main(string[] args)
 {
  var walk=new bool[128*128];Array.Fill(walk,true);var heights=new f64[walk.Length];Array.Fill(heights,f64.FromInt(3));
  var map=new GridMap(128,128,f64.One,F64Vector3D.Zero,walk,heights,f64.One,true);
  var nav=new PathfinderService(map);var center=F64Vector3D.FromFloat(64.5f,9,64.5f);
  var results=new List<object>();
  foreach(FormationShape shape in Enum.GetValues<FormationShape>())
  {
   var options=new FormationOptions{shape=shape,nodeCount=20,radius=f64.FromInt(10),innerRadius=f64.FromInt(4),width=f64.FromInt(18),depth=f64.FromInt(14),topWidth=f64.FromInt(10)};
   var nodes=nav.GetFormationContour(center,options);
   Check(nodes.Count==20,"count");Check(nodes.All(n=>n.position.Y==f64.FromInt(9)&&n.navigationPosition.Y==f64.FromInt(3)),"separate geometry and terrain height");
   Check(nodes.All(n=>n.status==FormationNodeStatus.Walkable),"inside walkability");
   results.Add(new {shape=shape.ToString(),nodes=nodes.Select(n=>new{x=n.position.X.Double-64.5,z=n.position.Z.Double-64.5,index=n.slotIndex})});
   var original=nodes[0].position;
   options.rotationDegrees=f64.FromInt(90);
   var rotated=nav.GetFormationContour(center,options);
   var delta=original-center;var changed=rotated[0].position-center;
   Check(Math.Abs(changed.X.Double-delta.Z.Double)<0.001&&Math.Abs(changed.Z.Double+delta.X.Double)<0.001,"rotation");
   Check(nodes[0].position==original,"snapshot");
   bool refused=false;try{((IList<FormationNode>)nodes)[0]=default;}catch(NotSupportedException){refused=true;}
   Check(refused,"read only result");
  }
  var first=nav.GetFormationContour(center)[0];Check(nav.TrySetObstacle(1,new[]{first.cell}),"obstacle");
  Check(nav.GetFormationContour(center)[0].status==FormationNodeStatus.Blocked,"dynamic marked not removed");
  nav.RemoveObstacle(1);
  var tiny=nav.GetFormationContour(center,new FormationOptions{radius=f64.Ratio(1,100)});
  Check(tiny.Count==12&&tiny.All(n=>n.sharesCell),"duplicate cells retained");
  var outside=nav.GetFormationContour(F64Vector3D.FromFloat(-1000,0,-1000));
  Check(outside.All(n=>n.status==FormationNodeStatus.OutsideMap&&n.cell.x==-1),"outside retained");
  var fromCell=nav.GetFormationContour(new GridCell(64,64));
  Check(fromCell[0].position==nav.GetFormationContour(64,64)[0].position,"cell overload");
  if(args.Length>0)File.WriteAllText(args[0],JsonSerializer.Serialize(results,new JsonSerializerOptions{WriteIndented=true}));
  Console.WriteLine("PASS all shapes/count/order/rotation, geometry versus baked height, immutable snapshots, dynamic blocking, duplicate cells, outside nodes, cell overloads");
 }
}
