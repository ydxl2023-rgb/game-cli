using Newtonsoft.Json;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Oathx.Battle;
using Oathx.Battle.Render;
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
public static class MonsterAIProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-monster-ai/unity-result.txt";
    static LocalServer server;
    static MonsterAIProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/MonsterAIProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/MonsterAIProbe.cs"); return; }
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
        Require(!ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Data/Resources/Shaders/Effects/DistortionURP.shader")), "URP distortion shader compiles");
        Application.runInBackground = true;
        File.WriteAllText("../runs/20261209-monster-ai/MonsterCombat.behavior.json",
            MonsterBehavior.CreateService().Export(MonsterBehavior.CreateDefinition()));
        Rpg3xIntegration.SetGameView();
        float deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(1);
        string root = Path.GetFullPath("../runs/20261209-monster-ai/profile-" + Guid.NewGuid().ToString("N"));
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
        logic.actor.SetPropertyBaseValue((int)UnitProperty.MaxHp, f64.FromInt(1000000));
        logic.actor.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(1000000));
        deadline = Time.realtimeSinceStartup + 16;
        while (logic.actor.enemies.Count == 0 && Time.realtimeSinceStartup < deadline) yield return null;
        Require(logic.actor.enemies.Count == 3, "natural 06:30 spawns three AI monsters");
        var initial = logic.actor.enemies.ToDictionary(v => v.actorId, v => logic.GetActorPosition(v.actorId));
        var casts = new System.Collections.Generic.Dictionary<int, int>();
        foreach (var enemy in logic.actor.enemies)
        {
            Require(enemy.input is AIInput && enemy.aiAgent is BehaviorAIAgent, "behavior tree input " + enemy.actorId);
            Require(enemy.GetSkills().Count > 0, "configured skills installed " + enemy.actorId);
            int id = enemy.actorId;
            casts[id] = 0;
            enemy.skillStarted += execution => { casts[id]++; File.AppendAllText(Output, "CAST " + id + " skill=" + execution.skillId + "\n"); };
        }
        yield return new WaitForSecondsRealtime(4);
        Require(logic.actor.enemies.Any(v => logic.GetActorPosition(v.actorId) != initial[v.actorId]), "monsters navigate toward player");
        deadline = Time.realtimeSinceStartup + 45;
        while (logic.actor.GetPropertyValue((int)UnitProperty.Hp) == f64.FromInt(1000000) && Time.realtimeSinceStartup < deadline) yield return null;
        Require(logic.actor.GetPropertyValue((int)UnitProperty.Hp) < f64.FromInt(1000000), "monster attacks reduce player health");
        Require(casts.Values.Sum() > 0, "logic starts monster skill timelines");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-monster-ai/Combat.png"));
        yield return new WaitForEndOfFrame();
        var paused = logic.actor.enemies.ToDictionary(v => v.actorId, v => logic.GetActorPosition(v.actorId));
        long tick = logic.currentTick;
        logic.Pause();
        yield return new WaitForSecondsRealtime(.5f);
        Require(logic.currentTick == tick && logic.actor.enemies.All(v => logic.GetActorPosition(v.actorId) == paused[v.actorId]), "pause freezes AI and navigation");
        logic.Run();
        for (int batch = 0; batch < 6 && logic.CaptureWorld().monsters.Select(v => v.characterId).Distinct().Count() < 5; batch++)
        {
            Require(logic.SpawnGroup(1), "additional profession batch");
            yield return new WaitForSecondsRealtime(.1f);
        }
        var roster = logic.CaptureWorld().monsters;
        Require(roster.Select(v => v.characterId).Distinct().Count() == 5, "all five professions present");
        var professionHits = new System.Collections.Generic.HashSet<int>();
        logic.effects.hit += (caster, target, skillId, rate) =>
        {
            var record = roster.FirstOrDefault(v => v.actorId == caster.actorId);
            if (record != null && target == logic.actor) professionHits.Add(record.characterId);
        };
        var professionCasts = new System.Collections.Generic.HashSet<int>();
        foreach (var enemy in logic.actor.enemies)
        {
            int type = roster.Single(v => v.actorId == enemy.actorId).characterId;
            enemy.skillStarted += execution => professionCasts.Add(type);
            Require(enemy.GetSkills().Count == Config.Excel.characterConfig[type].Skills.Count, "original skill list " + type);
        }
        deadline = Time.realtimeSinceStartup + 55;
        while (professionCasts.Count < 5 && Time.realtimeSinceStartup < deadline) yield return null;
        Require(professionCasts.Count == 5, "all five professions cast through AI");
        foreach (var enemy in logic.actor.enemies)
        {
            enemy.aiAgent.enabled = false;
            enemy.InterruptSkill();
        }
        yield return new WaitForSecondsRealtime(4);
        foreach (int profession in new[] {21001,22001,23001,24001,25001})
        {
            var attacker = logic.FindActor(roster.First(v => v.characterId == profession).actorId);
            foreach (var skill in attacker.GetSkills()) skill.remainingCooldown = f64.Zero;
            var beforeHealth = logic.actor.GetPropertyValue((int)UnitProperty.Hp);
            attacker.aiAgent.enabled = true;
            deadline = Time.realtimeSinceStartup + 25;
            while (logic.actor.GetPropertyValue((int)UnitProperty.Hp) == beforeHealth && Time.realtimeSinceStartup < deadline) yield return null;
            Require(logic.actor.GetPropertyValue((int)UnitProperty.Hp) < beforeHealth, "isolated profession damages player " + profession);
            attacker.aiAgent.enabled = false;
            attacker.InterruptSkill();
            yield return new WaitForSecondsRealtime(2);
        }
        var priest = logic.FindActor(roster.First(v => v.characterId == 23001).actorId);
        var patient = logic.actor.enemies.First(v => v.actorId != priest.actorId);
        patient.SetPropertyBaseValue((int)UnitProperty.Hp, f64.One);
        foreach (var skill in priest.GetSkills()) skill.remainingCooldown = f64.Zero;
        priest.aiAgent.enabled = true;
        deadline = Time.realtimeSinceStartup + 18;
        while (patient.GetPropertyValue((int)UnitProperty.Hp) <= f64.One && Time.realtimeSinceStartup < deadline) yield return null;
        Require(patient.GetPropertyValue((int)UnitProperty.Hp) > f64.One, "priest heals wounded ally on logical hit frame");
        foreach (var enemy in logic.actor.enemies) enemy.aiAgent.enabled = true;
        var disabled = logic.actor.enemies[0];
        disabled.aiAgent.enabled = false;
        yield return new WaitForSecondsRealtime(.2f);
        var stopped = logic.GetActorPosition(disabled.actorId);
        yield return new WaitForSecondsRealtime(.5f);
        Require(logic.GetActorPosition(disabled.actorId) == stopped, "disabled AI stops navigation");
        disabled.aiAgent.enabled = true;
        var dead = logic.actor.enemies[1];
        dead.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
        yield return new WaitForSecondsRealtime(.2f);
        var deadPosition = logic.GetActorPosition(dead.actorId);
        yield return new WaitForSecondsRealtime(.6f);
        Require(dead.currentSkillExecution == null && logic.GetActorPosition(dead.actorId) == deadPosition, "dead actor stops movement and casting");
        var saved = logic.CaptureWorld();
        Require(saved.monsters.All(v => v.actorId != dead.actorId), "dead monster excluded from checkpoint");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline = Time.realtimeSinceStartup + 30;
        while ((view || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        Require(!view, "shutdown releases actor views");
        yield return new WaitForSecondsRealtime(.5f);
        server.Dispose();
        server = new LocalServer(root, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        ClickLogin();
        deadline = Time.realtimeSinceStartup + 90;
        while ((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        world = (HomeWorld)typeof(HomeSystem).GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
        logic = (HomeVirtualWorld)world.virtualWorld;
        Require(logic.actor.enemies.Count == saved.monsters.Count, "restart restores living roster");
        Require(logic.actor.enemies.All(v => v.input is AIInput && v.GetSkills().Count > 0), "restored monsters regain AI and skills");
        XPluginUtility.FireEvent(new ReturnToLogin());
        yield return new WaitForSecondsRealtime(2);
        File.AppendAllText(Output, "PASS ALL\n");
        server.Dispose();
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        camera.transform.position=target.position+new Vector3(-3f,2.2f,-4f);
        camera.transform.LookAt(target.position+Vector3.up*.9f);
        camera.fieldOfView=30;
        var texture=new RenderTexture(640,640,24);
        camera.targetTexture=texture;
        camera.Render();
        var previous=RenderTexture.active;
        RenderTexture.active=texture;
        var pixels=new Texture2D(640,640,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,640,640),0,0);
        pixels.Apply();
        File.WriteAllBytes(Path.GetFullPath(path),pixels.EncodeToPNG());
        RenderTexture.active=previous;
        camera.targetTexture=null;
        texture.Release();
        UnityEngine.Object.Destroy(pixels);
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(go);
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











