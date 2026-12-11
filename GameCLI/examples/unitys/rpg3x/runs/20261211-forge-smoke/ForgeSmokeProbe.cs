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
public static class ForgeSmokeProbe
{
    const string Output = "../runs/20261211-forge-smoke/unity-result.txt";
    static LocalServer server;
    static ForgeSmokeProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/ForgeSmokeProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/ForgeSmokeProbe.cs"); return; }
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
        Application.runInBackground=true;
        Rpg3xIntegration.SetGameView();
        float deadline=Time.realtimeSinceStartup+40;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        string profile=Path.GetFullPath("../runs/20261211-forge-smoke/profile-"+Guid.NewGuid().ToString("N"));
        server=new LocalServer(profile,Application.version);
        var seedLogin=XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        var seedDb=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(server);
        var seedFactory=(Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),typeof(LocalServer).GetMethod("CreateInitialMaster",BindingFlags.NonPublic|BindingFlags.Static));
        seedDb.Login(seedLogin.accountId,1,seedFactory);
        var seedSql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(seedDb);
        seedSql.Execute("INSERT OR IGNORE INTO master_facilities VALUES(7)");
        seedSql.Execute("DELETE FROM master_tasks WHERE task_id IN(62006,62007)");
        server.Dispose();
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
        Require(npcs.Count==Config.Excel.facilityConfig.Count,"all facility NPC resources prepared");
        Require(!master.IsFacilityUnlocked(7)&&!master.IsFacilityUnlocked(8),"legacy default ruin relocked by configured task, tailor locked");
        Require((long)sql.Scalar("SELECT count(*) FROM master_tasks WHERE task_id IN(62006,62007)")==2,"login adds newly configured tasks to old profile");
        Require(master.GetUnlockedFacilities().Count==Config.Excel.facilityConfig.Values.Count(f=>f.UnlockTask==0),"new profile stores only default unlocked facilities");
        var query=WorldEventUtility.CreateEngine(logic);
        Require(!query.Evaluate("IsFacilityUnlocked(5)",query.CreateContext()).AsBoolean(),"invasion condition locked during tutorial");
        var nav=(Oathx.Pathfinder.PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(logic);
        var candidates=new System.Collections.Generic.List<object>();
        for(float x=-5;x<=8;x+=1)
        for(float z=38;z<=49;z+=1)
        {
            if(nav.TryFindPath(logic.position,new F64Vector3D(f64.FromFloat(x),f64.Zero,f64.FromFloat(z)),out _))
                candidates.Add(new {x,z});
        }
        File.WriteAllText("../runs/20261211-forge-smoke/reachable-points.json",JsonConvert.SerializeObject(candidates));
        foreach(var f in Config.Excel.facilityConfig.Values)
            Require(nav.TryFindPath(logic.position,new F64Vector3D(f64.FromFloat(f.X),f64.Zero,f64.FromFloat(f.Z)),out _),"NPC and task location reachable "+f.ID);
        long expectedGold=master.GetResourceValue(70001);
        foreach(var f in Config.Excel.facilityConfig.Values.Where(f=>f.UnlockTask!=0).OrderBy(f=>f.UnlockTask))
        {
            var task=master.tasks.GetCurrentTask();
            Require(task.taskId==f.UnlockTask,"configured task order "+f.ID);
            Require(!npcs[f.ID].transform.gameObject.activeSelf,"NPC stays hidden until reward commit "+f.ID);
            foreach(var path in f.RepairHidePaths) Require(ScenePart(path).activeSelf,"damaged parts remain before repair");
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
            if(costs.Count>0)
            {
                var saved=Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"));
                sql.Execute("UPDATE master_resources SET number=0 WHERE prop_id=70001");
                Require(db.InteractTask(request)==null,"insufficient resources rejected without task advance");
                sql.Execute("UPDATE master_resources SET number=? WHERE prop_id=70001",saved);
            }
            Click(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>().Single(b=>b.name=="TaskClick"));
            bool repairing=Config.Excel.taskConfig[task.taskId].Condition=="RepairFacility";
            if(repairing)
            {
                deadline=Time.realtimeSinceStartup+90;
                while(!RepairButton()&&Time.realtimeSinceStartup<deadline)yield return null;
                Require(RepairButton(),"navigation reveals repair button "+f.ID);
                Require(master.tasks.GetStatus(task.taskId)==TaskStatus.Active&&!master.IsFacilityUnlocked(f.ID),"arrival does not submit repair");
                Require(master.GetResourceValue(70001)==expectedGold,"arrival does not charge");
                if(f.ID==1)
                {
                    Require(world.RequestMove(new Vector3(f.X+6,0,f.Z)),"walk away accepted");
                    deadline=Time.realtimeSinceStartup+30;
                    while(RepairButton()&&Time.realtimeSinceStartup<deadline)yield return null;
                    Require(!RepairButton(),"repair button hides outside radius");
                    Require(!world.RepairFacility(f.ID),"out of range repair rejected");
                    Click(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>().Single(b=>b.name=="TaskClick"));
                    deadline=Time.realtimeSinceStartup+60;
                    while(!RepairButton()&&Time.realtimeSinceStartup<deadline)yield return null;
                }
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-forge-smoke/button-"+f.ID+".png"));
                yield return new WaitForEndOfFrame();
                Click(RepairButton());
                world.RepairFacility(f.ID);
                deadline=Time.realtimeSinceStartup+15;
                while(!master.IsFacilityUnlocked(f.ID)&&Time.realtimeSinceStartup<deadline)yield return null;
                Require(master.IsFacilityUnlocked(f.ID),"repair SQL atomically unlocks "+f.ID);
                Require(master.tasks.GetStatus(task.taskId)==TaskStatus.Claimed,"repair auto receives task");
                expectedGold-=costs.Sum(c=>c.number);
                expectedGold+=Config.Excel.taskConfig[task.taskId].Rewards.Sum(r=>r.Num);
                Require(master.GetResourceValue(70001)==expectedGold,"repair debit and reward exactly once");
                object repair=RepairView(display,f.ID);
                Require(Flag(repair,"isRepairing")&&!Flag(repair,"isComplete"),"repair effect precedes model swap");
                Require(!npcs[f.ID].transform.gameObject.activeSelf,"NPC hidden during construction");
                foreach(var path in f.RepairHidePaths) Require(ScenePart(path).activeSelf,"damaged parts remain during construction");
                logic.Pause();display.Pause();
                float remaining=(float)repair.GetType().GetField("remaining",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(repair);
                yield return new WaitForSecondsRealtime(.5f);
                Require((float)repair.GetType().GetField("remaining",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(repair)==remaining,"pause freezes construction clock");
                logic.Run();display.Run();
                yield return new WaitForSecondsRealtime(.8f);
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-forge-smoke/construction-"+f.ID+".png"));
                yield return new WaitForEndOfFrame();
                deadline=Time.realtimeSinceStartup+10;
                while(!Flag(repair,"isComplete")&&Time.realtimeSinceStartup<deadline)yield return null;
                Require(Flag(repair,"isComplete")&&!Flag(repair,"isRepairing"),"repair completes after configured duration");
                Require(npcs[f.ID].transform.gameObject.activeSelf,"NPC appears after model swap");
                foreach(var path in f.RepairHidePaths) Require(!ScenePart(path).activeSelf,"damaged parts hidden after model swap");
                var effect=(GameObject)repair.GetType().GetField("effect",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(repair);
                Require(!effect,"construction effect cleaned");
                if(f.ID==5)
                {
                    var ambient=(GameObject)repair.GetType().GetField("ambient",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(repair);
                    Require(ambient,"smoke exists after forge repair");
                    var smoke=ambient.GetComponentInChildren<ParticleSystem>();
                    yield return new WaitForSecondsRealtime(2);
                    Require(smoke.isPlaying && smoke.particleCount>0 && smoke.particleCount<=40,"smoke rises with bounded live particles");
                    display.Pause();logic.Pause();
                    float smokeTime=smoke.time;
                    yield return new WaitForSecondsRealtime(.4f);
                    Require(smoke.isPaused && smoke.time==smokeTime,"world pause freezes smoke");
                    display.Run();logic.Run();
                    Require(smoke.isPlaying,"world resume restarts smoke");
                }
            }
            else
            {
                deadline=Time.realtimeSinceStartup+90;
                while(master.tasks.GetStatus(task.taskId)!=TaskStatus.Ready&&Time.realtimeSinceStartup<deadline)yield return null;
                Require(master.tasks.GetStatus(task.taskId)==TaskStatus.Ready,"legacy interaction still reaches Ready "+f.ID);
                expectedGold-=costs.Sum(c=>c.number);
                Require(!master.IsFacilityUnlocked(f.ID),"legacy interaction awaits reward");
                Click(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>().Single(b=>b.name=="TaskClick"));
                deadline=Time.realtimeSinceStartup+10;
                while(!master.IsFacilityUnlocked(f.ID)&&Time.realtimeSinceStartup<deadline)yield return null;
                Require(master.IsFacilityUnlocked(f.ID),"legacy explicit reward unlocks "+f.ID);
                expectedGold+=Config.Excel.taskConfig[task.taskId].Rewards.Sum(r=>r.Num);
            }
            Rpc.TaskInteract(request);Rpc.TaskInteract(request);yield return new WaitForSecondsRealtime(.1f);
            Require(Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"))==expectedGold,"duplicate interaction cannot debit or reward twice");
            var pos=npcs[f.ID].transform.position;
            Require(Vector3.Distance(pos,new Vector3(f.X,f.Y,f.Z))<.001f,"NPC uses configured station");
            Require(npcs[f.ID].transform.GetComponentsInChildren<Renderer>().All(r=>r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),"NPC inherits circular shadow policy");
            Rpc.TaskReceive(new ReqTaskReceive{taskId=task.taskId,sessionToken=login.sessionToken});yield return new WaitForSecondsRealtime(.1f);
            Require(Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"))==expectedGold,"duplicate reward does not pay twice");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-forge-smoke/complete-"+f.ID+".png"));
            yield return new WaitForEndOfFrame();
            SaveBuilding(npcs[f.ID].transform,"facility-"+f.ID);
            if(f.ID==5) SaveBuilding(ScenePart("HomeWorldGeometry/Buildings/forgebase_building-60002-39e3cc643c9f9b0e5f63").transform,"forge-complete");
            if(f.ID==5 || f.ID>=7)
            {
                var renderer=((MeshFilter)RepairView(display,f.ID).GetType().GetField("filter",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(RepairView(display,f.ID))).GetComponent<MeshRenderer>();
                Require(!renderer.bounds.Contains(npcs[f.ID].transform.position+Vector3.up),"facility NPC stands outside repaired model "+f.ID);
                var camera=UnityEngine.Object.FindObjectOfType<HomeCamera>().GetComponent<Camera>();
                var point=npcs[f.ID].transform.position+Vector3.up;
                var ray=new Ray(camera.transform.position,(point-camera.transform.position).normalized);
                Require(!renderer.bounds.IntersectRay(ray,out var distance)||distance>Vector3.Distance(camera.transform.position,point),"facility building does not hide NPC from home camera "+f.ID);
                var occluders=Physics.RaycastAll(ray,Vector3.Distance(camera.transform.position,point)-.2f)
                    .Where(hit=>hit.transform.root.name=="HomeWorldGeometry").Select(hit=>hit.transform.name).ToArray();
                Require(occluders.Length==0,"facility NPC visible through scene geometry "+f.ID+" blockers:"+string.Join(",",occluders));
            }
        }
        Require(master.tasks.GetCurrentTask()==null&&master.GetUnlockedFacilities().Count==Config.Excel.facilityConfig.Count,"configured seven-facility line completed");
        Require(query.Evaluate("IsFacilityUnlocked(5)",query.CreateContext()).AsBoolean(),"invasion condition opens after unlock line");
        var detached=master.GetUnlockedFacilities();detached.Clear();
        Require(master.GetUnlockedFacilities().Count==Config.Excel.facilityConfig.Count,"entity unlock snapshot is detached");
        logic.Pause();display.Pause();
        var animator=npcs[1].transform.GetComponentInChildren<Animator>();
        float normalized=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return new WaitForSecondsRealtime(.3f);
        Require(!animator.enabled&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime==normalized,"NPC animation freezes during pause");
        logic.Run();display.Run();yield return new WaitForSecondsRealtime(.2f);
        Require(animator.enabled&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime!=normalized,"NPC animation resumes");
        var checkpoint=world.CaptureWorld();db.SaveWorld(checkpoint);
        Require((long)sql.Scalar("SELECT count(*) FROM master_facilities")==Config.Excel.facilityConfig.Count,"world saves cannot overwrite permanent unlocks");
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
        Require(master.GetUnlockedFacilities().Count==Config.Excel.facilityConfig.Count&&master.GetResourceValue(70001)==expectedGold,"reopened SQL restores progress rewards and unlocks");
        Require(npcs.Count==Config.Excel.facilityConfig.Count&&npcs.Values.All(n=>n.transform.gameObject.activeSelf),"relogin restores all NPCs without duplicates");
        foreach(var f in Config.Excel.facilityConfig.Values.Where(f=>!string.IsNullOrEmpty(f.RepairModel)))Require(Flag(RepairView(display,f.ID),"isComplete")&&!Flag(RepairView(display,f.ID),"isRepairing"),"relogin instantly restores complete model");
        foreach(var path in Config.Excel.facilityConfig[5].RepairHidePaths) Require(!ScenePart(path).activeSelf,"saved forge hides damaged parts on relogin");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-forge-smoke/home-unlocked.png"));
        yield return null;
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+50;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        // The profile is the GUID-named isolated test profile created above, never the user's database.
        db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(server);
        sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(db);
        var readyFacility=Config.Excel.facilityConfig[5];
        var readyTask=Config.Excel.taskConfig[readyFacility.UnlockTask];
        sql.Execute("UPDATE master_tasks SET progress=?,claimed=0 WHERE task_id=?",readyTask.Target,readyTask.ID);
        sql.Execute("DELETE FROM master_facilities WHERE facility_id=?",readyFacility.ID);
        sql.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
        long readyGold=Convert.ToInt64(sql.Scalar("SELECT number FROM master_resources WHERE prop_id=70001"));
        server.Dispose();server=new LocalServer(profile,Application.version);
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));
        yield return new WaitForSecondsRealtime(1);ClickLogin();
        deadline=Time.realtimeSinceStartup+120;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        world=GetWorld(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        display=(HomeDisplayWorld)world.displayWorld;
        master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(master.tasks.GetStatus(readyTask.ID)==TaskStatus.Ready,"legacy forge ready state restored");
        Require(!master.IsFacilityUnlocked(readyFacility.ID),"legacy forge ready record is not prematurely unlocked");
        Click(UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>().Single(b=>b.name=="TaskClick"));
        deadline=Time.realtimeSinceStartup+10;
        while(!master.IsFacilityUnlocked(readyFacility.ID)&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(master.IsFacilityUnlocked(readyFacility.ID),"legacy ready reward unlocks repaired facility");
        long readyReward=readyTask.Rewards.Where(r=>r.Id==70001).Sum(r=>r.Num);
        Require(master.GetResourceValue(70001)==readyGold+readyReward,"legacy ready claim rewards once without charging costs again");
        var interrupted=RepairView(display,readyFacility.ID);
        Require(Flag(interrupted,"isRepairing"),"exit fixture starts inside repair effect");
        var interruptedEffect=(GameObject)interrupted.GetType().GetField("effect",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(interrupted);
        var interruptedNpcs=(System.Collections.Generic.Dictionary<int,ActorShape>)typeof(HomeDisplayWorld).GetField("facilityNpcs",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(display);
        var interruptedViews=interruptedNpcs.Values.Select(v=>v.transform).ToArray();
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+60;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return null;
        Require(!interruptedEffect&&interruptedViews.All(v=>!v),"exit during repair destroys effect and NPC resources");
        Require(!UnityEngine.Object.FindObjectsOfType<Button>().Any(b=>b.name=="RepairButton"),"exit removes repair widget");
        server.Dispose();server=new LocalServer(profile,Application.version);
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));
        yield return new WaitForSecondsRealtime(1);ClickLogin();
        deadline=Time.realtimeSinceStartup+120;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        world=GetWorld(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        display=(HomeDisplayWorld)world.displayWorld;
        master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var resumed=RepairView(display,readyFacility.ID);
        Require(Flag(resumed,"isComplete")&&!Flag(resumed,"isRepairing"),"relogin after interrupted effect restores final model directly");
        Require(master.GetResourceValue(70001)==readyGold+readyReward,"relogin does not repeat reward or cost");
        Require(master.tasks.GetStatus(readyTask.ID)==TaskStatus.Claimed,"legacy claim remains committed after database reopen");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline=Time.realtimeSinceStartup+60;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        server.Dispose();
        File.AppendAllText(Output,"PASS ALL\n");
    }
    static GameObject ScenePart(string path)
    {
        var names=path.Split(new[]{'/'},2);
        var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        return scene.GetRootGameObjects().Single(root=>root.name==names[0]).transform.Find(names[1]).gameObject;
    }
    static Button RepairButton()
    {
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        return hud?hud.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name=="RepairButton"&&b.interactable):null;
    }
    static object RepairView(HomeDisplayWorld display,int id)
    {
        var values=(System.Collections.IDictionary)typeof(HomeDisplayWorld).GetField("facilityRepairs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(display);
        return values[id];
    }
    static bool Flag(object value,string name){return (bool)value.GetType().GetProperty(name).GetValue(value);}
    static Material[] Materials(Transform view)=>view.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
    static HomeWorld GetWorld(HomeSystem system) => (HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(system);
    static void SaveBuilding(Transform model,string name)
    {
        SaveCloseup(model,"../runs/20261211-forge-smoke/"+name+".png");
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        var bounds=target.GetComponent<MeshRenderer>() ? target.GetComponent<MeshRenderer>().bounds : target.GetComponentsInChildren<Renderer>().First().bounds;
        foreach(var renderer in target.GetComponentsInChildren<SkinnedMeshRenderer>()) bounds.Encapsulate(renderer.bounds);
        camera.transform.position=bounds.center+new Vector3(-1.2f,1.5f,-1.8f).normalized*Mathf.Max(3f,bounds.size.magnitude*1.8f);
        camera.transform.LookAt(bounds.center);
        camera.fieldOfView=38;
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



















