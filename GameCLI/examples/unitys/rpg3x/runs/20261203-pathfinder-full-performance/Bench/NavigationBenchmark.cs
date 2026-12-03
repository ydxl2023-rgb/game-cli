using System;
using System.Collections.Generic;
using System.Diagnostics;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;

public static class NavigationBenchmark
{
    [Serializable] public sealed class Result
    {
        public string name;
        public string environment = Environment.Version.ToString();
        public int samples, successes, failures, violations, searches, replans, completed, movedAgentTicks, distinctMoved;
        public double shortMeanMs, shortP95Ms, randomMeanMs, randomP95Ms;
        public int samePoint;
        public int obstacleChanges, skipped, waits, gc0, gc1, gc2;
        public long allocatedBytes, visited;
        public double searchMs, buildMs, meanMs, p50Ms, p95Ms, p99Ms, maxMs, totalCost;
        public bool allocationSupported;
    }
    public static List<Result> Run(string mode, Action<string> progress)
    {
        var output = new List<Result>();
        if (mode == "queries" || mode == "smoke")
        {
            foreach (int size in mode == "smoke" ? new[] {64} : new[] {64,128,256,500})
            foreach (string shape in new[] {"open","fence","maze","disconnected"})
            foreach (bool weighted in new[] {false,true})
            foreach (bool hierarchy in new[] {false,true})
            {
                var result = Queries(size, shape, weighted, hierarchy, mode == "smoke" ? 10 : 300);
                output.Add(result); progress(result.name + " " + result.meanMs.ToString("F3") + "ms");
            }
        }
        else
        {
            foreach (int size in new[] {128,500})
            foreach (int count in new[] {32,128,256,512})
            foreach (bool smooth in new[] {false,true})
            {
                var result = Crowd(size,count,smooth,count >=256 ? 8 : 2,"fence",600);
                output.Add(result); progress(result.name + " " + result.meanMs.ToString("F3") + "ms");
            }
            foreach (string shape in new[] {"crowded","disconnected","soak"})
            {
                var result = Crowd(128,128,true,8,shape,shape=="soak"?3000:600);
                output.Add(result); progress(result.name + " " + result.meanMs.ToString("F3") + "ms");
            }
        }
        return output;
    }
    static GridMap Map(int n,string shape)
    {
        var walk = new bool[n*n];
        for(int z=0;z<n;z++) for(int x=0;x<n;x++)
        {
            bool wall = shape=="disconnected" ? x==n/2 :
                shape=="maze" ? x>0 && x%12==0 && (x/12%2==0 ? z>3 : z<n-4) :
                shape=="open" ? false : x>0 && x%12==0 && z%24>=5;
            walk[z*n+x]=!wall;
        }
        return new GridMap(n,n,f64.One,F64Vector3D.Zero,walk,new f64[walk.Length],f64.One,true);
    }
    static List<GridCell> Cells(GridMap map)
    {
        var cells=new List<GridCell>();
        for(int z=0;z<map.height;z++) for(int x=0;x<map.width;x++)
            if(map.IsWalkable(x,z)) cells.Add(new GridCell(x,z));
        return cells;
    }
    static Result Queries(int n,string shape,bool weighted,bool hierarchical,int count)
    {
        var map=Map(n,shape); var cells=Cells(map); var random=new Random(731);
        var layer=new DynamicGrid(map);
        var r=new Result {name=$"query/{n}/{shape}/{weighted}/{hierarchical}/mixed-nearby-random/300sequential"};
        long t=Stopwatch.GetTimestamp();
        var clearance=weighted?new GridClearance(map,2,f64.FromInt(2)):null;
        IPathfinder finder=hierarchical?(IPathfinder)new HierarchicalPathfinder(map,16,null,clearance):new AStarPathfinder(map,null,clearance);
        r.buildMs=Ms(t);
        var starts=new GridCell[count]; var ends=new GridCell[count];
        for(int i=0;i<count;i++)
        {
            starts[i]=cells[random.Next(cells.Count)];
            if(i%2==0)
            {
                var a=starts[i]; int x=Math.Min(n-1,a.x+4);int z=Math.Min(n-1,a.z+4);
                ends[i]=a;
                for(int attempt=0;attempt<100;attempt++)
                {
                    x=Math.Max(0,Math.Min(n-1,a.x+random.Next(-8,9)));
                    z=Math.Max(0,Math.Min(n-1,a.z+random.Next(-8,9)));
                    int distance=Math.Max(Math.Abs(x-a.x),Math.Abs(z-a.z));
                    if(distance>=2 && map.IsWalkable(x,z)) {ends[i]=new GridCell(x,z);break;}
                }
            }
            else ends[i]=cells[random.Next(cells.Count)];
        }
        for(int i=0;i<16;i++) finder.FindPath(starts[i%count].x,starts[i%count].z,ends[i%count].x,ends[i%count].z);
        var times=new List<double>(count); var nearby=new List<double>();var distant=new List<double>();Start(r);
        for(int i=0;i<count;i++)
        {
            long before=GC.GetAllocatedBytesForCurrentThread();t=Stopwatch.GetTimestamp();
            var p=finder.FindPath(starts[i].x,starts[i].z,ends[i].x,ends[i].z);
            double elapsed=Ms(t);long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            times.Add(elapsed);r.allocatedBytes+=bytes;
            if(i%2==0) nearby.Add(elapsed);else distant.Add(elapsed);
            if(starts[i].x==ends[i].x && starts[i].z==ends[i].z) r.samePoint++;
            r.visited+=p.visitedCount;r.totalCost+=p.cost.Double;
            if(p.status==PathStatus.Success) {r.successes++;if(!layer.IsPathValid(p)) r.violations++;}
            else r.failures++;
        }
        nearby.Sort();distant.Sort();
        foreach(double value in nearby) r.shortMeanMs+=value/nearby.Count;
        foreach(double value in distant) r.randomMeanMs+=value/distant.Count;
        r.shortP95Ms=nearby[(int)Math.Ceiling(nearby.Count*.95)-1];
        r.randomP95Ms=distant[(int)Math.Ceiling(distant.Count*.95)-1];
        Finish(r,times);return r;
    }
    sealed class TimedFinder : IPathfinder
    {
        public IPathfinder inner;
        public double milliseconds;
        public GridPath FindPath(int sx,int sz,int gx,int gz)
        {
            long started=Stopwatch.GetTimestamp();
            var result=inner.FindPath(sx,sz,gx,gz);
            milliseconds+=Ms(started);
            return result;
        }
    }
    static Result Crowd(int n,int count,bool smooth,int budget,string shape,int ticks)
    {
        var map=Map(n,shape);var cells=Cells(map);var layer=new DynamicGrid(map);
        var r=new Result{name=$"crowd/{n}/{count}/smooth{smooth}/budget{budget}/{shape}/{ticks}"};
        long t=Stopwatch.GetTimestamp();var clearance=new GridClearance(map,2,f64.FromInt(2));
        var measured=new TimedFinder {inner=new HierarchicalPathfinder(map,16,layer,clearance)};
        var crowd=new GridCrowd(map,layer,measured,smooth,clearance);
        var agents=new GridAIAgent[count];var moved=new bool[count];var random=new Random(731);
        for(int i=0;i<count;i++)
        {
            var c=cells[shape=="crowded"?i:i*cells.Count/count];
            agents[i]=crowd.AddAgent(i,c.x,c.z,f64.FromInt(4));
        }
        r.buildMs=Ms(t);var times=new List<double>();var positions=new F64Vector3D[count];
        int baseSearch=0,baseReplan=0,baseComplete=0,baseWait=0,baseSkip=0;
        bool present=false;Start(r);
        for(int tick=0;tick<ticks+60;tick++)
        {
            if(tick%90==0)
            {
                if(present) {layer.RemoveObstacle(9001);present=false;r.obstacleChanges++;}
                else for(int i=0;i<count;i++)
                    if(crowd.TryGetRouteCell(i,4,out var cell) && crowd.TrySetObstacle(9001,new[]{cell}))
                    {present=true;r.obstacleChanges++;break;}
            }
            for(int i=0;i<count;i++)
            {
                positions[i]=agents[i].position;
                if(!crowd.HasDestination(i))
                {
                    var goal=cells[random.Next(cells.Count)];
                    if(shape=="disconnected")
                    {goal=new GridCell(agents[i].cellX<n/2?n-2:1,1);}
                    crowd.SetDestination(i,goal.x,goal.z);
                }
            }
            long before=GC.GetAllocatedBytesForCurrentThread();t=Stopwatch.GetTimestamp();
            crowd.Update(f64.Ratio(1,30),budget);
            double elapsed=Ms(t);long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            if(tick==59) {r.allocatedBytes=0;measured.milliseconds=0;Start(r);baseSearch=crowd.totalSearches;baseReplan=crowd.replanCount;baseComplete=crowd.completedDestinations;baseWait=crowd.waitCount;baseSkip=crowd.skippedWaypoints;r.obstacleChanges=0;}
            if(tick<60) continue;
            times.Add(elapsed);r.allocatedBytes+=bytes;
            for(int i=0;i<count;i++)
            {
                var p=agents[i].position;
                if(p!=positions[i]) {r.movedAgentTicks++;moved[i]=true;}
                if(map.TryWorldToCell(p,out int x,out int z) && layer.IsBlocked(x,z)) r.violations++;
                for(int j=0;j<i;j++)
                {
                    double dx=p.X.Double-agents[j].position.X.Double;
                    double dz=p.Z.Double-agents[j].position.Z.Double;
                    if(dx*dx+dz*dz<0.49-0.000001) r.violations++;
                }
            }
        }
        foreach(bool value in moved) if(value) r.distinctMoved++;
        r.searchMs=measured.milliseconds;r.searches=crowd.totalSearches-baseSearch;r.replans=crowd.replanCount-baseReplan;r.completed=crowd.completedDestinations-baseComplete;
        r.waits=crowd.waitCount-baseWait;r.skipped=crowd.skippedWaypoints-baseSkip;
        Finish(r,times);return r;
    }
    static double Ms(long t) {return (Stopwatch.GetTimestamp()-t)*1000d/Stopwatch.Frequency;}
    static void Start(Result r)
    {
        long before=GC.GetAllocatedBytesForCurrentThread();var calibration=new byte[8192];
        r.allocationSupported=GC.GetAllocatedBytesForCurrentThread()-before>=8192;GC.KeepAlive(calibration);
        r.gc0=-GC.CollectionCount(0);r.gc1=-GC.CollectionCount(1);r.gc2=-GC.CollectionCount(2);
    }
    static void Finish(Result r,List<double> times)
    {
        r.gc0+=GC.CollectionCount(0);r.gc1+=GC.CollectionCount(1);r.gc2+=GC.CollectionCount(2);
        foreach(double time in times) r.meanMs+=time/times.Count;
        times.Sort();r.samples=times.Count;
        r.p50Ms=times[(int)Math.Ceiling(times.Count*.5)-1];r.p95Ms=times[(int)Math.Ceiling(times.Count*.95)-1];
        r.p99Ms=times[(int)Math.Ceiling(times.Count*.99)-1];r.maxMs=times[times.Count-1];
        if(!r.allocationSupported) r.allocatedBytes=-1;
    }
}
