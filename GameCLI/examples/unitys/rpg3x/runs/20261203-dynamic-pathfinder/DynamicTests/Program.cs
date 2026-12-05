using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program
{
 static void Check(bool b){if(!b)throw new Exception("Failed");}
 static void Main(){
 var cells=new bool[64*64];Array.Fill(cells,true);
 var map=new GridMap(64,64,f64.One,F64Vector3D.Zero,cells,new f64[cells.Length],f64.One,true);
 var layer=new DynamicGrid(map);var full=new AStarPathfinder(map,layer);var hier=new HierarchicalPathfinder(map,8,layer);
 var original=full.FindPath(1,1,60,1);
 layer.SetObstacle(1,new[]{new GridCell(10,1)});Check(!layer.IsPathValid(original));Check(layer.IsPathValid(full.FindPath(1,1,60,1)));
 long rev=layer.revision;layer.SetObstacle(2,new[]{new GridCell(10,1)});Check(layer.revision==rev);layer.RemoveObstacle(1);Check(layer.IsBlocked(10,1));
 try{layer.SetObstacle(2,new[]{new GridCell(3,3),new GridCell(-1,0)});throw new Exception("Accepted invalid");}catch(ArgumentOutOfRangeException){}
 Check(layer.IsBlocked(10,1)&&!layer.IsBlocked(3,3));layer.RemoveObstacle(2);Check(layer.IsPathValid(original));
 layer.SetObstacle(1,new[]{new GridCell(2,1)});Check(!layer.CanTraverse(1,1,2,2));
 layer.SetObstacle(1,new[]{new GridCell(3,1)});Check(!layer.IsBlocked(2,1)&&layer.IsBlocked(3,1));layer.RemoveObstacle(1);
 var wall=new GridCell[63];for(int z=0;z<63;z++)wall[z]=new GridCell(32,z);layer.SetObstacle(8,wall);
 var result=hier.FindPath(1,1,60,1);Check(result.status==PathStatus.Success&&layer.IsPathValid(result));
 layer.SetObstacle(9,new[]{new GridCell(32,63)});Check(hier.FindPath(1,1,60,1).status==PathStatus.Unreachable);
 layer.RemoveObstacle(9);Check(hier.FindPath(1,1,60,1).status==PathStatus.Success);
 Console.WriteLine("PASS replacement, overlap, revision, atomic validation, diagonal, invalidation, hierarchical fallback, restore");
 }
}
