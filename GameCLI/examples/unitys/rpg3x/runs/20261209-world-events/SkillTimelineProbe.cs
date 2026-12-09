using Newtonsoft.Json;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;
using Oathx.Sql;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SkillTimelineProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-world-events/unity-result.txt";
    static LocalServer server;
    static SkillTimelineProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/SkillTimelineProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "export") { SkillTimelineExporter.Export(); return; }
        if (!EditorApplication.isPlaying) return;
        File.WriteAllText(Output, "RUNNING\n");
        XCoroutine.Run(Guard(Verify()));
    }
    static IEnumerator Guard(IEnumerator routine)
    {
        while (true)
        {
            bool more;
            try { more = routine.MoveNext(); }
            catch (Exception e) { File.AppendAllText(Output, "FAIL " + e); Debug.LogException(e); yield break; }
            if (!more) yield break;
            yield return routine.Current;
        }
    }
    static IEnumerator Verify()
    {
        Application.runInBackground = true;
        Rpg3xIntegration.SetGameView();
        float deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(1);
        string root = Path.GetFullPath("../runs/20261209-world-events/profile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        server = new LocalServer(root, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        ClickLogin();
        deadline = Time.realtimeSinceStartup + 90;
        while ((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null; yield return null;
        yield return null;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var hero = master.GetHero(master.mainHeroId);
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
        world.failed += e => File.AppendAllText(Output,"WORLD FAILURE "+e+Environment.NewLine);
        var logic = (HomeVirtualWorld)world.virtualWorld;
        var view = (Transform)typeof(HomeWorld).GetField("actorView", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(world);
        Require(logic.actor.enemies.Count == 0, "fresh world has no monsters");
        logic.clock.Update(f64.FromInt(279) - logic.clock.elapsedSeconds);
        yield return new WaitForSecondsRealtime(.1f);
        Require(logic.actor.enemies.Count == 0, "before 20:00 no spawn");
        logic.clock.Update(f64.FromInt(281) - logic.clock.elapsedSeconds);
        yield return new WaitForSecondsRealtime(.5f);
        Require(logic.actor.enemies.Count == 3, "20:00 creates three real actors");
        var receipt = logic.scheduler.Capture().Single();
        Require(receipt.lastMinute == 1200, "exact due minute recorded");
        foreach(var enemy in logic.actor.enemies)
        {
            Require(world.displayWorld.TryGetView(enemy.actorId, out var enemyView) && enemyView.gameObject.activeInHierarchy,
                "spawn frame creates visible enemy " + enemy.actorId);
            Require(enemy.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero, "enemy has configured health");
        }
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-world-events/NightSpawn.png"));
        yield return new WaitForEndOfFrame();
        logic.clock.Update(f64.FromInt(761) - logic.clock.elapsedSeconds);
        yield return new WaitForSecondsRealtime(.3f);
        Require(logic.actor.enemies.Count == 6, "next day repeats spawn");
        logic.clock.Update(f64.FromInt(1241) - logic.clock.elapsedSeconds);
        yield return new WaitForSecondsRealtime(.3f);
        Require(logic.actor.enemies.Count == 6, "condition skips crowded occurrence");
        Require(logic.scheduler.Capture().Single().lastMinute == 4080, "skipped occurrence consumed once");
        var saved = logic.CaptureWorld();
        Require(master.homeWorld.monsters.Count == 6, "event checkpoint sent through RPC");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+30;
        while((view || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline) yield return null;
        Require(!view,"shutdown releases actor views");
        yield return new WaitForSecondsRealtime(.5f);
        server.Dispose();
        server = new LocalServer(root, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        ClickLogin();
        deadline = Time.realtimeSinceStartup+60;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline) yield return null;
        system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        world = (HomeWorld)typeof(HomeSystem).GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
        logic = (HomeVirtualWorld)world.virtualWorld;
        Require(logic.clock.elapsedSeconds.Raw >= saved.elapsedRaw, "SQL restart restores elapsed time");
        Require(logic.actor.enemies.Count == 6,"SQL restart restores surviving monsters without duplicate spawn");
        Require(logic.scheduler.Capture().Single().lastMinute == 4080,"SQL restart restores skipped receipt");
        yield return new WaitForSecondsRealtime(1);
        Require(logic.actor.enemies.Count == 6,"restored occurrence does not replay");
        foreach(var enemy in logic.actor.enemies)
            Require(world.displayWorld.TryGetView(enemy.actorId,out var restoredView) && restoredView.gameObject.activeInHierarchy,
                "restored monster visible " + enemy.actorId);
        XPluginUtility.FireEvent(new ReturnToLogin());
        yield return new WaitForSecondsRealtime(2);
        File.AppendAllText(Output,"PASS ALL\n");
        server.Dispose();
    }
    static Transform FindRow(UISkill page, int skillId)
    {
        var name = CommonText.GetLegacy(Config.Excel.skillConfig[skillId].Name);
        return page.GetComponentsInChildren<Text>().Single(v => v.name == "SkillName" && v.text.EndsWith(" " + name)).transform.parent;
    }
    static void Click(Button button)
    {
        Require(button && button.interactable, "button available: " + button.name);
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, "actual raycast reaches " + button.name);
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
    }
    static void ClickLogin()
    {
        var login = UnityEngine.Object.FindObjectOfType<UILogin>();
        Require(login, "Login widget available");
        Click(login.GetComponentsInChildren<Button>().Single(v => v.name == "Enter"));
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        File.AppendAllText(Output, "PASS " + message + "\n");
    }
}











