using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Sql;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class NpcArrivalProbe
{
    const string output="../runs/20261211-npc-arrival/";
    static LocalServer server;
    static NpcArrivalProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/NpcArrivalProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/NpcArrivalProbe.request").Trim();File.Delete("Library/NpcArrivalProbe.request");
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
        var npcs=(System.Collections.Generic.Dictionary<int,Oathx.Battle.Render.ActorShape>)typeof(HomeDisplayWorld).GetField("facilityNpcs",flags).GetValue(display);
        var arrivals=(System.Collections.Generic.List<NpcArrivalView>)typeof(HomeDisplayWorld).GetField("npcArrivals",flags).GetValue(display);
        var npc=npcs[1].transform.gameObject;
        Require(!npc.activeSelf && arrivals.Count==0,"locked NPC hidden without arrival");
        display.Pause();world.virtualWorld.Pause();
        var camera=(Camera)typeof(HomeDisplayWorld).GetField("npcCamera",flags).GetValue(display);
        camera.GetComponent<HomeCamera>().enabled=false;
        camera.transform.position=npc.transform.position+Vector3.up-camera.transform.forward*35f;
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        ((System.Collections.Generic.HashSet<int>)typeof(MasterEntity).GetField("unlockedFacilities",flags).GetValue(master)).Add(1);
        display.RefreshFacilities(true);
        typeof(HomeDisplayWorld).GetMethod("UpdateFacilityRepairs",flags).Invoke(display,new object[]{Config.Excel.facilityConfig[1].RepairDuration+0.01f});
        Require(arrivals.Count==1 && !npc.activeSelf,"construction completion starts effect before NPC");
        display.RefreshFacilities(true);
        Require(arrivals.Count==1 && !npc.activeSelf,"refresh does not duplicate or reveal early");
        var arrival=arrivals[0];arrival.SetPaused(true);
        foreach(var ps in arrival.GetComponentsInChildren<ParticleSystem>())ps.Simulate(0.001f,false,true);
        display.Update(0.3f,0f);
        Require(!npc.activeSelf,"paused display does not reveal NPC");
        GameObject.Find("HomeNavigationGrid").SetActive(false);
        npcs[1].EnableAnimator(true);
        var advance=typeof(HomeDisplayWorld).GetMethod("UpdateNpcArrivals",flags);
        for(int frame=0;frame<30;frame++)
        {
            if(arrivals.Count>0)
                foreach(var ps in arrivals[0].GetComponentsInChildren<ParticleSystem>())ps.Simulate(1f/30f,false,false);
            advance.Invoke(display,new object[]{1f/30f});
            yield return null;
            if(frame==2)Require(!npc.activeSelf,"NPC hidden at 0.1 seconds");
            if(frame==7)Require(npc.activeSelf,"NPC visible after 0.2 seconds");
            Capture(camera,frame);
        }
        Require(arrivals.Count==0 && npc.activeSelf,"effect cleans up and leaves NPC visible");
        sql.Execute("INSERT OR IGNORE INTO master_facilities VALUES(?)",1);
        sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id=?",Config.Excel.facilityConfig[1].UnlockTask);
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while((hud||!UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(!arrival,"world shutdown removes arrival object");
        Login();deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        Require(GameObject.Find("FacilityNpc_1") && UnityEngine.Object.FindObjectsOfType<NpcArrivalView>().Length==0,"relogin shows unlocked NPC without replay");
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;while(hud&&Time.realtimeSinceStartup<deadline)yield return null;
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
