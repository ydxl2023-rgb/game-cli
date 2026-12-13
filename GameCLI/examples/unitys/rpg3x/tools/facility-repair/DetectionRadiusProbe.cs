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
public static class DetectionRadiusProbe
{
    const string output="../runs/20261211-detection-radius/";
    static LocalServer server;
    static DetectionRadiusProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/DetectionRadiusProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/DetectionRadiusProbe.request").Trim();File.Delete("Library/DetectionRadiusProbe.request");
        if(action=="setup")
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
            foreach(var name in new[]{"Facility","Const","Language"})AssetDatabase.ImportAsset("Assets/Data/Jsons/Excels/"+name+"Config.bytes",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(o=>o.scene.IsValid() && o.name=="FacilityNpcName" && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(o)=="Assets/Data/Widgets/FacilityNpcName/FacilityNpcName.prefab").ToArray())UnityEngine.Object.DestroyImmediate(go);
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
        Application.runInBackground=true;Rpg3xIntegration.SetGameView();File.WriteAllText(output+"result.txt","RUNNING\n");
        float deadline=Time.realtimeSinceStartup+40;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        var profile=Path.GetFullPath(output+"profile-"+Guid.NewGuid().ToString("N"));server=new LocalServer(profile,Application.version);
        var db=(DataBaseService)typeof(LocalServer).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(server);
        var factory=(Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),typeof(LocalServer).GetMethod("CreateInitialMaster",BindingFlags.Static|BindingFlags.NonPublic));
        db.Login(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId,1,factory);
        var sql=(ISqlDatabase)typeof(DataBaseService).GetField("database",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(db);
        foreach(var f in Config.Excel.facilityConfig.Values.Where(f=>f.ID!=1))
        {
            sql.Execute("INSERT OR IGNORE INTO master_facilities VALUES(?)",f.ID);
            if(f.UnlockTask!=0)sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id=?",f.UnlockTask);
        }
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var display=(HomeDisplayWorld)world.displayWorld;
        var logic=(HomeVirtualWorld)world.virtualWorld;
        logic.Pause();display.Pause();
        var setting=(HomeVirtualWorldConfigure)typeof(VirtualWorld).GetProperty("configure",flags).GetValue(logic);
        Require(setting.detectionRadius==f64.FromInt(8),"hero AI detection radius loaded");
        Require(setting.spawnGroups.SelectMany(g=>g.candidates).All(c=>c.detectionRadius==f64.FromInt(8)),"monster AI detection radii loaded");
        var ids=new[]{10001,10002,10003,10004,10005,21001,22001,23001,24001,25001};
        Require(ids.All(id=>WorldEventConfiguration.GetAI(id).ID==id),"each hero and monster has independent AI binding");
        var group=setting.spawnGroups.Single(g=>g.id==1);group.points=new[]{new F64Vector3D(f64.FromInt(30),f64.Zero,f64.FromInt(15))};
        var nav=(PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",flags).GetValue(logic);
        nav.TryGetAgentState(setting.actorId,out var initial);
        var hero=logic.FindActor(setting.actorId);int casts=0;hero.skillStarted+=e=>casts++;
        logic.Run();Require(logic.SpawnGroup(1),"perimeter wave spawned");logic.Update(logic.deltaTime);logic.Pause();
        var monsters=logic.CaptureWorld().monsters;
        foreach(var monster in monsters)logic.FindActor(monster.actorId).SetInput(new AIMaster(logic.FindActor(monster.actorId)));
        logic.Run();for(int i=0;i<90;i++)logic.Update(logic.deltaTime);logic.Pause();
        nav.TryGetAgentState(setting.actorId,out var after);
        Require(after.position==initial.position && casts==0,"hero does not move or cast at distant newly spawned monsters");
        var target=logic.FindActor(monsters[0].actorId);
        var setPosition=typeof(VirtualWorld).GetMethod("SetActorPosition",flags);
        var check=typeof(HomeVirtualWorld).GetMethod("IsWithinDetection",flags);
        var controlType=typeof(HomeVirtualWorld).GetNestedType("MonsterControl",BindingFlags.NonPublic);
        var control=Activator.CreateInstance(controlType,BindingFlags.Instance|BindingFlags.Public,null,new object[]{logic,hero,null},null);
        var select=controlType.GetMethod("Select");var chase=controlType.GetMethod("Chase");
        setPosition.Invoke(logic,new object[]{target.actorId,initial.position+new F64Vector3D(f64.FromInt(8),f64.Zero,f64.Zero)});
        Require((bool)check.Invoke(logic,new object[]{hero,target}),"exact radius boundary is included");
        Require((bool)select.Invoke(control,null),"hero acquires a target inside radius");
        setPosition.Invoke(logic,new object[]{target.actorId,initial.position+new F64Vector3D(f64.FromInt(9),f64.Zero,f64.Zero)});
        Require(!(bool)check.Invoke(logic,new object[]{hero,target}),"outside radius is excluded");
        Require((Oathx.Behavior.BehaviorStatus)chase.Invoke(control,new object[]{logic.deltaTime})==Oathx.Behavior.BehaviorStatus.Failure,"pursuit fails when selected target leaves radius");
        Require(!(bool)select.Invoke(control,null),"no reacquisition outside radius");
        setting.detectionRadius=f64.FromInt(12);
        Require((bool)select.Invoke(control,null),"independent hero radius change takes effect");
        var controls=(System.Collections.IDictionary)typeof(HomeVirtualWorld).GetField("monsterControls",flags).GetValue(logic);
        var monsterControl=controls[target.actorId];var candidate=(WorldSpawnCandidate)controlType.GetField("candidate").GetValue(monsterControl);
        candidate.detectionRadius=f64.FromInt(5);
        Require(!(bool)check.Invoke(logic,new object[]{target,hero}),"monster uses its own radius instead of hero radius");
        candidate.detectionRadius=f64.FromInt(10);
        Require((bool)check.Invoke(logic,new object[]{target,hero}),"monster radius can be configured independently");
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while((hud||!UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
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
