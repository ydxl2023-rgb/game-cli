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
public static class MineProbe
{
    const string output="../runs/20261214-forge-grid/";
    static LocalServer server;
    static MineProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/MineProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/MineProbe.request").Trim();File.Delete("Library/MineProbe.request");
        if(action=="home")
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Home.unity");
            return;
        }
        if(action=="setup")
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
            AssetDatabase.Refresh();
            return;
        }
        XCoroutine.Run(Guard(Verify()));
    }
    static IEnumerator Guard(IEnumerator routine)
    {
        while(true){bool more;try{more=routine.MoveNext();}catch(Exception e){File.AppendAllText(output+"result.txt","FAIL "+e);Debug.LogException(e);yield break;}if(!more)yield break;yield return routine.Current;}
    }
    static void Require(bool value,string text){if(!value)throw new Exception(text);File.AppendAllText(output+"result.txt","PASS "+text+"\n");}
    static void Login()
    {
        var button=UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentsInChildren<Button>().Single(b=>b.name=="Enter");
        ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator Verify()
    {
        Directory.CreateDirectory(output);
        Application.runInBackground=true;Rpg3xIntegration.SetGameView();File.WriteAllText(output+"result.txt","RUNNING\n");File.WriteAllText(output+"progress.txt","");
        float deadline=Time.realtimeSinceStartup+40;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        var profile=Path.GetFullPath(output+"profile-"+Guid.NewGuid().ToString("N"));
        server=new LocalServer(profile,Application.version);
        var db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(server);
        var factory=(Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),typeof(LocalServer).GetMethod("CreateInitialMaster",BindingFlags.Static|BindingFlags.NonPublic));
        db.Login(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId,1,factory);
        var sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(db);
        sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id NOT IN (62005,62008,59017,62006,62007)");
        sql.Execute("INSERT OR REPLACE INTO master_resources VALUES(70001,50)");
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic=(HomeVirtualWorld)world.virtualWorld;
        world.failed += error => File.AppendAllText(output+"result.txt","WORLD FAILURE "+error+"\n");
        var nav=(PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",flags).GetValue(logic);
        var debris=((HomeDisplayWorld)world.displayWorld).repairObstacles[5];
        Require(!logic.IsFacilityUnlocked(5) && debris.Length>0 && debris.All(cell=>nav.IsBlocked(cell)),"temporary blockers "+debris.Length);
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var facility=Config.Excel.facilityConfig[9];
        var site=UnityEngine.Object.FindObjectOfType<HomeMineView>();
        var gate=site.transform.Find("GoldMine/Barricade");
        Require(!logic.miner.recruited && gate.gameObject.activeSelf,"sealed on old save");
        Require(db.InteractTask(new ReqTaskInteract{taskId=59017,facilityId=9,xRaw=f64.FromFloat(facility.X).Raw,zRaw=f64.FromFloat(facility.Z).Raw,durationRaw=f64.FromInt(3).Raw})==null,"no early hire");
        Require(db.InteractTask(new ReqTaskInteract{taskId=62008,facilityId=9,durationRaw=f64.FromInt(3).Raw})==null,"no remote unlock");
        foreach(int id in new[]{62005,62008,59017})
        {
            Require(master.tasks.GetCurrentTask()?.taskId==id,"current "+id);
            XPluginUtility.FireEvent(new TaskActionRequested());
            deadline=Time.realtimeSinceStartup+45;
            while(!GameObject.Find("FacilityRepairWidget") && Time.realtimeSinceStartup<deadline)
            {
                if(Time.frameCount%120==0)File.AppendAllText(output+"progress.txt","hero "+logic.position.X.Float+" "+logic.position.Z.Float+"\n");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.4f);
            var button=GameObject.Find("FacilityRepairWidget").GetComponentInChildren<Button>();
            Require(button.interactable,"arrived "+button.GetComponentInChildren<Text>().text);
            ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
            deadline=Time.realtimeSinceStartup+12;
            while(master.tasks.GetCurrentTask()?.taskId==id && Time.realtimeSinceStartup<deadline)yield return null;
            Require((long)sql.Scalar("SELECT claimed FROM master_tasks WHERE task_id=?",id)==1,"claimed "+id);
            if(id==62005)
            {
                yield return new WaitForSecondsRealtime(3.5f);
                Require(debris.All(cell=>!nav.IsBlocked(cell)), "repaired cells released");
                Require(nav.IsBlocked(F64Vector3D.FromFloat(5.5f,0,22.5f)), "furnace remains blocked");
                continue;
            }

            Require(!gate.gameObject.activeSelf && master.IsFacilityUnlocked(9),"open");
            Require(logic.miner.recruited==(id==59017),"recruitment gated");
        }
        yield return new WaitForSecondsRealtime(0.6f);
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        Login();
        while(!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        yield return new WaitForSecondsRealtime(1);
        world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        logic=(HomeVirtualWorld)world.virtualWorld;
        Require(logic.miner.recruited && logic.IsFacilityUnlocked(9),"relogin");
        var mine=UnityEngine.Object.FindObjectOfType<HomeMineView>();
        nav=(PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",flags).GetValue(logic);
        Require(debris.All(cell=>!nav.IsBlocked(cell)), "relogin keeps path open");
        Require(nav.TryFindPath(mine.minePoint,mine.forgePoint,out var trip) && trip.points.Count<=8,"short delivery");
        var bin=mine.transform.Find("ForgeOreBin").GetComponent<MeshRenderer>().bounds;
        var forge=GameObject.Find(Config.Excel.facilityConfig[5].ScenePath).GetComponent<MeshRenderer>().bounds;
        Require(!bin.Intersects(forge),"repaired forge clearance");
        var worker=mine.transform.Find("GoldWorker");
        var animator=worker.GetComponentInChildren<Animator>(true);
        var cargo=worker.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="GoldCargo");
        var previous=HomeWorker.Phase.Hidden;
        var start=Time.realtimeSinceStartup;
        var light=new GameObject("ValidationSun").AddComponent<Light>();
        light.type=LightType.Directional;
        light.intensity=0.8f;
        light.transform.rotation=Quaternion.Euler(56,15,0);
        var sun=RenderSettings.sun;
        RenderSettings.sun=light;
        float capture=0;
        float nextLog=0;
        while(logic.miner.deliveries<2 && Time.realtimeSinceStartup<start+80)
        {
            var phase=logic.miner.phase;
            if(phase!=previous || Time.realtimeSinceStartup>nextLog)
            {
                File.AppendAllText(output+"progress.txt",phase+" "+worker.position+" "+cargo.gameObject.activeSelf+" "+logic.miner.deliveries+" "+animator.GetCurrentAnimatorStateInfo(0).normalizedTime+"\n");
                nextLog=Time.realtimeSinceStartup+2;
                if(previous!=phase)
                    capture=Time.realtimeSinceStartup+(phase==HomeWorker.Phase.Unload ? 0.86f:0.35f);
                previous=phase;
            }
            if(capture>0 && Time.realtimeSinceStartup>=capture && logic.miner.deliveries==0)
            {
                capture=0;
                var camera=new GameObject("Preview").AddComponent<Camera>();
                camera.enabled=false;
                camera.orthographic=true;
                camera.orthographicSize=phase==HomeWorker.Phase.Carry ? 4.5f:7.5f;
                camera.transform.rotation=Quaternion.Euler(32,-135,0);
                var center=phase==HomeWorker.Phase.Mining ? new Vector3(11.5f,1,20.5f):worker.position+Vector3.up*0.9f;
                camera.transform.position=center-camera.transform.forward*35;
                var rt=RenderTexture.GetTemporary(720,540,24);
                camera.targetTexture=rt;
                camera.Render();
                var prev=RenderTexture.active;
                RenderTexture.active=rt;
                var image=new Texture2D(720,540,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,720,540),0,0);
                File.WriteAllBytes(output+"Home"+phase+".png",image.EncodeToPNG());
                RenderTexture.active=prev;
                camera.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(camera.gameObject);
            }
            yield return null;
        }
        RenderSettings.sun=sun;
        UnityEngine.Object.Destroy(light.gameObject);
        Require(logic.miner.deliveries>=2,"two deliveries");
        Require(mine.transform.Find("ForgeOreBin/Load1").gameObject.activeSelf,"second load visible");
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        server.Dispose();Require(true,"ALL");
    }
}

