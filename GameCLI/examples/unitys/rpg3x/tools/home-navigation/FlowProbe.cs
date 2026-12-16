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
public static class FlowProbe
{
    const string output = "../runs/20261214-flow/";
    static LocalServer server;
    static FlowProbe()
    {
        EditorApplication.update += Check;
    }

    static void Check()
    {
        if (!File.Exists("Library/FlowProbe.request") || EditorApplication.isCompiling)
            return;
        var action = File.ReadAllText("Library/FlowProbe.request").Trim();
        File.Delete("Library/FlowProbe.request");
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
        runner.Complete();
        var group = config.spawnGroups.First(v => v.id == 1);
        var all = group.candidates;
        var spring = config.invasionBuildingId;
        var log = output + "result.txt";
        Require(Config.Excel.buildingConfig[spring].ScenePath == "HomeWorldGeometry/Buildings/LifeSpring", "life spring configured");
        foreach (var c in all)
            File.AppendAllText(log, c.characterId + " " + string.Join(" ", c.skills.Select(x => x.skill.skillId + "/" + x.targetType + "/" + x.skill.maxDistance.Float)) + "\n");
        CheckGrid();
        runner.Complete();
        Require(nav.flowReady, "Home flow loaded");
        var building = (BuildingActor)logic.FindActor(spring);
        typeof(HomeVirtualWorld).GetMethod("CollectBuildingPositions", flags).Invoke(logic, new object[] { building, f64.Zero, f64.FromInt(2) });
        var positions = ((System.Collections.Generic.List<F64Vector3D>)typeof(HomeVirtualWorld).GetField("entryCandidates", flags).GetValue(logic)).ToArray();
        var goals = positions.Select(p =>
        {
            nav.TryWorldToCell(p, out var cell);
            return cell;
        }).ToArray();
        var activeField = typeof(PathfinderService).GetField("flow", flags).GetValue(nav);
        var fieldType = activeField.GetType();
        var low = (GridCell)fieldType.GetField("min", flags).GetValue(activeField);
        int width = (int)fieldType.GetField("width", flags).GetValue(activeField);
        int height = (int)fieldType.GetField("height", flags).GetValue(activeField);
        var high = new GridCell(low.x + width - 1, low.z + height - 1);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        nav.PrepareFlowField(low, high, goals);
        watch.Stop();
        Require(nav.flowReady, "Home " + width + "x" + height + " goals " + goals.Length + " build ms " + watch.Elapsed.TotalMilliseconds);
        var samples = new System.Collections.Generic.List<string>
        {
            "index,oldMs,flowMs,oldCost,flowCost"
        };
        for (int i = 0; i < 100; i++)
        {
            var pos = group.points[i % group.points.Count] + new F64Vector3D(group.spacing * f64.FromInt(i / 8 % 3), f64.Zero, f64.Zero);
            if (!nav.TryAddAgent(-123, pos, f64.One))
                throw new Exception("spawn blocked " + i);
            nav.TryWorldToCell(pos, out var cell);
            watch.Restart();
            bool before = nav.TryFindNearestFree(pos, positions, out int best, out var cost, out _) && nav.TryFindPath(pos, positions[best], out _);
            watch.Stop();
            var ms = watch.Elapsed.TotalMilliseconds;
            watch.Restart();
            bool ok = nav.TryFollowFlow(-123);
            watch.Stop();
            if (!before || !ok || !nav.TryGetFlowStep(cell, out _, out var after) || after > cost)
                throw new Exception("flow mismatch " + i);
            samples.Add(string.Join(",", i, ms, watch.Elapsed.TotalMilliseconds, cost.Float, after.Float));
            nav.RemoveAgent(-123);
        }

        File.WriteAllLines(output + "comparison.csv", samples);
        Require(true, "100 paired requests");
        CheckVillage(config, group, goals, low, high);
        int beforeSpawn = nav.flowAssignments;
        var ids = new System.Collections.Generic.List<int>();
        var spawn = group.points[2];
        runner.SendInput(() =>
        {
            var original = group.points;
            int n = group.count;
            group.count = 1;
            foreach (var c in all)
            {
                group.candidates = new[]
                {
                    c
                };
                group.points = new[]
                {
                    spawn + new F64Vector3D(f64.Zero, f64.Zero, f64.FromInt(ids.Count * 2))
                };
                if (logic.SpawnGroup(1))
                    ids.Add(logic.CaptureWorld().monsters.Last().actorId);
            }

            group.points = original;
            group.count = n;
            group.candidates = all;
        });
        yield return new WaitForSecondsRealtime(1);
        runner.Complete();
        File.AppendAllText(log, "flow joins " + (nav.flowAssignments - beforeSpawn) + "\n");
        Require(nav.flowAssignments - beforeSpawn >= 5 && ids.All(id => nav.IsFollowingFlow(id)), "five flow assignments");
        var targets = (System.Collections.Generic.Dictionary<int, IActor>)typeof(HomeVirtualWorld).GetField("monsterTargets", flags).GetValue(logic);
        Require(ids.Count == 5, "five classes");
        foreach (int id in ids)
            Require(targets.TryGetValue(id, out var t) && t.actorId == spring && nav.HasDestination(id), "route to spring " + id);
        var initial = ids.Select(i => logic.GetActorPosition(i)).ToArray();
        yield return new WaitForSecondsRealtime(2);
        runner.Complete();
        Require(ids.Where((id, i) => F64Vector3D.Distance(initial[i], logic.GetActorPosition(id)) > f64.One).Count() == 5, "five moved");
        var hud = UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while (hud || !UnityEngine.Object.FindObjectOfType<UILogin>())
            yield return null;
        Login();
        deadline = Time.realtimeSinceStartup + 60;
        while ((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return new WaitForSecondsRealtime(1);
        var next = (HomeWorld)typeof(HomeSystem).GetField("world", flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var sim = (HomeVirtualWorld)next.virtualWorld;
        runner = (BattleThread)typeof(PlayWorld).GetProperty("battleThread", flags).GetValue(next);
        runner.Complete();
        var active = (System.Collections.Generic.Dictionary<int, IActor>)typeof(HomeVirtualWorld).GetField("monsterTargets", flags).GetValue(sim);
        Require(next != world && ids.All(id => active.TryGetValue(id, out var found) && found.actorId == spring), "relogin targets");
        runner.SendInput(() =>
        {
            foreach (var id in ids)
            {
                var m = sim.FindActor(id);
                m.SetPropertyBaseValue((int)UnitProperty.MaxHp, f64.FromInt(500000));
                m.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(500000));
            }
        });
        var hp = sim.FindActor(spring).GetPropertyValue((int)UnitProperty.Hp);
        var hits = new System.Collections.Generic.HashSet<int>();
        var damagedBy = new System.Collections.Generic.HashSet<(int monster, int hero)>();
        int wrong = 0, retaliation = 0;
        sim.damageResolved += (src, dst, result) =>
        {
            if (ids.Contains(dst) && result.hpChange < f64.Zero)
                damagedBy.Add((dst, src));

            if (!ids.Contains(src))
                return;
            if (dst == spring)
                hits.Add(src);
            else if (damagedBy.Contains((src, dst)))
            {
                if (result.hpChange < f64.Zero)
                    retaliation++;
            }
            else
            {
                File.AppendAllText(log, $"unexpected {src} -> {dst} hp={result.hpChange.Float}\n");
                wrong++;
            }

        };
        Time.timeScale = 3;
        for (int i = 0; i < 35; i++)
        {
            yield return new WaitForSecondsRealtime(1);
            runner.Complete();
            File.AppendAllText(log, i + " hp=" + sim.FindActor(spring).GetPropertyValue((int)UnitProperty.Hp).Float + " hits=" + string.Join(",", hits) + " other=" + wrong + " retaliation=" + retaliation + " " + string.Join(" ", sim.CaptureWorld().monsters.Select(m => m.actorId + "@" + f64.FromRaw(m.xRaw).Float + "," + f64.FromRaw(m.zRaw).Float)) + "\n");
            if ((hits.Count > 0 && retaliation > 0) || sim.FindActor(spring).GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
                break;
        }

        Time.timeScale = 1;
        Require(wrong == 0 && retaliation > 0, "only retaliate against own attackers " + retaliation + " wrong " + wrong);
        Require(hits.Count > 0 && sim.FindActor(spring).GetPropertyValue((int)UnitProperty.Hp) < hp, "actual damage to spring");
        hud = UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while (hud || !UnityEngine.Object.FindObjectOfType<UILogin>())
            yield return null;
        server.Dispose();
        Require(true, "ALL");
    }

    static void CheckVillage(HomeVirtualWorldConfigure config, WorldSpawnConfigure group, GridCell[] goals, GridCell low, GridCell high)
    {
        var service = new PathfinderService(config.map, new PathfinderOptions { algorithm = PathfinderAlgorithm.Partitioned, clusterSize = 32, wallPenalty = f64.Zero, shortcutLookAhead = 8 });
        foreach (var pair in config.repairObstacles)
            service.TrySetObstacle(pair.Key, pair.Value);
        service.PrepareFlowField(low, high, goals);
        for (int i = 0; i < 100; i++)
        {
            service.TryWorldToCell(group.points[i % group.points.Count], out var center);
            bool placed = false;
            for (int k = 0; k < 81 && !placed; k++)
            {
                var cell = new GridCell(center.x + k % 9 - 4, center.z + k / 9 - 4);
                if (!service.TryGetFlowStep(cell, out _, out _) || !service.TryAddAgent(i + 1, cell, f64.FromInt(5)))
                    continue;
                if (!service.TryFollowFlow(i + 1))
                    throw new Exception("unreachable");
                placed = true;
            }

            if (!placed)
                throw new Exception("crowd spawn " + i);
        }

        int arrived = 0;
        var times = new System.Collections.Generic.List<double>();
        var sw = new System.Diagnostics.Stopwatch();
        var step = f64.Ratio(1, 30);
        for (int i = 0; i < 3600 && arrived < 100; i++)
        {
            sw.Restart();
            service.Update(step, 4);
            sw.Stop();
            times.Add(sw.Elapsed.TotalMilliseconds);
            for (int j = 1; j <= 100; j++)
            {
                if (!service.TryGetAgentState(j, out var agent) || service.HasDestination(j))
                    continue;
                if (!goals.Any(g => g.x == agent.cellX && g.z == agent.cellZ))
                    throw new Exception("invalid terminal");
                service.RemoveAgent(j);
                arrived++;
            }
        }

        times.Sort();
        File.AppendAllText(output + "result.txt", "Home 100 agents reached=" + arrived + " ticks=" + times.Count + " avg=" + times.Average() + " p95=" + times[(int)(times.Count * .95)] + " max=" + times.Last() + " searches=" + service.totalSearches + "\n");
    }

    static void CheckGrid()
    {
        int checkedCount = 0;
        foreach (bool diagonal in new[]
        {
            true,
            false
        }

        )
        {
            var cells = Enumerable.Range(0, 64 * 64).Select(i => i % 64 != 32 || i / 64 == 31).ToArray();
            cells[32 * 64 + 31] = false;
            var map = new GridMap(64, 64, f64.One, F64Vector3D.Zero, cells, new f64[cells.Length], f64.One, diagonal);
            var s = new PathfinderService(map);
            var goals = new[]
            {
                new GridCell(53, 12),
                new GridCell(49, 45)
            };
            s.PrepareFlowField(new GridCell(0, 0), new GridCell(63, 63), goals);
            for (int x = 1; x < 64; x += 5)
                for (int z = 1; z < 64; z += 5)
                {
                    if (!map.IsWalkable(x, z))
                        continue;
                    var from = new GridCell(x, z);
                    var expected = goals.Select(c => s.FindPath(from, c).cost.Raw).Min();
                    if (!s.TryGetFlowStep(from, out var next, out var cost) || expected != cost.Raw)
                        throw new Exception("cost mismatch");
                    if (cost > f64.Zero && (!s.TryGetFlowStep(next, out _, out var downhill) || downhill >= cost))
                        throw new Exception("gradient");
                    checkedCount++;
                }

            var start = new GridCell(6, 27);
            s.AddAgent(10, start, f64.FromInt(6));
            Require(s.TryFollowFlow(10) && s.TryGetRouteCell(10, 0, out _), "flow route");
            Require(s.TrySetObstacle(13, new[] { new GridCell(32, 31) }) && !s.flowReady, "invalidate");
            s.Update(f64.Ratio(1, 30), 4);
            Require(!s.flowReady && s.TryGetAgentState(10, out var advancing) && advancing.position != map.GetCenter(6, 27), "rebuild valid edge continues");
            for (int i = 0; i < 40 && !s.flowReady; i++)
                s.Update(f64.Ratio(1, 30), 4);
            for (int i = 0; i < 10 && s.HasDestination(10); i++)
                s.Update(f64.Ratio(1, 30), 4);
            Require(s.flowReady && !s.TryGetFlowStep(start, out _, out _) && !s.HasDestination(10), "closed gate");
            s.RemoveObstacle(13);
            for (int i = 0; i < 40 && !s.flowReady; i++)
                s.Update(f64.Ratio(1, 30), 4);
            Require(s.flowReady && s.TryFollowFlow(10), "reopened gate");
            for (int i = 0; i < 800 && s.HasDestination(10); i++)
                s.Update(f64.Ratio(1, 30), 4);
            Require(s.TryGetAgentState(10, out var state) && goals.Any(g => g.x == state.cellX && g.z == state.cellZ), "flow arrival");
            Require(s.TrySetDestination(10, start), "retarget A*");
            s.Update(f64.Ratio(1, 30), 4);
            Require(s.totalSearches == 1, "individual A* retained");
        }

        Require(true, "standard A* costs " + checkedCount);
        var flat = new GridMap(96, 128, f64.One, F64Vector3D.Zero, Enumerable.Repeat(true, 96 * 128).ToArray(), new f64[96 * 128], f64.One, true);
        var team = new PathfinderService(flat, new PathfinderOptions { wallPenalty = f64.Zero, shortcutLookAhead = 8 });
        team.PrepareFlowField(new GridCell(0, 0), new GridCell(95, 127), Enumerable.Range(1, 100).Select(i => new GridCell(85, i)).ToArray());
        for (int i = 1; i <= 100; i++)
        {
            team.AddAgent(i, 3, i, f64.FromInt(6));
            if (!team.TryFollowFlow(i))
                throw new Exception("assignment");
        }

        var timer = System.Diagnostics.Stopwatch.StartNew();
        var durations = new double[450];
        for (int i = 0; i < 450; i++)
        {
            timer.Restart();
            team.Update(f64.Ratio(1, 30), 4);
            timer.Stop();
            durations[i] = timer.Elapsed.TotalMilliseconds;
        }

        Array.Sort(durations);
        Require(team.totalSearches == 0 && Enumerable.Range(1, 100).All(id => team.TryGetAgentState(id, out var val) && val.cellX == 85), "100 arrivals no A* avg " + durations.Average() + " p95 " + durations[427] + " max " + durations.Last());
    }
}
