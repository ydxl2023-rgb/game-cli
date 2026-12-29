using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Deterministic collision and congestion checks using the baked Home and chapter masks.</summary>
internal static class CrowdProbe
{
    private static readonly f64 step = f64.Ratio(1, 20);

    private static void Main()
    {
        foreach (int count in new[] { 2, 12, 40 })
        {
            var bridge = Enumerable.Range(0, 1280)
                .Select(i => i % 64 != 32 || Math.Abs(i / 64 - 10) < (count == 2 ? 1 : 3)).ToArray();
            var starts = Enumerable.Range(0, count).Select(i => (10 + (i / 2 + 7) % 15 - 7) * 64
                + (i % 2 == 0 ? 6 + i / 30 : 56 - i / 30)).ToArray();
            Replay("Bridge", bridge, starts, f64.Ratio(1, 2));
        }

        var line = File.ReadLines("Assets/Data/Navigation/HomeGrid.asset")
            .Single(value => value.StartsWith("  walkable: ", StringComparison.Ordinal));
        var home = Convert.FromHexString(line.Split(' ')[^1]);
        var route = File.ReadAllText("Assets/Data/Levels/Chapter001/Route.bytes");
        using var data = JsonDocument.Parse(route);
        var town = data.RootElement.GetProperty("terrain").GetProperty("cells").GetBytesFromBase64();
        Crop("Home", home, 1024, 522, 470, 18, 22, 43, f64.One);
        Crop("Town", town, 256, 16, 34, 32, 15, 36, f64.Ratio(1, 2));
        CheckSteering();
    }

    private static void Crop(string name, byte[] mask, int width, int x, int z, int center,
        int first, int second, f64 size)
    {
        var cells = Enumerable.Range(0, 4096).Select(i => mask[(z + i / 64) * width + x + i % 64])
            .Select(value => width == 1024 ? value == 1 : value < 128).ToArray();
        var starts = new[] { first, second }.SelectMany(row => Enumerable.Range(0, cells.Length)
            .Where(i => cells[i]).OrderBy(i => Math.Abs(i % 64 - center) + Math.Abs(i / 64 - row)).Take(8)).ToArray();
        Replay(name, cells, starts, size);
    }

    private static void Replay(string label, bool[] cells, int[] starts, f64 size)
    {
        var map = new GridMap(64, cells.Length / 64, size, F64Vector3D.Zero, cells, new f64[cells.Length], f64.One, true);
        var timings = new long[1200];
        long previous = 0;
        for (int pass = 0; pass < 6; pass++)
        {
            var nav = new PathfinderService(map);
            int count = starts.Length;
            bool bridge = cells.Length == 1280;
            for (int i = 0; i < count; i++)
            {
                int origin = starts[i];
                int goal = bridge ? origin / 64 * 64 + 62 - origin % 64 : starts[(i + 8) % count];
                var speed = bridge ? (i % 3 == 0 ? 6 : 5) : (i % 2 == 0 ? 4 : 5);
                nav.AddAgent(i + 1, origin % 64, origin / 64, f64.FromInt(speed));
                nav.SetCrowdWeight(i + 1, 1);
                if (!bridge)
                    nav.SetPassingGroup(i + 1, i / 8 + 1);

                nav.TrySetDestination(i + 1, goal % 64, goal / 64);
            }

            long hash = 0;
            var last = new F64Vector3D[count];
            var stalled = new int[count];
            int wait = 0;
            int close = 0;
            for (int frame = 0; frame < 200; frame++)
            {
                long start = Stopwatch.GetTimestamp();
                nav.Update(step, 6);
                timings[pass * 200 + frame] = Stopwatch.GetTimestamp() - start;
                for (int i = 0; i < count; i++)
                {
                    nav.TryGetAgentState(i + 1, out var state);
                    var p = state.position;
                    if (!map.TryWorldToCell(p, out int x, out int z) || !cells[z * 64 + x])
                        throw new InvalidOperationException("Crossed a blocked cell");

                    hash = unchecked(hash * 31 + p.RawX + p.RawZ * 7);
                    stalled[i] = nav.HasDestination(i + 1) && last[i] == p ? stalled[i] + 1 : 0;
                    wait = Math.Max(wait, stalled[i]);
                    last[i] = p;
                    for (int j = 0; j < i; j++)
                    {
                        if (F64Vector3D.Distance(last[j], p) < f64.Ratio(1, 4))
                            close++;
                    }
                }
            }

            if (pass > 0 && previous != hash)
                throw new InvalidOperationException("Replay diverged");

            previous = hash;
            if (pass == 5)
            {
                Array.Sort(timings);
                double p95 = timings[1140] * 1e6 / Stopwatch.Frequency;
                Console.WriteLine($"{label} {nav.completedDestinations}/{count} searches={nav.totalSearches} wait={wait} close={close} P95={p95:F1}us hash={hash}");
            }

            if (nav.completedDestinations != count)
                throw new InvalidOperationException("Unfinished routes");
        }
    }

    private static void CheckSteering()
    {
        var cells = Enumerable.Range(0, 256).Select(i => i % 16 != 12).ToArray();
        var map = new GridMap(16, 16, f64.Ratio(1, 2), F64Vector3D.Zero, cells, new f64[256], f64.One, true);
        var nav = new PathfinderService(map);
        var direction = F64Vector3D.FromInt(1, 0, 0);
        nav.AddAgent(1, 2, 6, f64.FromInt(5));
        nav.SetCrowdWeight(1, int.MaxValue);
        nav.AddAgent(2, 4, 6, f64.FromInt(3));
        nav.SetCrowdWeight(2, 1);
        nav.AddAgent(3, 8, 6, f64.One);

        for (int i = 0; i < 4; i++)
            nav.MoveAgent(1, direction, step);

        for (int i = 0; i < 15; i++)
            nav.Update(step, 4);

        nav.TryGetAgentState(1, out var player);
        nav.TryGetAgentState(2, out var ally);
        if (player.cellX != 4 || F64Vector3D.Distance(player.position, ally.position) < f64.Ratio(49, 100))
            throw new InvalidOperationException("Resting overlap");

        for (int i = 0; i < 30; i++)
            nav.MoveAgent(1, direction, step);

        nav.TryGetAgentState(1, out player);
        if (player.cellX != 7)
            throw new InvalidOperationException("Crossed NPC");

        nav.RemoveAgent(3);
        for (int i = 0; i < 30; i++)
            nav.MoveAgent(1, direction, step);

        nav.TryGetAgentState(1, out player);
        if (player.cellX != 11 || nav.TryFindPath(player.position, nav.GetCellCenter(14, 6), out _))
            throw new InvalidOperationException("Crossed wall");

        Console.WriteLine("PASS steering, separation, NPC and static wall");
    }
}
