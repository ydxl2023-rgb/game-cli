using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>One stand per cutter. Only completed harvests consume stock.</summary>
public sealed class HomeGrove
{
    private readonly CampfireRules.Point[] sites;
    private readonly TreeStock[] trees;
    private List<TreeStock> snapshot;

    public int chief = -1;
    public int partner = -1;
    public int worker = -1;
    public int revision { get; private set; }

    public HomeGrove(CampfireRules.Point[] points)
    {
        sites = points;
        trees = new TreeStock[sites.Length];
        for (int i = 0; i < sites.Length; i++)
            trees[i] = new TreeStock { id = sites[i].id };
    }

    /// <summary>RPC replies can precede the acknowledgement of the latest worker checkpoint.</summary>
    public void Merge(List<TreeStock> records)
    {
        if (snapshot == records)
            return;

        snapshot = records;
        foreach (var record in records)
        {
            foreach (var tree in trees)
            {
                if (tree.id != record.id)
                    continue;

                int manual = System.Math.Max(tree.cuts - tree.worker, record.cuts - record.worker);
                tree.worker = System.Math.Max(tree.worker, record.worker);
                tree.cuts = manual + tree.worker;
                tree.picked |= record.picked;
                break;
            }
        }
    }

    /// <summary>Home has a one-unit grid. Keep the authored chopping stand free.</summary>
    public static IEnumerable<F64Vector3D> Footprint(CampfireRules.Point site)
    {
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                float x = (float)System.Math.Floor(site.trunkX) + i + 0.5f;
                float z = (float)System.Math.Floor(site.trunkZ) + j + 0.5f;
                float dx = x - site.trunkX;
                float dz = z - site.trunkZ;
                if (dx * dx + dz * dz < 1.6f && (x != site.x || z != site.z))
                    yield return F64Vector3D.FromFloat(x, 0, z);
            }
        }
    }

    private bool[] blocked;

    public void SyncObstacles(PathfinderService navigation)
    {
        blocked ??= new bool[sites.Length];
        for (int i = 0; i < sites.Length; i++)
        {
            bool standing = !Empty(i);
            if (blocked[i] == standing)
                continue;

            int key = -71000 - sites[i].id;
            if (blocked[i])
            {
                navigation.RemoveObstacle(key);
                blocked[i] = false;
            }
            else
            {
                var cells = new List<GridCell>();
                foreach (var point in Footprint(sites[i]))
                {
                    if (navigation.TryWorldToCell(point, out var cell))
                        cells.Add(cell);
                }

                blocked[i] = navigation.TrySetObstacle(key, cells.ToArray());
            }
        }
    }

    public bool Empty(int index)
    {
        return trees[index].cuts >= sites[index].wood;
    }

    public bool Picked(int index)
    {
        return trees[index].picked;
    }

    public bool Available(int index)
    {
        return index != chief && index != partner && index != worker && !Empty(index);
    }

    public void FinishWork()
    {
        trees[worker].worker++;
        trees[worker].cuts++;
        worker = -1;
        revision++;
    }

    public Dictionary<int, int> Capture()
    {
        var result = new Dictionary<int, int>();
        foreach (var tree in trees)
        {
            if (tree.worker > 0)
                result.Add(tree.id, tree.worker);
        }

        return result;
    }
}
