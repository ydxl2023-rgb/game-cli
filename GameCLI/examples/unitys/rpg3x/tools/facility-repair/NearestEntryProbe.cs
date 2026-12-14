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
public static class NearestEntryProbe
{
    const string output="../runs/20261211-nearest-entry/";
    static LocalServer server;
    static NearestEntryProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/NearestEntryProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/NearestEntryProbe.request").Trim();File.Delete("Library/NearestEntryProbe.request");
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
        Application.runInBackground=true;Rpg3xIntegration.SetGameView();File.WriteAllText(output+"result.txt","RUNNING\n");File.WriteAllText(output+"progress.txt","");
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
        foreach(var building in display.buildings)
        {
            var actor=logic.FindActor(building.buildingId);
            actor.SetPropertyBaseValue((int)UnitProperty.MaxHp,f64.FromInt(1000000));
            actor.SetPropertyBaseValue((int)UnitProperty.Hp,f64.FromInt(1000000));
        }
        var hero=logic.FindActor(setting.actorId);
        hero.SetPropertyBaseValue((int)UnitProperty.MaxHp,f64.FromInt(1000000));hero.SetPropertyBaseValue((int)UnitProperty.Hp,f64.FromInt(1000000));
        foreach(var point in original)
        {
            group.points=new[]{point};logic.Run();Require(logic.SpawnGroup(1),"spawned from "+point.X.Float+","+point.Z.Float);
            var newest=logic.CaptureWorld().monsters.OrderByDescending(m=>m.actorId).First();
            var nav=(PathfinderService)typeof(HomeVirtualWorld).GetField("navigation",flags).GetValue(logic);
            var origin=F64Vector3D.FromRaw(newest.xRaw,newest.yRaw,newest.zRaw);
            f64? lowest=null;
            foreach(var location in setting.patrolPosts.Select(post => post.point))
            {
                for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)
                {
                    if(x==0&&z==0)continue;
                    var candidate=location+new F64Vector3D(f64.FromInt(x*2),f64.Zero,f64.FromInt(z*2));
                    if(!nav.TryAddAgent(-200,candidate,f64.One))continue;
                    nav.RemoveAgent(-200);
                    if(nav.TryFindPath(origin,candidate,out var path)&&(!lowest.HasValue||path.cost<lowest.Value))lowest=path.cost;
                }
            }
            var controls=(System.Collections.IDictionary)typeof(HomeVirtualWorld).GetField("monsterControls",flags).GetValue(logic);
            var control=controls[newest.actorId];var timer=System.Diagnostics.Stopwatch.StartNew();
            control.GetType().GetMethod("Approach").Invoke(control,new object[]{logic.deltaTime});timer.Stop();
            var chosen=(F64Vector3D)control.GetType().GetField("entryTarget",flags).GetValue(control);
            Require(nav.TryFindPath(origin,chosen,out var selectedPath)&&selectedPath.cost==lowest.Value,"entry uses lowest reachable path cost from "+point.X.Float+","+point.Z.Float);
            File.AppendAllText(output+"selection-ms.txt",timer.Elapsed.TotalMilliseconds+"\n");
            logic.Update(logic.deltaTime);logic.Pause();
        }
        group.points=original;
        var spawned=logic.CaptureWorld().monsters;
        Require(spawned.Count==24 && spawned.All(m=>!m.hasEnteredVillage),"all perimeter invaders start in approach phase");
        int castCount=0;int earlyCasts=0;
        foreach(var monster in spawned)
        {
            var actor=logic.FindActor(monster.actorId);
            actor.SetPropertyBaseValue((int)UnitProperty.MaxHp,f64.FromInt(1000000));actor.SetPropertyBaseValue((int)UnitProperty.Hp,f64.FromInt(1000000));
            int id=monster.actorId;
            actor.skillStarted+=execution=>{castCount++;if(!logic.CaptureWorld().monsters.Single(m=>m.actorId==id).hasEnteredVillage)earlyCasts++;};
        }
        var startCheckpoint=logic.CaptureWorld();db.SaveWorld(startCheckpoint);
        Require(sql.Query("SELECT entered_village FROM world_monsters").All(r=>r.GetInt64("entered_village")==0),"approach state saved to SQL");
        for(int second=0;second<120;second++)
        {
            logic.Run();for(int step=0;step<30;step++)logic.Update(logic.deltaTime);logic.Pause();
            typeof(HomeDisplayWorld).GetMethod("UpdateNpcArrivals",flags).Invoke(display,new object[]{1f});
            yield return null;
            var progress=logic.CaptureWorld();
            if(second%10==0)
            {
                File.AppendAllText(output+"progress.txt",second+"s entered="+progress.monsters.Count(m=>m.hasEnteredVillage)+" casts="+castCount+"\n");
                var controls=(System.Collections.IDictionary)typeof(HomeVirtualWorld).GetField("monsterControls",flags).GetValue(logic);
                foreach(var m in progress.monsters.Where(m=>!m.hasEnteredVillage))
                {
                    var control=controls[m.actorId];var target=control.GetType().GetField("entryTarget",flags).GetValue(control);
                    File.AppendAllText(output+"progress.txt",m.actorId+" at "+F64Vector3D.FromRaw(m.xRaw,m.yRaw,m.zRaw)+" toward "+target+"\n");
                }
            }
            if(progress.monsters.All(m=>m.hasEnteredVillage)&&castCount>0)break;
        }
        var saved=logic.CaptureWorld();
        File.WriteAllText(output+"checkpoint.json",Newtonsoft.Json.JsonConvert.SerializeObject(saved,Newtonsoft.Json.Formatting.Indented));
        Require(earlyCasts==0,"no monster casts before reaching NPC approach region");
        Require(saved.monsters.Count==24 && saved.monsters.All(m=>m.hasEnteredVillage),"all 24 monsters reached village approach regions");
        Require(castCount>0,"combat starts after approach");db.SaveWorld(saved);
        Require(sql.Query("SELECT entered_village FROM world_monsters").All(r=>r.GetInt64("entered_village")==1),"entered state saved to SQL");
        var pending=saved.monsters[0];var originalMonster=startCheckpoint.monsters.Single(m=>m.actorId==pending.actorId);
        pending.hasEnteredVillage=false;pending.xRaw=originalMonster.xRaw;pending.yRaw=originalMonster.yRaw;pending.zRaw=originalMonster.zRaw;db.SaveWorld(saved);
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while((hud||!UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        db.SaveWorld(saved);
        Login();deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return null;
        world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        logic=(HomeVirtualWorld)world.virtualWorld;logic.Pause();world.displayWorld.Pause();
        var restored=logic.CaptureWorld().monsters;
        Require(restored.Where(m=>m.actorId!=pending.actorId).All(m=>m.hasEnteredVillage),"relogin preserves completed approach");
        Require(!restored.Single(m=>m.actorId==pending.actorId).hasEnteredVillage,"relogin preserves unfinished approach");
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;while(hud&&Time.realtimeSinceStartup<deadline)yield return null;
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
