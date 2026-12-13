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
public static class InteractiveBuildingsProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    static int targetId = 100000;
    static string Output => "../runs/20261210-interactive-buildings/unity-"+targetId+".txt";
    static LocalServer server;
    static InteractiveBuildingsProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/InteractiveBuildingsProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/InteractiveBuildingsProbe.cs"); return; }
        if (action == "export") { SkillTimelineExporter.Export(); return; }
        if (!EditorApplication.isPlaying) return;
        targetId = int.Parse(action);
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
        string profile = Path.GetFullPath("../runs/20261210-interactive-buildings/profile-" + Guid.NewGuid().ToString("N"));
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
        var building = (BuildingActor)logic.FindActor(targetId);
        var nav = (Oathx.Pathfinder.PathfinderService)typeof(HomeVirtualWorld).GetField("navigation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(logic);
        var map = (Oathx.Pathfinder.GridMap)typeof(HomeVirtualWorld).GetField("map", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(logic);
        var model = GameObject.Find(Config.Excel.buildingConfig[targetId].ScenePath);
        Require(model, "original scene building bound");
        Require(logic.CaptureWorld().buildings.Count==6,"six configured buildings installed");
        foreach(var row in Config.Excel.buildingConfig.Values.Where(v=>v.ID!=targetId)) logic.FindActor(row.ID).SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        var position = model.transform.position; var rotation = model.transform.rotation; var scale = model.transform.localScale;
        Require(building.campId == logic.actor.campId && building.input == null, "friendly stationary building actor");
        Require(!nav.TryGetAgentState(building.actorId, out _), "building has no crowd agent");
        Require(building.GetPropertyValue((int)UnitProperty.Hp) == f64.FromInt(1000), "configured initial health");
        nav.TryWorldToCell(logic.GetActorPosition(building.actorId), out var centerCell);
        bool walkable = map.IsWalkable(centerCell.x, centerCell.z);
        File.AppendAllText(Output, "BOUNDS "+building.min+" "+building.max+" centerWalkable="+walkable+"\n");
        SaveBuilding(model.transform, "Intact");
        for (int batch = 0; batch < 15 && logic.CaptureWorld().monsters.Select(v => v.characterId).Distinct().Count() < 5; batch++)
        {
            logic.SpawnGroup(1);
            foreach (var enemy in logic.actor.enemies) { enemy.aiAgent.enabled = false; enemy.InterruptSkill(); }
            yield return null;
        }
        var roster = logic.CaptureWorld().monsters;
        Require(roster.Any(v => v.characterId == 21001) && roster.Any(v => v.characterId == 25001), "melee and ranged test actors");
        foreach(var record in roster.Where(v => v.actorId != roster.First(x=>x.characterId==21001).actorId && v.actorId != roster.First(x=>x.characterId==25001).actorId)) logic.DestroyActor(record.actorId);
        logic.actor.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
        yield return new WaitForSecondsRealtime(3);
        int healthCommands=0, deaths=0, impacts=0;
        bool ordered=false;
        logic.frameProduced += frame =>
        {
            var commands=frame.commands.ToArray();
            healthCommands += commands.Count(c=>c.actorId==building.actorId && c.op==RenderOp.Health);
            impacts += commands.Count(c=>c.op==RenderOp.BattleVisual && c.battleVisual.kind==BattleVisualKind.Stop && c.battleVisual.impacted);
            int death=Array.FindIndex(commands,c=>c.actorId==building.actorId && c.op==RenderOp.Death);
            if(death>=0) { deaths++; ordered=Array.FindIndex(commands,c=>c.actorId==building.actorId && c.op==RenderOp.Health)<death; }
        };
        foreach (int profession in new[]{21001,25001})
        {
            var attacker=logic.FindActor(roster.First(v=>v.characterId==profession).actorId);
            foreach(var skill in attacker.GetSkills()) { skill.remainingCooldown=f64.Zero; skill.isEnabled=((ActorSkill)skill).animation=="Attack1"; }
            f64 before=building.GetPropertyValue((int)UnitProperty.Hp);
            int beforeImpacts=impacts;
            attacker.aiAgent.enabled=true;
            deadline=Time.realtimeSinceStartup+65;
            while(building.GetPropertyValue((int)UnitProperty.Hp)==before && Time.realtimeSinceStartup<deadline) yield return null;
            File.AppendAllText(Output,"ATTACKER "+profession+" position="+logic.GetActorPosition(attacker.actorId)+" target="+building.actorId+" skill="+attacker.currentSkillExecution?.animation+" hp="+building.GetPropertyValue((int)UnitProperty.Hp)+"\n");
            Require(building.GetPropertyValue((int)UnitProperty.Hp)<before,"real AI building damage "+profession);
            var point=logic.GetActorPosition(attacker.actorId);
            Require(point.X<building.min.X || point.X>building.max.X || point.Z<building.min.Z || point.Z>building.max.Z,"attacker stays outside footprint "+profession);
            if(profession==25001) Require(impacts>beforeImpacts,"ranged arrow impacts building");
            SaveBuilding(model.transform,"Hit-"+profession);
            attacker.aiAgent.enabled=false; attacker.InterruptSkill();
            yield return new WaitForSecondsRealtime(3);
        }
        Require(healthCommands>=2,"logic publishes health changes");
        building.SetPropertyBaseValue((int)UnitProperty.Hp,f64.One);
        var warrior=logic.FindActor(roster.First(v=>v.characterId==21001).actorId);
        foreach(var skill in warrior.GetSkills()) skill.remainingCooldown=f64.Zero;
        warrior.aiAgent.enabled=true;
        deadline=Time.realtimeSinceStartup+30;
        while(building.GetPropertyValue((int)UnitProperty.Hp)>f64.Zero && Time.realtimeSinceStartup<deadline) yield return null;
        Require(building.GetPropertyValue((int)UnitProperty.Hp)==f64.Zero,"actual lethal attack destroys building");
        yield return new WaitForSecondsRealtime(2);
        Require(deaths==1 && ordered,"health precedes unique death command");
        Require(warrior.currentSkillExecution==null,"AI stops attacking destroyed building");
        Require(map.IsWalkable(centerCell.x,centerCell.z)==walkable,"destruction preserves navigation footprint");
        Require(model.transform.position==position && model.transform.rotation==rotation && model.transform.localScale==scale,"original model transform preserved");
        SaveBuilding(model.transform,"Destroyed");
        Require(logic.CaptureWorld().buildings.Single(v=>v.buildingId==targetId).hpRaw==0,"checkpoint retains zero health");
        typeof(HomeSystem).GetMethod("SaveCheckpoint",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(system,null);
        yield return new WaitForSecondsRealtime(1);
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(master.homeWorld.buildings.Single(v=>v.buildingId==targetId).hpRaw==0,"RPC commits destroyed building");
        server.Dispose();
        using(var db = new DataBaseService(Path.Combine(profile, Config.Excel.propConstById(Config.Excel.CONST_LOCAL_DATABASE_FILE).Value)))
        { db.Login(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId,1,()=>throw new Exception("Unexpected initialization")); }
        server=new LocalServer(profile,Application.version);
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+40;
        while((model || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline) yield return null;
        Require(!model,"scene shutdown releases building");
        yield return new WaitForSecondsRealtime(2);
        ClickLogin();
        deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline) yield return null;
        yield return null;
        system=XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        world=GetWorld(system); logic=(HomeVirtualWorld)world.virtualWorld;
        Require(logic.FindActor(targetId).GetPropertyValue((int)UnitProperty.Hp)==f64.Zero,"server restart restores destroyed building");
        model=GameObject.Find(Config.Excel.buildingConfig[targetId].ScenePath);
        Require(model,"destroyed shell remains after reload");
        var block = new MaterialPropertyBlock();
        var renderer = model.GetComponentsInChildren<Renderer>()[0];
        renderer.GetPropertyBlock(block,0);
        Require(block.GetColor("_BaseColor").maxColorComponent < .3f,"restored destroyed material override");
        SaveBuilding(model.transform,"Restored");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+40;
        while((model || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline) yield return null;
        server.Dispose();
        File.AppendAllText(Output,"PASS ALL\n");
    }
    static HomeWorld GetWorld(HomeSystem system) => (HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(system);
    static void SaveBuilding(Transform model,string name)
    {
        SaveCloseup(model,"../runs/20261210-interactive-buildings/"+targetId+"-"+name+".png");
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        var bounds=target.GetComponentsInChildren<Renderer>().First().bounds;
        foreach(var renderer in target.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        camera.transform.position=bounds.center+new Vector3(13f,16f,-15f);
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











