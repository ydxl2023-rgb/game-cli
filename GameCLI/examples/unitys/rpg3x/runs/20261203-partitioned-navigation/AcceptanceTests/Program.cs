using System;
using System.Linq;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
class Program
{
 static int queries;
 static void Need(bool value,string name) { if(!value) throw new Exception(name); }
 static PathfinderService Service(GridMap map, bool partition) { return new PathfinderService(map,new PathfinderOptions {algorithm=partition ? Enum.Parse<PathfinderAlgorithm>("Partitioned"):PathfinderAlgorithm.Standard,clusterSize=16}); }
 static void Check(GridMap map,PathfinderService standard,PathfinderService partition,int sx,int sz,int gx,int gz)
 {
  var a=standard.FindPath(sx,sz,gx,gz);var b=partition.FindPath(sx,sz,gx,gz);queries++;
  Need(a.status==b.status,$"status {queries}: {a.status}/{b.status}");
  if(b.status!=PathStatus.Success)return;
  var penalty=new GridClearance(map,2,f64.FromInt(2));long cost=0;
  Need(b.cells[0].x==sx&&b.cells[0].z==sz&&b.cells[b.cells.Count-1].x==gx&&b.cells[b.cells.Count-1].z==gz,"endpoints");
  for(int i=1;i<b.cells.Count;i++) {
   var p=b.cells[i-1];var n=b.cells[i];int dx=Math.Abs(n.x-p.x),dz=Math.Abs(n.z-p.z);
   Need(dx<=1&&dz<=1&&dx+dz>0,"adjacency");Need(map.CanCross(p.x,p.z,n.x,n.z),"height/static");
   if(dx*dz!=0) { Need(map.diagonal,"diagonal disabled");Need(map.CanCross(p.x,p.z,n.x,p.z)&&map.CanCross(p.x,p.z,p.x,n.z)&&map.CanCross(n.x,p.z,n.x,n.z)&&map.CanCross(p.x,n.z,n.x,n.z),"corner"); }
   cost+= (dx*dz!=0?6074000999L:4294967296L)+penalty.GetPenalty(n.x,n.z).Raw;
  }
  Need(cost==b.cost.Raw,"exact cost");
  var again=partition.FindPath(sx,sz,gx,gz);
  Need(again.cost==b.cost&&again.cells.Select(c=>$"{c.x}:{c.z}").SequenceEqual(b.cells.Select(c=>$"{c.x}:{c.z}")),"determinism");
 }
 static GridMap Map(int size,bool[] cells,f64[] heights,bool diagonal=true) {return new GridMap(size,size,f64.One,F64Vector3D.FromFloat(-542,0,-506),cells,heights,f64.Ratio(1,2),diagonal);}
 static void Main()
 {
  var random=new Random(90210);
  for(int test=0;test<20;test++) {
   int n=13;var cells=Enumerable.Range(0,n*n).Select(i=>random.NextDouble()>.1).ToArray();
   var map=Map(n,cells,new f64[n*n]);
   foreach(int preferred in new[]{0,1,2,5})foreach(int weight in new[]{0,2}) {
    var clearance=new GridClearance(map,preferred,f64.FromInt(weight));
    for(int z=0;z<n;z++)for(int x=0;x<n;x++) {
     int dist=Math.Min(Math.Min(x+1,n-x),Math.Min(z+1,n-z));
     for(int zz=0;zz<n;zz++)for(int xx=0;xx<n;xx++)if(!cells[zz*n+xx])dist=Math.Min(dist,Math.Max(Math.Abs(xx-x),Math.Abs(zz-z)));
     Need(clearance.GetPenalty(x,z)==f64.FromInt(Math.Max(0,preferred-dist)*weight),"clearance distance");
    }
   }
  }

  for(int scenario=0;scenario<60;scenario++) {
   int size=32+scenario%4*8;var cells=new bool[size*size];var heights=new f64[cells.Length];
   for(int i=0;i<cells.Length;i++){cells[i]=random.NextDouble()>.23;heights[i]=scenario%3==0?f64.FromInt(random.Next(3)):f64.Zero;}
   var map=Map(size,cells,heights,scenario%2==0);var a=Service(map,false);var b=Service(map,true);
   for(int q=0;q<30;q++)Check(map,a,b,random.Next(size),random.Next(size),random.Next(size),random.Next(size));
  }
  {
   int size=64;var cells=Enumerable.Repeat(true,size*size).ToArray();for(int z=0;z<16;z++)cells[z*size+8]=false;
   var map=Map(size,cells,new f64[cells.Length]);var a=Service(map,false);var b=Service(map,true);Check(map,a,b,2,2,12,2);
   for(int x=0;x<size;x++)if(x!=10&&x!=50)cells[32*size+x]=false;
   map=Map(size,cells,new f64[cells.Length]);a=Service(map,false);b=Service(map,true);
   foreach(var service in new[]{a,b})Need(service.TrySetObstacle(9,new[]{new GridCell(10,32)}),"dynamic add");
   Check(map,a,b,3,25,3,40);
   foreach(var service in new[]{a,b})Need(service.TrySetObstacle(9,new[]{new GridCell(10,32),new GridCell(50,32)}),"dynamic close");
   Check(map,a,b,3,25,3,40);
   foreach(var service in new[]{a,b})service.RemoveObstacle(9);Check(map,a,b,3,25,3,40);
  }
  {
   int size=1024;var map=Map(size,Enumerable.Repeat(true,size*size).ToArray(),new f64[size*size]);var b=Service(map,true);var a=Service(map,false);
   Check(map,a,b,0,0,1023,1023);Check(map,a,b,1023,0,0,1023);
   Need(b.TryAddAgent(1,map.GetCenter(15,15),f64.FromInt(5)),"manual add");int searches=b.totalSearches;
   for(int i=0;i<100;i++)b.MoveAgent(1,F64Vector3D.FromFloat(1,0,0),f64.Ratio(1,10));
   Need(b.TryGetAgentState(1,out var state)&&state.cellX>32,"manual crosses partitions");Need(b.totalSearches==searches,"manual zero search");
  }
  {
   int size=64;var cells=Enumerable.Repeat(true,size*size).ToArray();
   for(int z=0;z<size;z++)if(z!=20&&z!=44)cells[z*size+32]=false;
   var map=Map(size,cells,new f64[cells.Length]);var service=Service(map,true);
   Need(service.TryAddAgent(1,map.GetCenter(4,20),f64.FromInt(8)),"crowd add");
   service.SetDestination(1,58,20);
   for(int i=0;i<5;i++)service.Update(f64.Ratio(1,10),1);
   int initial=service.totalSearches;
   Need(initial>0,"initial route computed");
   Need(service.TrySetObstacle(99,new[]{new GridCell(32,20)}),"block cross-region portal");
   bool arrived=false,alternate=false;
   for(int i=0;i<2000;i++) {
    service.Update(f64.Ratio(1,10),1);Need(service.TryGetAgentState(1,out var state),"registered state");
    Need(!(state.cellX==32&&state.cellZ==20),"no blocked portal entry");
    if(state.cellZ>=40)alternate=true;
    if(state.cellX==58&&state.cellZ==20){arrived=true;break;}
   }
   Need(arrived&&alternate,"rerouted via alternate partition portal and arrived");
   Need(service.totalSearches>initial&&service.replanCount>0,"dynamic invalidation replans");
   Console.WriteLine($"CROWD PASS searches={service.totalSearches} replans={service.replanCount} initial={initial}");
   service.RemoveObstacle(99);service.SetDestination(1,4,20);
   arrived=false;
   for(int i=0;i<1500;i++) {
    service.Update(f64.Ratio(1,10),1);service.TryGetAgentState(1,out var state);
    if(state.cellX==4&&state.cellZ==20){arrived=true;break;}
   }
   Need(arrived,"return after obstacle removal");
  }
  Console.WriteLine($"PASS independent {queries} comparisons, legality/cost/determinism, dynamic doors, same-region detour, 1024 corners, direct movement");
 }
}
