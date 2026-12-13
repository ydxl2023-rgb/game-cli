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
public static class SkillTimelineProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-random-spawn/unity-result.txt";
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
        string root = Path.GetFullPath("../runs/20261209-random-spawn/profile-" + Guid.NewGuid().ToString("N"));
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
        Require(Config.Excel.worldEventConfig[1].Hour==6 && Config.Excel.worldEventConfig[1].Minute==30,"source schedule is 06:30");
        deadline=Time.realtimeSinceStartup+15;
        while(logic.actor.enemies.Count==0 && Time.realtimeSinceStartup<deadline) yield return null;
        Require(logic.actor.enemies.Count==3,"06:30 naturally spawns within fifteen real seconds");
        yield return new WaitForSecondsRealtime(.3f);
        var receipt = logic.scheduler.Capture().Single();
        Require(receipt.lastMinute == 390, "exact due minute recorded");
        var firstBatch=logic.CaptureWorld().monsters;
        Require(firstBatch.Select(value=>value.characterId).Distinct().Count()==3,"first batch contains three different professions");
        File.AppendAllText(Output,"first batch="+string.Join(",",firstBatch.Select(value=>value.characterId))+"\n");
        foreach(var enemy in logic.actor.enemies)
        {
            Require(world.displayWorld.TryGetView(enemy.actorId, out var enemyView) && enemyView.gameObject.activeInHierarchy,
                "spawn frame creates visible enemy " + enemy.actorId);
            Require(enemy.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero, "enemy has configured health");
            var anim=enemyView.GetComponentInChildren<Animator>();
            Require(anim.GetBool(ActorAnimationNames.fight),"cloned weapon stance retained "+enemy.actorId);
            Require(anim.GetCurrentAnimatorStateInfo(0).IsName(ActorAnimationNames.fightState),"armed Fight animation "+enemy.actorId);
            var avatar=enemyView.GetComponent<Oathx.Avatar.XAvatarActor>();
            foreach(var point in WorldEventConfiguration.BuildAvatar(firstBatch.Single(value=>value.actorId==enemy.actorId).characterId).attachments.Keys.Select(value=>value.ToString()))
            {
                var bone=avatar.GetBoneNogPoint(point);
                Require(bone && bone.childCount>0,"weapon attached to original socket "+point);
                File.AppendAllText(Output,"mount "+point+" child="+bone.GetChild(0).name+" local="+bone.GetChild(0).localPosition+"\n");
            }
        }
        world.displayWorld.TryGetView(logic.actor.enemies[0].actorId,out var closeView);
        SaveCloseup(closeView,"../runs/20261209-random-spawn/ArmedMonster.png");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-random-spawn/MorningSpawn.png"));
        yield return new WaitForEndOfFrame();
        logic.clock.Update(f64.FromInt(491) - logic.clock.elapsedSeconds);
        yield return new WaitForSecondsRealtime(.3f);
        Require(logic.actor.enemies.Count == 6, "next day repeats spawn");
        logic.clock.Update(f64.FromInt(971) - logic.clock.elapsedSeconds);
        yield return new WaitForSecondsRealtime(.3f);
        Require(logic.actor.enemies.Count == 6, "condition skips crowded occurrence");
        Require(logic.scheduler.Capture().Single().lastMinute == 3270, "skipped occurrence consumed once");
        var saved = logic.CaptureWorld();
        var pool=Config.Excel.worldSpawnConfig[1].CharacterIds;
        var expectedNext=new WorldSpawnRandom(saved.spawnRandomState).Select(pool,3);
        Require(saved.spawnRandomState!=0,"random state captured");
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
        Require(logic.scheduler.Capture().Single().lastMinute == 3270,"SQL restart restores skipped receipt");
        Require(logic.CaptureWorld().spawnRandomState==saved.spawnRandomState,"SQL restart restores exact random state");
        yield return new WaitForSecondsRealtime(1);
        Require(logic.actor.enemies.Count == 6,"restored occurrence does not replay");
        foreach(var enemy in logic.actor.enemies)
            Require(world.displayWorld.TryGetView(enemy.actorId,out var restoredView) && restoredView.gameObject.activeInHierarchy,
                "restored monster visible " + enemy.actorId);
        Require(logic.SpawnGroup(1),"restored world accepts next random batch");
        var nextBatch=logic.CaptureWorld().monsters.Skip(6).Select(value=>value.characterId).ToArray();
        Require(nextBatch.SequenceEqual(expectedNext),"restored next batch matches uninterrupted random sequence");
        for(int batch=0;batch<8;batch++)
        {
            var before=logic.CaptureWorld().monsters.Count;
            Require(logic.SpawnGroup(1),"random profession batch created");
            yield return new WaitForSecondsRealtime(.2f);
            var chosen=logic.CaptureWorld().monsters.Skip(before).ToArray();
            Require(chosen.Select(value=>value.characterId).Distinct().Count()==3,"random batch professions unique");
            foreach(var member in chosen)
            {
                Require(world.displayWorld.TryGetView(member.actorId,out var shape),"profession view loaded "+member.characterId);
                var anim=shape.GetComponentInChildren<Animator>();
                Require(anim.GetBool(ActorAnimationNames.fight),"profession armed stance "+member.characterId);
            }
        }
        Require(logic.CaptureWorld().monsters.Select(value=>value.characterId).Distinct().Count()==5,"all five professions spawned and rendered");
        XPluginUtility.FireEvent(new ReturnToLogin());
        yield return new WaitForSecondsRealtime(2);
        File.AppendAllText(Output,"PASS ALL\n");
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











