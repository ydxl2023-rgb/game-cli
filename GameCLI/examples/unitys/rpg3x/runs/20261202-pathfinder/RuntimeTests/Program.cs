using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

class Program
{
    static int checks;
    static void Check(bool ok)
    {
        if (!ok)
            throw new Exception("Failed check " + checks);
        checks++;
    }
    static GridMap Map(int w, int h, bool[] cells, bool diagonal, f64[] heights = null)
    {
        return new GridMap(w,h,f64.One,new F64Vector3D(f64.FromInt(-2),f64.Zero,f64.FromInt(-2)),
            cells,heights ?? new f64[w*h],f64.One,diagonal);
    }
    static long Dijkstra(int w,int h,bool[] cells,bool diagonal)
    {
        var distances = new long[w*h];
        Array.Fill(distances,long.MaxValue);
        distances[0]=0;
        var visited=new bool[w*h];
        for(int k=0;k<w*h;k++)
        {
            int best=-1;
            for(int i=0;i<w*h;i++)
            {
                if(!visited[i] && (best<0 || distances[i]<distances[best]))
                    best=i;
            }
            if(best<0 || distances[best]==long.MaxValue)
                break;
            visited[best]=true;
            int x=best%w;
            int z=best/w;
            for(int dz=-1;dz<=1;dz++)
            {
                for(int dx=-1;dx<=1;dx++)
                {
                    int nx=x+dx;
                    int nz=z+dz;
                    bool diag=dx!=0 && dz!=0;
                    if((dx==0 && dz==0)||nx<0||nz<0||nx>=w||nz>=h||!cells[nz*w+nx]||(!diagonal&&diag))
                        continue;
                    if(diag && (!cells[z*w+nx] || !cells[nz*w+x]))
                        continue;
                    distances[nz*w+nx]=Math.Min(distances[nz*w+nx],distances[best]+(diag?6074000999L:4294967296L));
                }
            }
        }
        return distances[w*h-1];
    }
    static void Main()
    {
        var random=new Random(42);
        for(int n=0;n<400;n++)
        {
            int w=2+random.Next(9);
            int h=2+random.Next(9);
            var cells=new bool[w*h];
            for(int i=0;i<cells.Length;i++)
                cells[i]=random.NextDouble()>.3;
            cells[0]=true;
            cells[cells.Length-1]=true;
            bool diagonal=n%2==0;
            var finder=new AStarPathfinder(Map(w,h,cells,diagonal));
            var result=finder.FindPath(0,0,w-1,h-1);
            long expected=Dijkstra(w,h,cells,diagonal);
            Check(expected==long.MaxValue?result.status==PathStatus.Unreachable:
                result.status==PathStatus.Success && result.cost.Raw==expected);
            var repeat=finder.FindPath(0,0,w-1,h-1);
            Check(result.cells.Count==repeat.cells.Count);
            for(int i=0;i<result.cells.Count;i++)
                Check(result.cells[i].x==repeat.cells[i].x && result.cells[i].z==repeat.cells[i].z);
        }
        var corner=new AStarPathfinder(Map(2,2,new[]{true,false,false,true},true));
        Check(corner.FindPath(0,0,1,1).status==PathStatus.Unreachable);
        Check(corner.FindPath(0,0,0,0).cells.Count==1);
        Check(corner.FindPath(-1,0,0,0).status==PathStatus.InvalidStart);
        Check(corner.FindPath(0,0,1,0).status==PathStatus.InvalidGoal);
        var heights=new[]{f64.Zero,f64.Two};
        var source=new[]{true,true};
        var map=Map(2,1,source,false,heights);
        source[0]=false;
        heights[1]=f64.Zero;
        Check(map.IsWalkable(0,0) && map.GetHeight(1,0)==f64.Two);
        Check(new AStarPathfinder(map).FindPath(0,0,1,0).status==PathStatus.Unreachable);
        Check(map.TryWorldToCell(map.GetCenter(1,0),out int x,out int z) && x==1 && z==0);
        Check(!map.TryWorldToCell(new F64Vector3D(f64.Zero,f64.Zero,f64.FromInt(-2)),out _,out _));
        Check(!map.TryWorldToCell(new F64Vector3D(f64.FromRaw(f64.FromInt(-2).Raw-1),f64.Zero,f64.FromInt(-2)),out _,out _));
        bool rejected=false;
        try
        {
            Map(int.MaxValue,2,Array.Empty<bool>(),false);
        }
        catch(OverflowException)
        {
            rejected=true;
        }
        Check(rejected);
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new{passed=true,randomMaps=400,checks}));
    }
}
