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
        var well = config.invasionBuildingId;
        var log = output + "result.txt";
        Require(well == 99998, "well configured");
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
            Require(targets.TryGetValue(id, out var t) && t.actorId == well && nav.HasDestination(id), "route to well " + id);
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
        Require(next != world && ids.All(id => active.TryGetValue(id, out var found) && found.actorId == well), "relogin targets");
        runner.SendInput(() =>
        {
            foreach (var id in ids)
            {
                var m = sim.FindActor(id);
                m.SetPropertyBaseValue((int)UnitProperty.MaxHp, f64.FromInt(500000));
                m.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(500000));
            }
        });
        var hp = sim.FindActor(well).GetPropertyValue((int)UnitProperty.Hp);
        var hits = new System.Collections.Generic.HashSet<int>();
        int wrong = 0, received = 0;
        sim.damageResolved += (src, dst, result) =>
        {
            if (ids.Contains(dst))
                received++;
            if (!ids.Contains(src))
                return;
            if (dst == well)
                hits.Add(src);
            else
                wrong++;
        };
        Time.timeScale = 3;
        for (int i = 0; i < 35; i++)
        {
            yield return new WaitForSecondsRealtime(1);
            runner.Complete();
            File.AppendAllText(log, i + " hp=" + sim.FindActor(well).GetPropertyValue((int)UnitProperty.Hp).Float + " hits=" + string.Join(",", hits) + " other=" + wrong + " received=" + received + " " + string.Join(" ", sim.CaptureWorld().monsters.Select(m => m.actorId + "@" + f64.FromRaw(m.xRaw).Float + "," + f64.FromRaw(m.zRaw).Float)) + "\n");
            if (hits.Count == 5 || sim.FindActor(well).GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
                break;
        }

        Time.timeScale = 1;
        Require(hits.Count == 5 && wrong == 0 && received > 0 && sim.FindActor(well).GetPropertyValue((int)UnitProperty.Hp) < hp, "actual damage to well");
        hud = UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while (hud || !UnityEngine.Object.FindObjectOfType<UILogin>())
            yield return null;
        server.Dispose();
        Require(true, "ALL");
    }
}
