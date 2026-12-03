using System;
using System.Reflection;
using System.Threading.Tasks;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
var walk=new bool[49];
Array.Fill(walk,true);
for(int z=0;z<7;z++) walk[z*7+3]=false;
var map=new GridMap(7,7,f64.One,F64Vector3D.Zero,walk,new f64[49],f64.One,true);
var finder=new AStarPathfinder(map);
void Check(bool condition){if(!condition)throw new Exception("workspace regression");}
var first=finder.FindPath(0,0,2,6);
Check(first.status==PathStatus.Success);
long cost=first.cost.Raw;
for(int i=0;i<100;i++){
 Check(finder.FindPath(0,0,6,6).status==PathStatus.Unreachable);
 Check(finder.FindPath(2,6,0,0).cost.Raw==cost);
}
Check(first.cells[0].x==0 && first.cells[first.cells.Count-1].z==6 && first.cost.Raw==cost);
typeof(AStarPathfinder).GetField("generation",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(finder,int.MaxValue);
Check(finder.FindPath(0,0,2,6).cost.Raw==cost);
Parallel.For(0,100,i=>Check(finder.FindPath(0,0,2,6).cost.Raw==cost));
var regions=new int[49];
var allowed=new[]{false};
Check(finder.FindPath(0,0,2,6,regions,allowed).status==PathStatus.Unreachable);
Check(finder.FindPath(0,0,2,6).cost.Raw==cost);
Console.WriteLine("PASS reuse, failure recovery, immutable results, generation wrap, 100 concurrent calls, corridor recovery");
