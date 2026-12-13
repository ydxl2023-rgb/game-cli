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
public static class MonsterArrivalProbe
{
    const string output="../runs/20261211-monster-arrival/";
    static LocalServer server;
    static MonsterArrivalProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/MonsterArrivalProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/MonsterArrivalProbe.request").Trim();File.Delete("Library/MonsterArrivalProbe.request");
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
        var group=setting.spawnGroups.Single(g=>g.id==1);
        var original=group.points;
        var nav=(PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",flags).GetValue(logic);
        var reserve=typeof(HomeVirtualWorld).GetMethod("TryReserveMonsterSpawn",flags);
        var hero=setting.actorId;
        var heroPoint=logic.CaptureWorld();
        var masterShape=display.TryGetView(hero,out var heroView);
        var goal=new F64Vector3D(f64.FromFloat(heroView.position.x),f64.Zero,f64.FromFloat(heroView.position.z));
        File.WriteAllText(output+"building-bounds.json",Newtonsoft.Json.JsonConvert.SerializeObject(display.buildings.Select(b=>new {b.buildingId,minX=b.min.X.Float,minZ=b.min.Z.Float,maxX=b.max.X.Float,maxZ=b.max.Z.Float}),Newtonsoft.Json.Formatting.Indented));
        Require(original.Count==8,"eight perimeter candidates loaded");
        foreach(var point in original)
        {
            object[] args={int.MinValue,point,F64Vector3D.Zero};
            Require((bool)reserve.Invoke(logic,args),"walkable spawn near "+point.X.Float+","+point.Z.Float);
            nav.RemoveAgent(int.MinValue);
            Require(nav.TryFindPath((F64Vector3D)args[2],goal,out _),"path from perimeter to village "+point.X.Float+","+point.Z.Float);
        }
        var arrivals=(System.Collections.Generic.List<NpcArrivalView>)typeof(HomeDisplayWorld).GetField("npcArrivals",flags).GetValue(display);
        var advance=typeof(HomeDisplayWorld).GetMethod("UpdateNpcArrivals",flags);
        var camera=(Camera)typeof(HomeDisplayWorld).GetField("npcCamera",flags).GetValue(display);
        camera.GetComponent<HomeCamera>().enabled=false;
        GameObject.Find("HomeNavigationGrid").SetActive(false);
        for(int index=0;index<original.Count;index++)
        {
            group.points=new[]{original[index]};
            var before=logic.CaptureWorld().monsters.Select(m=>m.actorId).ToArray();
            logic.Run();Require(logic.SpawnGroup(1),"wave accepted at point "+index);
            logic.Update(logic.deltaTime);logic.Pause();
            var spawned=logic.CaptureWorld().monsters.Where(m=>!before.Contains(m.actorId)).ToArray();
            File.AppendAllText(output+"spawn-points.txt",index+":"+string.Join(";",spawned.Select(m=>F64Vector3D.FromRaw(m.xRaw,m.yRaw,m.zRaw).ToString()))+"\n");
            Require(spawned.Length==3 && arrivals.Count==3,"three monster arrival effects at point "+index);
            var views=spawned.Select(m=>{display.TryGetView(m.actorId,out var v);return v;}).ToArray();
            Require(views.All(v=>!v.gameObject.activeSelf),"new monsters hidden before flash");
            camera.transform.position=views[1].position+Vector3.up-camera.transform.forward*35f;
            foreach(var a in arrivals)foreach(var ps in a.GetComponentsInChildren<ParticleSystem>())ps.Simulate(0.001f,false,true);
            for(int frame=0;frame<30;frame++)
            {
                foreach(var a in arrivals)foreach(var ps in a.GetComponentsInChildren<ParticleSystem>())ps.Simulate(1f/30f,false,false);
                advance.Invoke(display,new object[]{1f/30f});
                yield return null;
                if(frame==2)Require(views.All(v=>!v.gameObject.activeSelf),"hidden at 0.1s");
                if(frame==7)Require(views.All(v=>v.gameObject.activeSelf),"visible after 0.2s");
                if(index==0)Capture(camera,frame);
            }
            Require(arrivals.Count==0,"arrival effects cleaned at point "+index);
        }
        group.points=original;
        var positions=new System.Collections.Generic.HashSet<string>();
        for(int index=0;index<8;index++)
        {
            var before=logic.CaptureWorld().monsters.Select(m=>m.actorId).ToArray();
            logic.Run();Require(logic.SpawnGroup(1),"random wave "+index);logic.Update(logic.deltaTime);logic.Pause();
            var spawned=logic.CaptureWorld().monsters.Where(m=>!before.Contains(m.actorId)).First();
            var pos=F64Vector3D.FromRaw(spawned.xRaw,spawned.yRaw,spawned.zRaw);
            var nearest=original.OrderBy(p=>F64Vector3D.Distance(p,pos)).First();positions.Add(nearest.X.Float+","+nearest.Z.Float);
            advance.Invoke(display,new object[]{1f});yield return null;
        }
        Require(positions.Count>1,"successive waves use multiple approach directions");
        File.WriteAllText(output+"directions.json",Newtonsoft.Json.JsonConvert.SerializeObject(positions));
        var stationary=logic.CaptureWorld().monsters.ToDictionary(m=>m.actorId);
        logic.Run();for(int step=0;step<90;step++)logic.Update(logic.deltaTime);logic.Pause();
        var moved=logic.CaptureWorld().monsters.Count(m=>stationary.ContainsKey(m.actorId) && (m.xRaw!=stationary[m.actorId].xRaw || m.zRaw!=stationary[m.actorId].zRaw));
        Require(moved>0,"perimeter monsters autonomously advance toward village targets");
        File.AppendAllText(output+"spawn-points.txt","moving monsters="+moved+"\n");
        var saved=logic.CaptureWorld();db.SaveWorld(saved);
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while((hud||!UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(UnityEngine.Object.FindObjectsOfType<NpcArrivalView>().Length==0,"shutdown removes all arrivals");
        Login();deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return null;
        Require(UnityEngine.Object.FindObjectsOfType<NpcArrivalView>().Length==0,"restored monsters do not replay arrival");
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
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
