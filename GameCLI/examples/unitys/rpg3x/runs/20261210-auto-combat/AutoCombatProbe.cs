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
public static class AutoCombatProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261210-auto-combat/unity-result.txt";
    static LocalServer server;
    static AutoCombatProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/AutoCombatProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/AutoCombatProbe.cs"); return; }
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
        string profile = Path.GetFullPath("../runs/20261210-auto-combat/profile-" + Guid.NewGuid().ToString("N"));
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
        Require(logic.SpawnGroup(1),"spawn test targets");
        foreach(var enemy in logic.actor.enemies){enemy.aiAgent.enabled=false;enemy.InterruptSkill();enemy.SetPropertyBaseValue((int)UnitProperty.MaxHp,f64.FromInt(10000));enemy.SetPropertyBaseValue((int)UnitProperty.Hp,f64.FromInt(10000));}
        int starts=0,hits=0,lastTarget=0;
        logic.actor.skillStarted+=execution=>{starts++;File.AppendAllText(Output,"AUTO SKILL "+execution.skillId+"\n");};
        logic.damageResolved+=(source,target,result)=>{if(source==logic.actor.actorId && result.hpChange<f64.Zero){hits++;lastTarget=target;File.AppendAllText(Output,"HIT "+target+" "+result.damage+"\n");}};
        var origin=logic.GetActorPosition(logic.actor.actorId);
        deadline=Time.realtimeSinceStartup+35;
        while(hits==0 && Time.realtimeSinceStartup<deadline)yield return null;
        Require(hits>0 && starts>0,"automatic pursuit and skill damage without skill key");
        Require(logic.GetActorPosition(logic.actor.actorId)!=origin,"automatic pursuit moves player");
        var joystick=UnityEngine.Object.FindObjectOfType<UIJoystick>();
        var pad=(RectTransform)typeof(UIJoystick).GetField("pad",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(joystick);
        Canvas.ForceUpdateCanvases();
        var center=RectTransformUtility.WorldToScreenPoint(null,pad.TransformPoint(pad.rect.center));
        var data=new PointerEventData(EventSystem.current){pointerId=775,button=PointerEventData.InputButton.Left,position=center};
        var raycasts=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,raycasts);
        Require(raycasts.Count>0 && raycasts[0].gameObject.GetComponentInParent<UIJoystick>()==joystick,"real raycast reaches joystick");
        data.pointerPressRaycast=raycasts[0];
        ExecuteEvents.Execute(joystick.gameObject,data,ExecuteEvents.pointerDownHandler);
        data.position=RectTransformUtility.WorldToScreenPoint(null,pad.TransformPoint(pad.rect.center+Vector2.right*pad.rect.width));
        ExecuteEvents.Execute(joystick.gameObject,data,ExecuteEvents.dragHandler);
        Require(joystick.pressed && joystick.axis.sqrMagnitude>.5f,"pointer drag creates manual direction");
        yield return null;yield return null;
        int manualStarts=starts;var manualOrigin=logic.GetActorPosition(logic.actor.actorId);
        deadline=Time.realtimeSinceStartup+2;
        while(Time.realtimeSinceStartup<deadline){ExecuteEvents.Execute(joystick.gameObject,data,ExecuteEvents.dragHandler);yield return null;}
        Require(starts==manualStarts,"holding joystick suppresses automatic skill starts");
        Require(logic.GetActorPosition(logic.actor.actorId)!=manualOrigin,"joystick movement overrides pursuit");
        Require(logic.actor.currentSkillExecution==null,"manual movement interrupts skill");
        ExecuteEvents.Execute(joystick.gameObject,data,ExecuteEvents.pointerUpHandler);
        Require(!joystick.pressed,"pointer release clears manual capture");
        int before=hits;deadline=Time.realtimeSinceStartup+25;
        while(hits==before && Time.realtimeSinceStartup<deadline)yield return null;
        Require(hits>before,"release resumes automatic combat");
                Require(world.RequestWeaponSwitch(1),"switch weapon while automatic combat active");
        var indexField=typeof(HomeWorld).GetField("weaponIndex",BindingFlags.Instance|BindingFlags.NonPublic);
        deadline=Time.realtimeSinceStartup+20;
        while((int)indexField.GetValue(world)!=1 && Time.realtimeSinceStartup<deadline)yield return null;
        Require((int)indexField.GetValue(world)==1,"automatic casting does not starve weapon swap");
        var previews=(System.Collections.Generic.IReadOnlyList<HomeWeaponPreview>)typeof(HomeWorld).GetField("weaponPreviews",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
        var expected=Config.Excel.characterConfig[previews[1].skillCharacterId].Skills;
        Require(logic.actor.GetSkills().Where(v=>v.isEnabled).All(v=>expected.Contains(v.skillId)),"weapon selects matching automatic skills");
        before=hits;deadline=Time.realtimeSinceStartup+25;
        while(hits==before && Time.realtimeSinceStartup<deadline)yield return null;
        Require(hits>before,"new weapon resumes automatic damage");
        Require(world.RequestWeaponSwitch(-1),"restore original weapon");
        deadline=Time.realtimeSinceStartup+20;while((int)indexField.GetValue(world)!=0 && Time.realtimeSinceStartup<deadline)yield return null;
        Require((int)indexField.GetValue(world)==0,"original weapon restored");
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();var hero=master.GetHero(master.mainHeroId);
        hero.SetSkillLevel(11004,1);XPluginUtility.FireEvent(new HeroSkillsChanged{heroId=hero.heroId});
        Require(logic.actor.TryGetSkill(11004,out var learned) && learned.isEnabled,"learned skill event updates combat without pressing skill key");
        int deadTarget=lastTarget;logic.FindActor(deadTarget).SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        before=hits;deadline=Time.realtimeSinceStartup+25;
        while((hits==before || lastTarget==deadTarget) && Time.realtimeSinceStartup<deadline)yield return null;
        Require(hits>before && lastTarget!=deadTarget,"death reselects another live target");
        logic.Pause();display.Pause();long tick=logic.currentTick;before=starts;
        yield return new WaitForSecondsRealtime(1);
        Require(logic.currentTick==tick && starts==before,"pause freezes automatic combat");logic.Run();display.Run();
        foreach(var enemy in logic.actor.enemies.ToArray())enemy.SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
        yield return new WaitForSecondsRealtime(2);before=starts;var stopped=logic.GetActorPosition(logic.actor.actorId);
        yield return new WaitForSecondsRealtime(2);
        Require(starts==before && logic.actor.currentSkillExecution==null,"no living enemies stops skill starts");
        Require(logic.GetActorPosition(logic.actor.actorId)==stopped,"no living enemies stops pursuit");
        display.TryGetView(logic.actor.actorId,out var player);
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+30;
        while((player || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup<deadline)yield return null;
        Require(!player && UnityEngine.Object.FindObjectOfType<UILogin>(),"exit cleans world and returns login");
        server.Dispose();File.AppendAllText(Output,"PASS ALL\n");
    }
    static HomeWorld GetWorld(HomeSystem system) => (HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(system);
    static void SaveBuilding(Transform model,string name)
    {
        SaveCloseup(model,"../runs/20261210-auto-combat/"+name+".png");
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


















