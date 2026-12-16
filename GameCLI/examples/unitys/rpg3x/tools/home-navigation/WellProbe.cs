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
public static class WellProbe
{
    const string output = "../runs/20261214-well/";
    static LocalServer server;
    static WellProbe()
    {
        EditorApplication.update += Check;
    }

    static void Check()
    {
        if (!File.Exists("Library/WellProbe.request") || EditorApplication.isCompiling)
            return;
        var action = File.ReadAllText("Library/WellProbe.request").Trim();
        File.Delete("Library/WellProbe.request");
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
        var targets = (System.Collections.Generic.Dictionary<int, IActor>)typeof(HomeVirtualWorld).GetField("monsterTargets", flags).GetValue(logic);
        Require(ids.Count == 5, "five classes");
        foreach (int id in ids)
            Require(targets.TryGetValue(id, out var t) && t.actorId == spring && nav.HasDestination(id), "route to spring " + id);
        var initial = ids.Select(i => logic.GetActorPosition(i)).ToArray();
        yield return new WaitForSecondsRealtime(2);
        runner.Complete();
        Require(ids.Where((id, i) => F64Vector3D.Distance(initial[i], logic.GetActorPosition(id)) > f64.One).Count() == 5, "five moved");
        runner.SendInput(() =>
        {
            var controls = (IDictionary)typeof(HomeVirtualWorld).GetField("monsterControls", flags).GetValue(logic);
            var guards = (System.Collections.Generic.Dictionary<int, int>)typeof(HomeVirtualWorld)
                .GetField("defenders", flags).GetValue(logic);
            var guard = logic.FindActor(guards.Values.First());
            var player = logic.actor;
            var control = controls[ids[0]];
            var choose = control.GetType().GetMethod("GetPriorityTarget", flags);
            var add = control.GetType().GetMethod("AddHatred");
            var move = typeof(VirtualWorld).GetMethod("SetActorPosition", flags);
            var origin = logic.GetActorPosition(ids[0]);
            var post = logic.GetActorPosition(guard.actorId);
            var center = logic.GetActorPosition(player.actorId);
            var life = guard.GetPropertyValue((int)UnitProperty.Hp);

            move.Invoke(logic, new object[] { ids[0], center });
            move.Invoke(logic, new object[] { guard.actorId, center });
            add.Invoke(control, new object[] { player, f64.FromInt(10) });
            add.Invoke(control, new object[] { guard, f64.FromInt(15) });
            Require(choose.Invoke(control, null) == guard, "higher threat wins");
            Require(((IActor)choose.Invoke(controls[ids[1]], null)).actorId == spring, "independent threat");
            add.Invoke(control, new object[] { player, f64.FromInt(5) });
            Require(((IActor)choose.Invoke(control, null)).actorId == Math.Min(player.actorId, guard.actorId), "stable tie");
            add.Invoke(control, new object[] { player, f64.One });
            Require(choose.Invoke(control, null) == player, "cumulative overtaking");
            move.Invoke(logic, new object[] { player.actorId, origin });
            Require(choose.Invoke(control, null) == guard, "lost contact");
            move.Invoke(logic, new object[] { player.actorId, center });
            guard.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
            Require(((IActor)choose.Invoke(control, null)).actorId == spring, "dead target and cleared contact");
            guard.SetPropertyBaseValue((int)UnitProperty.Hp, life);
            move.Invoke(logic, new object[] { guard.actorId, post });
            move.Invoke(logic, new object[] { ids[0], origin });
        });
        yield return new WaitForSecondsRealtime(1);
        runner.Complete();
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
}
