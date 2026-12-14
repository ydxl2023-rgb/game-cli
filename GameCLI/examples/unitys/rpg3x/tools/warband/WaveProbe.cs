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
public static class WaveProbe
{
    const string output="../runs/20261214-warband-wave/";
    static LocalServer server;
    static WaveProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/WaveProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/WaveProbe.request").Trim();File.Delete("Library/WaveProbe.request");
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
        server=new LocalServer(profile,Application.version);
        var db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(server);
        var factory=(Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),typeof(LocalServer).GetMethod("CreateInitialMaster",BindingFlags.Static|BindingFlags.NonPublic));
        db.Login(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId,1,factory);
        var sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(db);
        sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id BETWEEN 59001 AND 59004 OR task_id=62005");
        sql.Execute("INSERT OR IGNORE INTO master_facilities VALUES(5)");
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic=(HomeVirtualWorld)world.virtualWorld;
        world.failed += error => File.AppendAllText(output+"result.txt","WORLD FAILURE "+error+"\n");
        Require(logic.IsFacilityUnlocked(5),"forge unlocked in isolated profile");
        deadline=Time.realtimeSinceStartup+24;
        while(logic.CaptureWorld().monsters.Count==0&&Time.realtimeSinceStartup<deadline)yield return null;
        var wave=logic.CaptureWorld().monsters;
        Require(wave.Count==3,"scheduled wave "+world.displayWorld.worldTime.totalMinutes);
        int hits=0;
        foreach(var m in wave)
        {
            Require(Config.Excel.worldSpawnConfig[2].CharacterIds.Contains(m.characterId),"new monster "+m.characterId);
            var actor=logic.FindActor(m.actorId);
            actor.skillEvent+=(execution,e)=>{if(e.kind==SkillEventKind.Hit)hits++;};
        }
        yield return new WaitForSecondsRealtime(1);
        foreach(var m in wave)
        {
            Require(world.displayWorld.TryGetView(m.actorId,out var view)&&view.GetComponent<Oathx.Avatar.XAvatarActor>().cid==m.characterId,"model "+m.characterId);
        }
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        Login();
        while(!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        yield return new WaitForSecondsRealtime(1);
        world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        logic=(HomeVirtualWorld)world.virtualWorld;
        Require(wave.Select(m=>m.characterId).SequenceEqual(logic.CaptureWorld().monsters.Select(m=>m.characterId)),"relogin same wave");
        foreach(var m in wave)
            logic.FindActor(m.actorId).skillEvent+=(execution,e)=>{if(e.kind==SkillEventKind.Hit)hits++;};
        deadline=Time.realtimeSinceStartup+42;
        while(hits==0&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(hits>0,"reached combat and generated hit");
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud||!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        server.Dispose();Require(true,"ALL");
    }
}
