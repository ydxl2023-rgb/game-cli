using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

// Isolated prototype: no production source references this candidate.
static class Candidate
{
 public static int Build(GridMap map, DynamicGrid layer, IReadOnlyList<F64Vector3D> path,
     List<F64Vector3D> output, bool safety, bool hull = false)
 {
  output.Clear(); output.Add(path[0]); int accepted=0;
  for(int i=1;i<path.Count-1;i++)
  {
   var a=path[i-1]; var b=path[i]; var c=path[i+1];
   var incoming=b-a; var outgoing=c-b;
   var left=F64Vector3D.Length(incoming); var right=F64Vector3D.Length(outgoing);
   if(left==f64.Zero||right==f64.Zero){output.Add(b);continue;}
   incoming/=left;outgoing/=right;
   if(F64Vector3D.Dot(incoming,outgoing)>f64.Ratio(999,1000)){output.Add(b);continue;}
   var trim=f64.Min(map.cellSize*f64.Ratio(2,5),f64.Min(left,right)*f64.Ratio(1,4));
   bool valid=false;
   for(int attempt=0;attempt<3&&!valid;attempt++,trim*=f64.Half)
   {
    var entry=b-incoming*trim;var exit=b+outgoing*trim;
    var previous=entry;valid=!safety||(hull?HullClear(map,layer,entry,b,exit):Clear(map,layer,output[output.Count-1],entry));
    for(int j=1;j<=8&&valid&&!hull;j++)
    {
     var t=f64.Ratio(j,8);var u=f64.One-t;
     var point=entry*(u*u)+b*(f64.Two*u*t)+exit*(t*t);
     valid=!safety||Clear(map,layer,previous,point);previous=point;
    }
    valid=valid&&(!safety||hull||Clear(map,layer,exit,c));
    if(valid)
    {
     output.Add(entry);
     for(int j=1;j<=8;j++)
     {
      var t=f64.Ratio(j,8);var u=f64.One-t;
      output.Add(entry*(u*u)+b*(f64.Two*u*t)+exit*(t*t));
     }
     accepted++;
    }
   }
   if(!valid)output.Add(b);
  }
  output.Add(path[path.Count-1]);return accepted;
 }
 static bool HullClear(GridMap map,DynamicGrid layer,F64Vector3D a,F64Vector3D b,F64Vector3D c)
 {
  var r=map.cellSize*f64.Half;
  int minX=f64.FloorToInt((f64.Min(f64.Min(a.X,b.X),c.X)-r-map.origin.X)/map.cellSize);
  int maxX=f64.FloorToInt((f64.Max(f64.Max(a.X,b.X),c.X)+r-map.origin.X)/map.cellSize);
  int minZ=f64.FloorToInt((f64.Min(f64.Min(a.Z,b.Z),c.Z)-r-map.origin.Z)/map.cellSize);
  int maxZ=f64.FloorToInt((f64.Max(f64.Max(a.Z,b.Z),c.Z)+r-map.origin.Z)/map.cellSize);
  for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++)
   if(layer.IsBlocked(x,z)||map.GetHeight(x,z)!=b.Y)return false;
  return a.Y==b.Y&&b.Y==c.Y;
 }
 public static bool Clear(GridMap map,DynamicGrid layer,F64Vector3D a,F64Vector3D b)
 {
  var r=map.cellSize*f64.Half;
  int minX=f64.FloorToInt((f64.Min(a.X,b.X)-r-map.origin.X)/map.cellSize);
  int maxX=f64.FloorToInt((f64.Max(a.X,b.X)+r-map.origin.X)/map.cellSize);
  int minZ=f64.FloorToInt((f64.Min(a.Z,b.Z)-r-map.origin.Z)/map.cellSize);
  int maxZ=f64.FloorToInt((f64.Max(a.Z,b.Z)+r-map.origin.Z)/map.cellSize);
  for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++)
  {
   var min=map.origin+new F64Vector3D(f64.FromInt(x)*map.cellSize,f64.Zero,f64.FromInt(z)*map.cellSize);
   var lo=f64.Zero;var hi=f64.One;
   if(Slab(a.X,b.X-a.X,min.X-r,min.X+map.cellSize+r,ref lo,ref hi)&&
      Slab(a.Z,b.Z-a.Z,min.Z-r,min.Z+map.cellSize+r,ref lo,ref hi)&&
      (layer.IsBlocked(x,z)||map.GetHeight(x,z)!=a.Y||b.Y!=a.Y))return false;
  }
  return true;
 }
 static bool Slab(f64 origin,f64 delta,f64 min,f64 max,ref f64 lo,ref f64 hi)
 {
  if(delta==f64.Zero)return origin>=min&&origin<=max;
  var a=(min-origin)/delta;var b=(max-origin)/delta;
  lo=f64.Max(lo,f64.Min(a,b));hi=f64.Min(hi,f64.Max(a,b));return lo<=hi;
 }
}
