using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using Oathx.Core;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Sql;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class NavProbe
{
    const string output = "../runs/20261214-navigation/";
    static LocalServer server;
    static NavProbe()
    {
        EditorApplication.update += Check;
    }

    static void Check()
    {
        if (!File.Exists("Library/NavProbe.request") || EditorApplication.isCompiling)
            return;
        var action = File.ReadAllText("Library/NavProbe.request").Trim();
        File.Delete("Library/NavProbe.request");
        if (action == "home")
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Home.unity");
            return;
        }

        if (action == "setup")
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
            AssetDatabase.Refresh();
            return;
        }

        XCoroutine.Run(Guard(Verify()));
    }

    static IEnumerator Guard(IEnumerator routine)
    {
        while (true)
        {
            bool more;
            try
            {
                more = routine.MoveNext();
            }
            catch (Exception e)
            {
                File.AppendAllText(output + "result.txt", "FAIL " + e);
                Debug.LogException(e);
                yield break;
            }

            if (!more)
                yield break;
            yield return routine.Current;
        }
    }

    static void Require(bool value, string text)
    {
        if (!value)
            throw new Exception(text);
        File.AppendAllText(output + "result.txt", "PASS " + text + "\n");
    }

    static void Login()
    {
        var button = UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentsInChildren<Button>().Single(b => b.name == "Enter");
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
    }

    static IEnumerator Verify()
    {
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        Rpg3xIntegration.SetGameView();
        File.WriteAllText(output + "result.txt", "RUNNING\n");
        File.WriteAllText(output + "progress.txt", "");
        float deadline = Time.realtimeSinceStartup + 40;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline)
            yield return null;
        var profile = Path.GetFullPath(output + "profile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(profile);
        File.Copy("../runs/20261214-home-supply/combat-seed.sqlite3", Path.Combine(profile, "home.homeentity.hero.sqlite3"));
        server = new LocalServer(profile, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        Login();
        deadline = Time.realtimeSinceStartup + 90;
        while ((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return new WaitForSecondsRealtime(1);
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic = (HomeVirtualWorld)world.virtualWorld;
        world.failed += error => File.AppendAllText(output + "result.txt", "WORLD FAILURE " + error + "\n");
        var nav = (PathfinderService)typeof(HomeVirtualWorld).GetField("navigation", flags).GetValue(logic);
        var config = (HomeVirtualWorldConfigure)typeof(VirtualWorld).GetProperty("configure", flags).GetValue(logic);
        var runner = (BattleThread)typeof(PlayWorld).GetProperty("battleThread", flags).GetValue(world);
        CheckGrid();
        var group = config.spawnGroups.First(v => v.id == 1);
        var candidates = config.patrolPosts.Select(post => post.point).SelectMany(p => Enumerable.Range(0, 9).Where(i => i != 4).Select(i => p + new F64Vector3D(f64.FromInt((i % 3 - 1) * 2), f64.Zero, f64.FromInt((i / 3 - 1) * 2)))).ToArray();
        var data = new System.Collections.Generic.List<string>();
        data.Add("wave,slot,queries,oldMs,newMs,oldVisited,newVisited,oldBytes,newBytes,oldIndex,newIndex,oldCost,newCost");
        int done = 0;
        Exception failure = null;
        runner.SendInput(() =>
        {
            try
            {
                for (int wave = 0; wave < Math.Max(10, group.points.Count); wave++)
                {
                    var p = group.points[wave % group.points.Count];
                    for (int j = 0; j < 3; j++)
                    {
                        var pos = p + new F64Vector3D(group.spacing * f64.FromInt(j), f64.Zero, f64.Zero);
                        if (nav.IsBlocked(pos))
                            continue;
                        int old = -1, queries = 0, nodes = 0;
                        var best = f64.Zero;
                        var sw = new System.Diagnostics.Stopwatch();
                        long mem = GC.GetAllocatedBytesForCurrentThread();
                        sw.Start();
                        for (int k = 0; k < candidates.Length; k++)
                        {
                            if (!nav.TryAddAgent(int.MinValue + 57, candidates[k], f64.One))
                                continue;
                            nav.RemoveAgent(int.MinValue + 57);
                            queries++;
                            bool ok = nav.TryFindPath(pos, candidates[k], out var path);
                            nodes += path.visitedCount;
                            if (ok && (old < 0 || path.cost < best))
                            {
                                best = path.cost;
                                old = k;
                            }
                        }

                        sw.Stop();
                        long bytes = GC.GetAllocatedBytesForCurrentThread() - mem;
                        double ms = sw.Elapsed.TotalMilliseconds;
                        mem = GC.GetAllocatedBytesForCurrentThread();
                        sw.Restart();
                        bool found = nav.TryFindNearestFree(pos, candidates, out var idx, out var cost, out var visited);
                        sw.Stop();
                        long size = GC.GetAllocatedBytesForCurrentThread() - mem;
                        data.Add(string.Join(",", wave, j, queries, ms, sw.Elapsed.TotalMilliseconds, nodes, visited, bytes, size, old, idx, best.Float, cost.Float));
                        if (!found || old < 0 || cost > best || !nav.TryFindPath(pos, candidates[idx], out var actual))
                            throw new Exception("invalid route " + data.Last());
                    }
                }
            }
            catch (Exception e)
            {
                failure = e;
            }
            finally
            {
                System.Threading.Volatile.Write(ref done, 1);
            }
        });
        while (System.Threading.Volatile.Read(ref done) == 0)
            yield return null;
        runner.Complete();
        File.WriteAllLines(output + "comparison.csv", data);
        if (failure != null)
            throw failure;
        Require(data.Count > 1, "paired origins " + (data.Count - 1) + " points " + group.points.Count);
        for (int wave = 0; wave < 3; wave++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long entered = -1, spent = -1;
            int spawned = 0;
            var durations = new System.Collections.Generic.List<float>();
            runner.SendInput(() =>
            {
                entered = watch.ElapsedTicks;
                if (logic.SpawnGroup(1))
                    spawned++;
            });
            Action<FightFrame> check = frame =>
            {
                if (entered >= 0 && spent < 0)
                    spent = watch.ElapsedTicks - entered;
            };
            logic.frameProduced += check;
            while (watch.ElapsedMilliseconds < 7000)
            {
                yield return null;
                durations.Add(Time.unscaledDeltaTime * 1000);
            }

            runner.Complete();
            logic.frameProduced -= check;
            durations.Sort();
            Require(spawned == 1, "wave " + wave + " frames " + durations.Count + " P95 " + durations[(int)(durations.Count * .95f)] + " max " + durations.Last() + " worker ms " + (spent * 1000d / System.Diagnostics.Stopwatch.Frequency));
        }

        var hud = UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while (hud || !UnityEngine.Object.FindObjectOfType<UILogin>())
            yield return null;
        server.Dispose();
        Require(true, "ALL");
    }

    static void CheckGrid()
    {
        foreach (PathfinderAlgorithm mode in Enum.GetValues(typeof(PathfinderAlgorithm)))
        {
            var flat = Enumerable.Range(0, 32 * 32).Select(i => i % 32 != 16 || i / 32 == 14).ToArray();
            var grid = new GridMap(32, 32, f64.One, F64Vector3D.Zero, flat, new f64[flat.Length], f64.One, true);
            var service = new PathfinderService(grid, new PathfinderOptions { algorithm = mode, wallPenalty = f64.Zero });
            var origin = grid.GetCenter(10, 14);
            var options = new[]
            {
                grid.GetCenter(23, 15),
                grid.GetCenter(23, 13)
            };
            Require(service.TryFindNearestFree(origin, options, out int pick, out _, out _) && pick == 0, mode + " stable tie");
            for (int i = 0; i < 22; i++)
                service.AddAgent(i + 1, 22, i, f64.One);
            service.AddAgent(50, 23, 15, f64.One);
            Require(service.TryFindNearestFree(origin, options, out pick, out _, out _) && pick == 1, mode + " occupied");
            service.RemoveAgent(50);
            Require(service.TrySetObstacle(9, new[] { new GridCell(16, 14) }) && !service.TryFindNearestFree(origin, options, out _, out _, out _), mode + " closed gate");
            Require(service.TrySetObstacle(9, Array.Empty<GridCell>()) && service.TryFindNearestFree(origin, options, out pick, out _, out _) && pick == 0, mode + " reopened");
            Require(service.TrySetObstacle(9, new[] { new GridCell(10, 11), new GridCell(11, 10) }) && service.TryFindNearestFree(grid.GetCenter(10, 10), new[] { grid.GetCenter(11, 11) }, out _, out var detour, out _) && detour > f64.FromInt(2), mode + " no corner cut");
        }

        var rng = new System.Random(747);
        int count = 0;
        foreach (bool diagonal in new[]
        {
            false,
            true
        }

        )
            foreach (int penalty in new[]
            {
                0,
                2
            }

            )
            {
                var cells = Enumerable.Range(0, 32 * 32).Select(i => rng.Next(4) != 0).ToArray();
                for (int z = 0; z < 32; z++)
                    cells[z * 32 + 16] = z == 14;
                var map = new GridMap(32, 32, f64.One, F64Vector3D.Zero, cells, new f64[cells.Length], f64.One, diagonal);
                var nav = new PathfinderService(map, new PathfinderOptions { algorithm = PathfinderAlgorithm.Standard, wallPenalty = f64.FromInt(penalty), wallClearanceCells = 2 });
                for (int i = 0; i < 120; i++)
                {
                    nav.TrySetObstacle(7, i % 2 == 0 ? new[] { new GridCell(16, 14) } : Array.Empty<GridCell>());
                    var start = map.GetCenter(rng.Next(16), rng.Next(32));
                    var points = Enumerable.Range(0, 8).Select(k => map.GetCenter(rng.Next(17, 32), rng.Next(32))).ToArray();
                    points[7] = points[0];
                    int first = -1;
                    var best = f64.Zero;
                    for (int j = 0; j < points.Length; j++)
                        if (nav.TryFindPath(start, points[j], out var path) && (first < 0 || path.cost < best))
                        {
                            first = j;
                            best = path.cost;
                        }

                    bool found = nav.TryFindNearestFree(start, points, out int index, out var cost, out _);
                    if (found != (first >= 0) || index != first || cost != best)
                        throw new Exception("reference mismatch " + count);
                    count++;
                }
            }

        Require(true, "standard grid comparison " + count);
    }
}
