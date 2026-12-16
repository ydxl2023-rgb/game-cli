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
public static class ExpeditionProbe
{
    const string output="../runs/20261214-expedition/";
    static LocalServer server;
    static ExpeditionProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/ExpeditionProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/ExpeditionProbe.request").Trim();File.Delete("Library/ExpeditionProbe.request");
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
        var profile=Path.GetFullPath(output+"profile-"+Guid.NewGuid().ToString("N"));
        {
            Directory.CreateDirectory(profile);
            File.Copy(output+"../20261214-home-supply/combat-seed.sqlite3",Path.Combine(profile,"home.homeentity.hero.sqlite3"));
        }
        server=new LocalServer(profile,Application.version);
        var db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(server);
        var factory=(Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),typeof(LocalServer).GetMethod("CreateInitialMaster",BindingFlags.Static|BindingFlags.NonPublic));
        db.Login(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId,1,factory);
        var sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(db);
        sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id BETWEEN 59001 AND 59004");
        if ((long)sql.Scalar("SELECT claimed FROM master_tasks WHERE task_id=59019")==0)
        {
            var hospital=Config.Excel.facilityConfig[TaskParameters.Read(59019).facilityId];
            Require(db.InteractTask(new ReqTaskInteract{taskId=59019,facilityId=hospital.ID,
                xRaw=f64.FromFloat(hospital.X).Raw,zRaw=f64.FromFloat(hospital.Z).Raw})!=null,"recruit priest in prior save");
        }
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic=(HomeVirtualWorld)world.virtualWorld;
        world.failed += error => File.AppendAllText(output+"result.txt","WORLD FAILURE "+error+"\n");
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(master.tasks.GetCurrentTask().taskId==59016,"existing save receives expedition");
        var gold=master.GetResourceValue(70001);
        var stock=master.GetResourceValue(77111);
        XPluginUtility.FireEvent(new TaskActionRequested());
        deadline=Time.realtimeSinceStartup+50;
        while(!GameObject.Find("FacilityRepairWidget")&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(0.6f);
        Require(GameObject.Find("FacilityRepairWidget"),"prompt at "+logic.position.X.Float+","+logic.position.Z.Float);
        var prompt=GameObject.Find("FacilityRepairWidget").GetComponentInChildren<Button>();
        Require(prompt.interactable,"navigation to gryphon "+prompt.GetComponentInChildren<Text>().text);
        var start=logic.position;
        int[] heroes=new[]{59006,59014,59015,59019}.Select(id=>master.GetRecruitedHero(id).heroId).ToArray();
        var request=new ReqTaskInteract{taskId=59016,facilityId=4,xRaw=start.X.Raw,zRaw=start.Z.Raw,heroIds=heroes};
        Require(db.InteractTask(request)==null,"reject unfinished wave");
        request.defeatedCount=Config.Excel.worldSpawnConfig[1].Count;
        request.heroIds=new[]{heroes[0],heroes[0],heroes[2],heroes[3]};
        Require(db.InteractTask(request)==null,"reject duplicate hero");
        request.heroIds=heroes.Skip(1).ToArray();
        Require(db.InteractTask(request)==null,"reject incomplete team");
        request.heroIds=heroes;
        for(int trial=0;trial<3;trial++)
        {
            if(!prompt.isActiveAndEnabled)
            {
                world.GuideTask(59016);
                yield return new WaitForSecondsRealtime(1);
            }
            Require(prompt.isActiveAndEnabled && prompt.interactable,"usable button "+trial+" at "+logic.position.X.Float+","+logic.position.Z.Float);
            prompt.onClick.Invoke();
            yield return null;
            var launch=GameObject.Find("Depart").GetComponentInChildren<Button>();
            var remove=GameObject.Find("Companion_"+heroes[0]).GetComponentInChildren<Button>();
            remove.onClick.Invoke();
            Require(!launch.interactable,"incomplete formation disabled");
            remove.onClick.Invoke();
            Require(launch.interactable,"full party");
            if(trial==0)ScreenCapture.CaptureScreenshot(output+"formation.png");
            yield return new WaitForSecondsRealtime(0.25f);
            launch.onClick.Invoke();
            yield return null;
            Require(logic.expeditionRemaining==request.defeatedCount,"spawn encounter "+trial);
            Require(F64Vector3D.Distance(start,logic.position)>f64.FromInt(5),"transport to outskirts");
            var field=logic.position;
            foreach(int heroId in heroes)
            {
                Require(logic.TryGetDefender(heroId,out var guard),"living companion "+heroId);
                var distance=F64Vector3D.Distance(field,logic.GetActorPosition(guard.actorId));
                Require(distance<f64.FromInt(8),"party placement "+heroId);
            }
            if(trial==0)
                GameObject.Find("Retreat").GetComponentInChildren<Button>().onClick.Invoke();
            if(trial==1)
                logic.actor.SetPropertyBaseValue((int)UnitProperty.Hp,f64.Zero);
            if(trial==2)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                ScreenCapture.CaptureScreenshot(output+"encounter.png");
            }
            deadline=Time.realtimeSinceStartup+45;
            while(GameObject.Find("Retreat")&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            Require(!GameObject.Find("Retreat")&&F64Vector3D.Distance(start,logic.position)<f64.FromInt(4),"return "+trial);
            if(trial<2)Require(master.tasks.GetCurrentTask().taskId==59016&&master.GetResourceValue(70001)==gold,"no reward on retreat or defeat");
        }
        Require(master.tasks.GetCurrentTask().taskId==62005&&master.GetResourceValue(70001)==gold+10,"win and unlock next objective");
        Require(master.GetResourceValue(77111)==stock,"no second supply cost");
        var rev=master.revision;
        Require(db.InteractTask(request)!=null&&(long)sql.Scalar("SELECT revision FROM master_player WHERE pid=1")==rev,"no double reward");
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        Login();
        while(!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(master.tasks.GetCurrentTask().taskId==62005&&master.GetResourceValue(70001)==gold+10,"persistent reward");
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        server.Dispose();Require(true,"ALL");
    }
}
