using System;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program {
 static void Check(bool b){if(!b)throw new Exception("failed");}
 static void Main(){
 var w=new bool[21*9];Array.Fill(w,true);var map=new GridMap(21,9,f64.One,F64Vector3D.Zero,w,new f64[w.Length],f64.One,true);
 var clear=new GridClearance(map,3,f64.Two);var a=new AStarPathfinder(map,null,clear);var p=a.FindPath(1,1,19,1);Check(p.status==PathStatus.Success);Check(System.Linq.Enumerable.Any(p.cells,c=>c.z>=2));
 var zero=new AStarPathfinder(map,null,new GridClearance(map,3,f64.Zero));Check(zero.FindPath(1,1,19,1).cost==new AStarPathfinder(map).FindPath(1,1,19,1).cost);
 Array.Fill(w,false);for(int x=0;x<21;x++)w[4*21+x]=true;map=new GridMap(21,9,f64.One,F64Vector3D.Zero,w,new f64[w.Length],f64.One,true);Check(new AStarPathfinder(map,null,new GridClearance(map,3,f64.Two)).FindPath(0,4,20,4).status==PathStatus.Success);
 var random=new Random(78);for(int t=0;t<100;t++){w=new bool[100];for(int i=0;i<100;i++)w[i]=random.NextDouble()>.2;w[0]=w[99]=true;map=new GridMap(10,10,f64.One,F64Vector3D.Zero,w,new f64[100],f64.One,true);clear=new GridClearance(map,3,f64.Two);a=new AStarPathfinder(map,null,clear);p=a.FindPath(0,0,9,9);var layer=new DynamicGrid(map);long[] d=new long[100];Array.Fill(d,long.MaxValue);d[0]=0;var done=new bool[100];for(int n=0;n<100;n++){int best=-1;for(int i=0;i<100;i++)if(!done[i]&&(best<0||d[i]<d[best]))best=i;if(best<0||d[best]==long.MaxValue)break;done[best]=true;for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){int x=best%10+dx;int z=best/10+dz;if(!layer.CanTraverse(best%10,best/10,x,z))continue;int j=z*10+x;long v=d[best]+(dx!=0&&dz!=0?6074000999L:4294967296L)+clear.GetPenalty(x,z).Raw;if(v<d[j])d[j]=v;}}Check(d[99]==long.MaxValue?p.status!=PathStatus.Success:p.cost.Raw==d[99]);}
 Console.WriteLine("PASS wall preference, narrow passage, zero compatibility, 100 weighted Dijkstra cases");
 }
}
