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
public static class DissolveProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261210-dissolve/unity-result.txt";
    static LocalServer server;
    static DissolveProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/DissolveProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/DissolveProbe.cs"); return; }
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
        string profile = Path.GetFullPath("../runs/20261210-dissolve/profile-" + Guid.NewGuid().ToString("N"));
        server = new LocalServer(profile, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        ClickLogin();
        deadline = Time.realtimeSinceStartup + 90;
        while ((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null;
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        var world = GetWorld(system);
        var logic = (HomeVirtualWorld)world.virtualWorld;
        var setting=(HomeVirtualWorldConfigure)typeof(VirtualWorld).GetProperty("configure",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(logic);
        typeof(HomeVirtualWorld).GetProperty("scheduler").SetValue(logic,new WorldEventScheduler(Array.Empty<WorldEventConfigure>(),setting.time,logic.clock.time.totalMinutes,null));

        var display=world.displayWorld;
        for(int i=0;i<12 && logic.CaptureWorld().monsters.Select(v=>v.characterId).Distinct().Count()<5;i++)
        {
            logic.SpawnGroup(1);
            foreach(var enemy in logic.actor.enemies){enemy.aiAgent.enabled=false;enemy.InterruptSkill();}
            yield return null;
        }
        var roster=logic.CaptureWorld().monsters.GroupBy(v=>v.characterId).Select(g=>g.First()).ToArray();
        Require(roster.Length==5,"all five professions spawned");
        int neighbour=logic.actor.enemies.Select(v=>v.actorId).First(id=>roster.All(v=>v.actorId!=id));
        Require(display.TryGetView(neighbour,out var live),"living neighbour view");
        var liveMaterials=Materials(live);
        var views=roster.Select(v=>{Require(display.TryGetView(v.actorId,out var view),"monster view "+v.characterId);return view;}).ToArray();
        foreach(var row in roster)logic.FindActor(row.actorId).SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        yield return null;yield return null;yield return null;
        foreach(var view in views)Require(view.GetComponentInChildren<Animator>().GetBool("dead"),"death animation flag");
        var dissolve=views.SelectMany(Materials).Where(m=>m && m.shader.name.Contains("Dissolve")).ToArray();
        Require(dissolve.Length>0,"private dissolve materials installed");
        Require(dissolve.All(m=>m.GetFloat("_Clip")<.05f),"initial clip near zero");
        SaveBuilding(views[0],"0-start");
        yield return new WaitForSecondsRealtime(2);
        float clip=dissolve[0].GetFloat("_Clip");
        Require(clip>0 && clip<1,"dissolve advances gradually");
        SaveBuilding(views[0],"2-seconds");
        logic.Pause();display.Pause();
        long tick=logic.currentTick;
        yield return new WaitForSecondsRealtime(1);
        Require(dissolve[0].GetFloat("_Clip")==clip && logic.currentTick==tick,"pause freezes clip and corpse clock");
        logic.Run();display.Run();
        yield return new WaitForSecondsRealtime(1.5f);
        SaveBuilding(views[0],"3-5-seconds");
        Require(dissolve[0].GetFloat("_Clip")>clip,"clip continues after resume");
        Require(roster.All(v=>logic.TryFindActor(v.actorId,out _)),"corpses retained before six seconds");
        Require(Materials(live).SequenceEqual(liveMaterials),"living neighbour materials unchanged");
        yield return new WaitForSecondsRealtime(3);
        Require(roster.All(v=>!logic.TryFindActor(v.actorId,out _)),"all dead actors removed after six seconds");
        Require(roster.All(v=>!display.TryGetView(v.actorId,out _)),"all corpse views removed");
        Require(views.All(v=>!v) && dissolve.All(m=>!m),"corpse objects and private materials destroyed");
        display.TryGetView(logic.actor.actorId,out var player);
        var playerMaterials=Materials(player);
        display.TryGetView(100001,out var building);
        logic.actor.SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        logic.FindActor(100001).SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        yield return new WaitForSecondsRealtime(.2f);
        Require(Materials(player).SequenceEqual(playerMaterials),"player death keeps original materials");
        Require(!Materials(building).Any(m=>m.shader.name.Contains("Dissolve")),"building death does not dissolve");
        logic.FindActor(neighbour).SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        yield return new WaitForSecondsRealtime(.3f);
        var interruptedMaterials=Materials(live).Where(m=>m.shader.name.Contains("Dissolve")).ToArray();
        Require(interruptedMaterials.Length>0,"mid-dissolve cleanup fixture");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+40;
        while((live || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline)yield return null;
        Require(!live && interruptedMaterials.All(m=>!m),"world exit releases in-progress corpse and materials");
        server.Dispose();
        File.AppendAllText(Output,"PASS ALL\n");
    }
    static Material[] Materials(Transform view)=>view.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
    static HomeWorld GetWorld(HomeSystem system) => (HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(system);
    static void SaveBuilding(Transform model,string name)
    {
        SaveCloseup(model,"../runs/20261210-dissolve/"+name+".png");
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        var bounds=target.GetComponentsInChildren<Renderer>().First().bounds;
        foreach(var renderer in target.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        camera.transform.position=bounds.center+new Vector3(1.2f,1.5f,-1.8f).normalized*Mathf.Max(3f,bounds.size.magnitude*1.8f);
        camera.transform.LookAt(bounds.center);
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

















