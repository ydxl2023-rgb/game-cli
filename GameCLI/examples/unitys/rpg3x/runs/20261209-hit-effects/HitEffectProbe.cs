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
public static class HitEffectProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-hit-effects/unity-result.txt";
    static LocalServer server;
    static HitEffectProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/HitEffectProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/HitEffectProbe.cs"); return; }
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

        Rpg3xIntegration.SetGameView();
        float deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(1);
        string root = Path.GetFullPath("../runs/20261209-hit-effects/profile-" + Guid.NewGuid().ToString("N"));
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
        var actor = logic.actor;
        var animator = view.GetComponentInChildren<Animator>();
        actor.SetPropertyBaseValue((int)UnitProperty.MaxHp, f64.FromInt(1000000));
        actor.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(1000000));
        deadline = Time.realtimeSinceStartup + 20;
        while (actor.enemies.Count == 0 && Time.realtimeSinceStartup < deadline) yield return null;
        Require(actor.enemies.Count == 3, "natural 06:30 monster spawn");
        for (int batch = 0; batch < 6 && logic.CaptureWorld().monsters.Select(v => v.characterId).Distinct().Count() < 5; batch++)
        {
            Require(logic.SpawnGroup(1), "spawn profession test batch");
            yield return null;
        }
        var roster = logic.CaptureWorld().monsters;
        Require(roster.Select(v => v.characterId).Distinct().Count() == 5, "five professions available");
        foreach (var enemy in actor.enemies) { enemy.aiAgent.enabled = false; enemy.InterruptSkill(); }
        yield return new WaitForSecondsRealtime(4);
        int hitCommands = 0;
        int impacts = 0;
        int wrongTargets = 0;
        logic.frameProduced += frame =>
        {
            foreach (var command in frame.commands)
            {
                if (command.op.ToString() == "Hit")
                {
                    hitCommands++;
                    if (command.actorId != actor.actorId) wrongTargets++;
                    File.AppendAllText(Output,"HIT tick="+frame.tick+" target="+command.actorId+" hp="+actor.GetPropertyValue((int)UnitProperty.Hp)+"\n");
                }
                if (command.op == RenderOp.BattleVisual && command.battleVisual.kind == BattleVisualKind.Stop && command.battleVisual.impacted) impacts++;
            }
        };
        foreach (int profession in new[] {21001,25001})
        {
            var attacker = logic.FindActor(roster.First(v => v.characterId == profession).actorId);
            foreach (var skill in attacker.GetSkills()) { skill.remainingCooldown = f64.Zero; skill.isEnabled = ((ActorSkill)skill).animation == "Attack1"; }
            var beforeHealth = actor.GetPropertyValue((int)UnitProperty.Hp);
            int beforeHits = hitCommands;
            int beforeImpacts = impacts;
            attacker.aiAgent.enabled = true;
            deadline = Time.realtimeSinceStartup + 35;
            while (actor.GetPropertyValue((int)UnitProperty.Hp) == beforeHealth && Time.realtimeSinceStartup < deadline) yield return null;
            Require(actor.GetPropertyValue((int)UnitProperty.Hp) < beforeHealth, "actual damage profession " + profession);
            if (profession == 21001)
            {
                Require(hitCommands > beforeHits, "melee emits actual hit command");
                Require(wrongTargets == 0, "hit command targets victim");
            }
            else Require(impacts > beforeImpacts, "arrow impact emitted on arrival");
            var particles = UnityEngine.Object.FindObjectsOfType<ParticleSystem>();
            string expected = profession == 21001 ? "effect_hit" : "bullet_bow_fire_hit";
            var rootEffect = UnityEngine.Object.FindObjectsOfType<Transform>().FirstOrDefault(v => v.name == expected + "(Clone)");
            Require(rootEffect, "original hit prefab instantiated " + expected);
            yield return null;
            Require(rootEffect.GetComponentsInChildren<ParticleSystem>().Any(v => v.isPlaying || v.particleCount > 0), "hit particles playing " + expected);
            Require(Vector3.Distance(rootEffect.position, view.position) < 3f, "effect placed on victim " + expected);
            SaveCloseup(view, "../runs/20261209-hit-effects/Hit-"+profession+".png");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-hit-effects/Combat-"+profession+".png"));
            attacker.aiAgent.enabled = false;
            attacker.InterruptSkill();
            yield return new WaitForSecondsRealtime(3);
        }
        actor.SetPropertyBaseValue((int)UnitProperty.Hp, f64.One);
        bool fatalOrdered = false;
        logic.frameProduced += frame =>
        {
            int hit = Array.FindIndex(frame.commands.ToArray(), c => c.op.ToString() == "Hit" && c.actorId == actor.actorId);
            int death = Array.FindIndex(frame.commands.ToArray(), c => c.op == RenderOp.Death && c.actorId == actor.actorId);
            if (death >= 0) fatalOrdered = hit >= 0 && hit < death;
        };
        var warrior = logic.FindActor(roster.First(v => v.characterId == 21001).actorId);
        foreach (var skill in warrior.GetSkills()) skill.remainingCooldown = f64.Zero;
        warrior.aiAgent.enabled = true;
        deadline = Time.realtimeSinceStartup + 15;
        while (actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero && Time.realtimeSinceStartup < deadline) yield return null;
        Require(actor.GetPropertyValue((int)UnitProperty.Hp) == f64.Zero, "fatal melee damage");
        Require(fatalOrdered, "fatal hit command precedes death in same frame");
        yield return new WaitForSecondsRealtime(.2f);
        Require(animator.GetBool("dead"), "hit does not suppress death animation");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline = Time.realtimeSinceStartup + 30;
        while ((view || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        Require(!view, "shutdown releases actor and hit effects");
        server.Dispose();
        File.AppendAllText(Output, "PASS ALL\n");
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











