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
public static class FacilityTaskProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261210-extra-facilities/unity-result.txt";
    static LocalServer server;
    static int errors;
    static FacilityTaskProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/FacilityTaskProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/FacilityTaskProbe.cs"); return; }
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
        errors=0;
        Application.logMessageReceived+=CountError;
        Application.runInBackground=true;
        Rpg3xIntegration.SetGameView();
        float deadline=Time.realtimeSinceStartup+40;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        string profile=Path.GetFullPath("../runs/20261210-extra-facilities/profile-"+Guid.NewGuid().ToString("N"));
        server=new LocalServer(profile,Application.version);
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));
        ClickLogin();
        deadline=Time.realtimeSinceStartup+120;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(UnityEngine.Object.FindObjectOfType<UIHome>(),"Home loaded with facility NPC resources");
        var system=XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        var world=GetWorld(system);
        var logic=(HomeVirtualWorld)world.virtualWorld;
        var display=(HomeDisplayWorld)world.displayWorld;
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var login=XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        var db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(server);
        var sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(db);
        var npcs=(System.Collections.Generic.Dictionary<int,ActorShape>)typeof(HomeDisplayWorld).GetField("facilityNpcs",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(display);
        Require(npcs.Count==7&&npcs.Where(p=>p.Key<=5).All(p=>!p.Value.transform.gameObject.activeSelf)&&npcs.Where(p=>p.Key>5).All(p=>p.Value.transform.gameObject.activeSelf),"five NPCs prepared and hidden before unlock");
        Require(master.GetUnlockedFacilities().OrderBy(v=>v).SequenceEqual(new[]{6,7}),"new profile starts with facilities locked");
        var query=WorldEventUtility.CreateEngine(logic);
        Require(!query.Evaluate("IsFacilityUnlocked(5)",query.CreateContext()).AsBoolean(),"invasion condition locked during tutorial");
        var nav=(Oathx.Pathfinder.PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(logic);
        foreach(var f in Config.Excel.facilityConfig.Values)
            Require(nav.TryFindPath(logic.position,new F64Vector3D(f64.FromFloat(f.X),f64.Zero,f64.FromFloat(f.Z)),out _),"NPC and task location reachable "+f.ID);
        Require(logic.FindActor(99995) is BuildingActor,"rubble registered as building actor");
        foreach(int id in new[]{6,7})
        {
            var point=npcs[id].transform.position+Vector3.up;
            var direction=Quaternion.Euler(35,-135,0)*Vector3.forward;
            Require(display.TryGetFacility(new Ray(point-direction*30,direction),out var hit)&&hit==id,"NPC pointer hit resolves facility "+id);
            Require(world.InteractFacility(id),"default-open facility interaction "+id);
            SaveBuilding(npcs[id].transform,"new-npc-"+id);
        }
        long expectedGold=master.GetResourceValue(70001);
        foreach(var f in Config.Excel.facilityConfig.Values.Where(f=>f.UnlockTask>0).OrderBy(f=>f.UnlockTask))
        {
            var task=master.tasks.GetCurrentTask();
            Require(task.taskId==f.UnlockTask,"configured task order "+f.ID);
            Require(!npcs[f.ID].transform.gameObject.activeSelf,"NPC stays hidden until reward commit "+f.ID);
            var request=new ReqTaskInteract{taskId=task.taskId,facilityId=f.ID,xRaw=f64.FromFloat(f.X).Raw,zRaw=f64.FromFloat(f.Z).Raw,sessionToken=login.sessionToken};
            Require(db.FinishTaskTalk(task.taskId)==null,"FinishTalk cannot bypass facility condition");
            var wrong=new ReqTaskInteract{taskId=task.taskId,facilityId=f.ID,xRaw=0,zRaw=f64.FromInt(1000).Raw};
            Require(db.InteractTask(wrong)==null,"distant interaction rejected");
            wrong.xRaw=request.xRaw;wrong.zRaw=request.zRaw;wrong.facilityId=999;
            Require(db.InteractTask(wrong)==null,"wrong facility rejected");
            if(f.ID==1)
            {
                var later=Config.Excel.facilityConfig[2];
                Require(db.InteractTask(new ReqTaskInteract{taskId=later.UnlockTask,facilityId=later.ID,xRaw=f64.FromFloat(later.X).Raw,zRaw=f64.FromFloat(later.Z).Raw})==null,"future task rejected");
                request.sessionToken="invalid";Rpc.TaskInteract(request);yield return null;yield return null;yield return null;
                Require(master.tasks.GetStatus(task.taskId)==TaskStatus.Active,"unauthorized RPC cannot advance task");
                request.sessionToken=login.sessionToken;
            }
            var costs=TaskParameters.Read(task.taskId).costs;
            Require(UnityEngine.Object.FindObjectOfType<UIHome>().Invalidate(master),"task HUD refresh succeeds "+f.ID);
            if(costs.Count>0)Require(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Text>().Any(t=>t.text.Contains("金币 5")),"configured gold cost text visible "+f.ID);
            if(costs.Count>0)
            {
                var saved=Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"));
                sql.Execute("UPDATE master_resources SET number=0 WHERE prop_id=70001");
                Require(db.InteractTask(request)==null,"insufficient resources rejected without task advance");
                sql.Execute("UPDATE master_resources SET number=? WHERE prop_id=70001",saved);
            }
            Click(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>().Single(b=>b.name=="TaskClick"));
            deadline=Time.realtimeSinceStartup+90;
            while(master.tasks.GetStatus(task.taskId)!=TaskStatus.Ready&&Time.realtimeSinceStartup<deadline)yield return null;
            Require(master.tasks.GetStatus(task.taskId)==TaskStatus.Ready,"actual HUD navigation and RPC completes condition "+f.ID);
            expectedGold-=costs.Sum(c=>c.number);
            Require(master.GetResourceValue(70001)==expectedGold,"configured cost charged once");
            Require(!master.IsFacilityUnlocked(f.ID)&&!npcs[f.ID].transform.gameObject.activeSelf,"completion waits for explicit unlock reward");
            Rpc.TaskInteract(request);Rpc.TaskInteract(request);yield return new WaitForSecondsRealtime(.1f);
            Require(Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"))==expectedGold,"duplicate interaction does not charge again");
            Click(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>().Single(b=>b.name=="TaskClick"));
            deadline=Time.realtimeSinceStartup+10;
            while(!master.IsFacilityUnlocked(f.ID)&&Time.realtimeSinceStartup<deadline)yield return null;
            Require(master.IsFacilityUnlocked(f.ID)&&npcs[f.ID].transform.gameObject.activeSelf,"committed unlock shows NPC "+f.ID);
            expectedGold+=Config.Excel.taskConfig[task.taskId].Rewards.Sum(r=>r.Num);
            Require(master.GetResourceValue(70001)==expectedGold,"configured reward committed");
            var pos=npcs[f.ID].transform.position;
            Require(Vector3.Distance(pos,new Vector3(f.X,f.Y,f.Z))<.001f,"NPC uses configured station");
            Require(npcs[f.ID].transform.GetComponentsInChildren<Renderer>().All(r=>r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),"NPC inherits circular shadow policy");
            Rpc.TaskReceive(new ReqTaskReceive{taskId=task.taskId,sessionToken=login.sessionToken});yield return new WaitForSecondsRealtime(.1f);
            Require(Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"))==expectedGold,"duplicate reward does not pay twice");
            SaveBuilding(npcs[f.ID].transform,"npc-"+f.ID);
            if(f.ID==3){ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261210-extra-facilities/shop-arrival.png"));yield return null;}
        }
        Require(master.tasks.GetCurrentTask()==null&&master.GetUnlockedFacilities().Count==7,"configured five-facility line completed");
        Require(query.Evaluate("IsFacilityUnlocked(5)",query.CreateContext()).AsBoolean(),"invasion condition opens after unlock line");
        var detached=master.GetUnlockedFacilities();detached.Clear();
        Require(master.GetUnlockedFacilities().Count==7,"entity unlock snapshot is detached");
        logic.Pause();display.Pause();
        var animator=npcs[1].transform.GetComponentInChildren<Animator>();
        float normalized=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return new WaitForSecondsRealtime(.3f);
        Require(!animator.enabled&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime==normalized,"NPC animation freezes during pause");
        logic.Run();display.Run();yield return new WaitForSecondsRealtime(.2f);
        Require(animator.enabled&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime!=normalized,"NPC animation resumes");
        var checkpoint=world.CaptureWorld();db.SaveWorld(checkpoint);
        Require((long)sql.Scalar("SELECT count(*) FROM master_facilities")==7,"world saves cannot overwrite permanent unlocks");
        var oldNpcs=npcs.Values.Select(n=>n.transform).ToArray();
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+50;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(oldNpcs.All(v=>!v),"world close destroys all owned NPCs");
        server.Dispose();server=new LocalServer(profile,Application.version);
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));
        yield return new WaitForSecondsRealtime(1);ClickLogin();
        deadline=Time.realtimeSinceStartup+120;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        world=GetWorld(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        display=(HomeDisplayWorld)world.displayWorld;
        npcs=(System.Collections.Generic.Dictionary<int,ActorShape>)typeof(HomeDisplayWorld).GetField("facilityNpcs",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(display);
        Require(master.GetUnlockedFacilities().Count==7&&master.GetResourceValue(70001)==expectedGold,"reopened SQL restores progress rewards and unlocks");
        Require(npcs.Count==7&&npcs.Values.All(n=>n.transform.gameObject.activeSelf),"relogin restores exactly five visible NPCs");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261210-extra-facilities/home-unlocked.png"));
        yield return null;
        // Exercise the previous schema using a copy of a completed earlier probe profile.
        var legacy=Directory.GetFiles(Path.GetFullPath("../runs/20261210-death-navigation"),"*.sqlite3",SearchOption.AllDirectories).First();
        string migrated=Path.GetFullPath("../runs/20261210-extra-facilities/migration-"+Guid.NewGuid().ToString("N")+".sqlite3");
        File.Copy(legacy,migrated);
        string account;long gold;long heroes;
        using(var old=SqlDatabase.Open(migrated))
        {
            Require(old.schemaVersion==8,"legacy schema8 fixture");
            account=(string)old.Scalar("SELECT account_id FROM local_account LIMIT 1");
            gold=Convert.ToInt64(old.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources"));
            heroes=Convert.ToInt64(old.Scalar("SELECT count(*) FROM server_hero"));
        }
        using(var upgraded=new DataBaseService(migrated))
        {
            var data=upgraded.Login(account,1,()=>{throw new Exception("must not recreate migrated player");}).data;
            Require(data.unlockedFacilities.OrderBy(v=>v).SequenceEqual(new[]{6,7})&&data.tasks.Any(t=>t.taskId==62001),"schema8 upgrade adds new configured tasks without unlocking");
            Require(data.heros.Count==heroes&&data.resources.Values.Sum()==gold,"migration preserves old heroes and resources");
        }
        using(var upgraded=new DataBaseService(migrated))
            Require(upgraded.Login(account,1,()=>{throw new Exception();}).data.tasks.Count>0,"schema9 database reopens");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+50;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        server.Dispose();
        Application.logMessageReceived-=CountError;
        Require(errors==0,"no Unity errors or exceptions during task line");
        File.AppendAllText(Output,"PASS ALL\n");
    }
    static void CountError(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
    static Material[] Materials(Transform view)=>view.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
    static HomeWorld GetWorld(HomeSystem system) => (HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(system);
    static void SaveBuilding(Transform model,string name)
    {
        SaveCloseup(model,"../runs/20261210-extra-facilities/"+name+".png");
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        var bounds=target.GetComponentsInChildren<Renderer>().First().bounds;
        foreach(var renderer in target.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        camera.transform.rotation=Quaternion.Euler(35,-135,0);
        camera.transform.position=bounds.center-camera.transform.forward*22f;
        camera.orthographic=true;camera.orthographicSize=6;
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

















