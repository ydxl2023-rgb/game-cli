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
public static class RescueProductionProbe
{
    const string output="../runs/20261214-rescue-production/";
    static LocalServer server;
    static RescueProductionProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/RescueProductionProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/RescueProductionProbe.request").Trim();File.Delete("Library/RescueProductionProbe.request");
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
        Application.runInBackground=true;Rpg3xIntegration.SetGameView();File.WriteAllText(output+"result.txt","RUNNING\n");File.WriteAllText(output+"progress.txt","");
        float deadline=Time.realtimeSinceStartup+40;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        var profile=Path.GetFullPath(output+"profile-"+Guid.NewGuid().ToString("N"));server=new LocalServer(profile,Application.version);
        var db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(server);
        var factory=(Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),typeof(LocalServer).GetMethod("CreateInitialMaster",BindingFlags.Static|BindingFlags.NonPublic));
        db.Login(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId,1,factory);
        var sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(db);
        sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id BETWEEN 59001 AND 59004");
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic=(HomeVirtualWorld)world.virtualWorld;
        world.failed += error => File.AppendAllText(output+"result.txt","WORLD FAILURE "+error+"\n");
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var main=master.GetHero(master.mainHeroId);
        int heroCount=master.GetHeros().Length;
        var order=new[]{59005,59006,62002,62003,59007,59008,59009,62004};
        for(int index=0;index<order.Length-1;index++)
        {
            int id=order[index];
            Require(master.tasks.GetCurrentTask()?.taskId==id,"current task "+id);
            var parameters=TaskParameters.Read(id);
            var facility=Config.Excel.facilityConfig[parameters.facilityId];
            var near=typeof(HomeWorld).GetMethod("IsNearFacility",flags);
            XPluginUtility.FireEvent(new TaskActionRequested());
            deadline=Time.realtimeSinceStartup+35;
            while(!(bool)near.Invoke(world,new object[]{facility})&&Time.realtimeSinceStartup<deadline)yield return null;
            Require((bool)near.Invoke(world,new object[]{facility}),"navigation "+id);
            yield return new WaitForSecondsRealtime(0.5f);
            var button=GameObject.Find("FacilityRepairWidget").GetComponentInChildren<Button>();
            Require(button.interactable,"button "+button.GetComponentInChildren<Text>().text);
            if(id==59005)
            {
                var patient=GameObject.Find("RescueHero_2");
                Require(patient && GameObject.Find("RescueDebris"),"patient and fallen beams visible");
                var player=(Transform)typeof(HomeWorld).GetField("actorView",flags).GetValue(world);
                Require(Vector3.Distance(patient.transform.position,player.position)>1.15f,"separated patient "+patient.transform.position+" and player "+player.position);
                Capture(UnityEngine.Object.FindObjectOfType<HomeCamera>().GetComponent<Camera>(),0);
                button.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.6f);
                Require((int)typeof(HomeWorld).GetField("activeTaskId",flags).GetValue(world)==id,"clearing started");
                Require(world.RequestMove(new Vector3(-23.5f,0,14.5f)),"walk away");
                yield return new WaitForSecondsRealtime(0.3f);
                Require((int)typeof(HomeWorld).GetField("activeTaskId",flags).GetValue(world)==0,"moving cancels work");
                Require(master.tasks.GetCurrentTask().taskId==id,"canceled work retains objective");
                world.GuideTask(id);
                yield return new WaitForSecondsRealtime(1);
            }
            if(id==59005||id==59008)
            {
                Require(db.InteractTask(new ReqTaskInteract{taskId=id,facilityId=facility.ID,xRaw=logic.position.X.Raw,zRaw=logic.position.Z.Raw,durationRaw=0})==null,"reject early completion "+id);
            }
            var initialGold=master.GetResourceValue(70001);
            var initialFlower=master.GetResourceValue(77001);
            var initialPotion=master.GetResourceValue(77101);
            button.onClick.Invoke();
            button.onClick.Invoke();
            if(id==59005 || id==59008)
            {
                yield return new WaitForSecondsRealtime(1);
                Require(master.tasks.GetCurrentTask().taskId==id,"no early completion "+id);
            }
            deadline=Time.realtimeSinceStartup+12;
            while(master.tasks.GetCurrentTask()?.taskId==id&&Time.realtimeSinceStartup<deadline)yield return null;
            Require(master.tasks.GetCurrentTask()?.taskId==order[index+1],"advance once "+id);
            Require((long)sql.Scalar("SELECT claimed FROM master_tasks WHERE task_id=?",id)==1,"committed "+id);
            var replay=new ReqTaskInteract
            {
                taskId=id,facilityId=parameters.facilityId,xRaw=logic.position.X.Raw,zRaw=logic.position.Z.Raw,
                durationRaw=f64.FromInt(parameters.clearSeconds+parameters.duration).Raw
            };
            var revision=(long)sql.Scalar("SELECT revision FROM master_player WHERE pid=1");
            Require(db.InteractTask(replay)!=null && revision==(long)sql.Scalar("SELECT revision FROM master_player WHERE pid=1"),"idempotent replay "+id);
            if(id==59005)
            {
                Require(!GameObject.Find("RescueDebris") && GameObject.Find("RescueHero_2"),"debris cleared and recruit visible");
                yield return new WaitForSecondsRealtime(0.5f);
                Capture(UnityEngine.Object.FindObjectOfType<HomeCamera>().GetComponent<Camera>(),1);
            }
            if(id==59006)
            {
                Require(master.GetHeros().Length==heroCount+1 && master.GetRecruitedHero(59006).injured,"one injured recruit");
                Require(ReferenceEquals(main,master.GetHero(master.mainHeroId)),"master unchanged");
            }
            if(id==59007)Require(master.GetResourceValue(77001)>initialFlower&&master.GetResourceValue(70001)<initialGold,"purchase consumes coins and grants herb");
            if(id==59008)Require(master.GetResourceValue(77001)<initialFlower&&master.GetResourceValue(77101)>initialPotion,"recipe consumes herbs and produces potion");
            if(id==59009)Require(master.GetResourceValue(77101)<initialPotion && !master.GetRecruitedHero(59006).injured,"treatment consumes potion and heals recruit");
            if(id==62002||id==62003)yield return new WaitForSecondsRealtime(3.5f);
        }
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        Login();
        while(!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        yield return new WaitForSecondsRealtime(1);
        master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(master.GetHeros().Length==heroCount+1&&!master.GetRecruitedHero(59006).injured&&master.tasks.GetCurrentTask().taskId==62004,"relogin restores hero and task");
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        server.Dispose();Require(true,"ALL");
    }
    static void Capture(Camera camera,int frame)
    {
        var target=new RenderTexture(600,900,24);camera.targetTexture=target;camera.Render();RenderTexture.active=target;
        var image=new Texture2D(600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,600,900),0,0);image.Apply();
        File.WriteAllBytes(output+"frame-"+frame.ToString("D2")+".png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;target.Release();
        UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(image);
    }
}

