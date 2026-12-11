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
public static class NpcNamesProbe
{
    const string output="../runs/20261211-npc-names/";
    static LocalServer server;
    static NpcNamesProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/NpcNamesProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/NpcNamesProbe.request").Trim();File.Delete("Library/NpcNamesProbe.request");
        if(action=="setup")
        {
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
        foreach(var f in Config.Excel.facilityConfig.Values)
        {
            sql.Execute("INSERT OR IGNORE INTO master_facilities VALUES(?)",f.ID);
            if(f.UnlockTask!=0)sql.Execute("UPDATE master_tasks SET progress=1,claimed=1 WHERE task_id=?",f.UnlockTask);
        }
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        var labels=hud.GetComponentsInChildren<Text>(true).Where(t=>t.transform.parent.name.StartsWith("NpcName_FacilityNpc_")).ToArray();
        Require(labels.Length==8,"eight NPC captions without duplicates");
        var expected=new[]{"旅店老板","医师","商人","驯兽师","铁匠","村民","珠宝商","裁缝"};
        Require(labels.Select(t=>t.text).OrderBy(t=>t).SequenceEqual(expected.OrderBy(t=>t)),"all configured names exact");
        Require(labels.All(t=>t.color.g>.9f && t.color.r<.4f && t.GetComponent<Outline>() && !t.raycastTarget),"green outlined noninteractive text");
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var display=(HomeDisplayWorld)world.displayWorld;var camera=(Camera)typeof(HomeDisplayWorld).GetField("npcCamera",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(display);
        var names=(System.Collections.IDictionary)typeof(HomeDisplayWorld).GetField("npcNames",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(display);
        display.Pause();world.virtualWorld.Pause();
        var originalPosition=camera.transform.position;
        var follow=camera.GetComponent<HomeCamera>();follow.enabled=false;
        foreach(var f in Config.Excel.facilityConfig.Values)
        {
            var npc=GameObject.Find("FacilityNpc_"+f.ID);
            camera.transform.position=npc.transform.position+Vector3.up-camera.transform.forward*30;
            yield return null;Canvas.ForceUpdateCanvases();
            var text=labels.Single(t=>t.text==CommonText.GetConfigured(f.NpcName));
            Require(text.gameObject.activeInHierarchy,"caption visible above NPC "+f.ID);
            var baseScreen=camera.WorldToScreenPoint(npc.transform.position);var textScreen=RectTransformUtility.WorldToScreenPoint(null,text.transform.position);
            Require(Mathf.Abs(baseScreen.x-textScreen.x)<3 && textScreen.y>baseScreen.y,"caption centered above actor "+f.ID);
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(output+"npc-"+f.ID+".png"));yield return new WaitForEndOfFrame();yield return null;
            npc.SetActive(false);Canvas.ForceUpdateCanvases();
            Require(!text.gameObject.activeInHierarchy,"hidden NPC hides caption "+f.ID);npc.SetActive(true);
        }
        camera.transform.position=originalPosition;follow.enabled=true;display.Run();world.virtualWorld.Run();
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while((hud||!UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(labels.All(t=>!t),"world shutdown removes captions");
        Login();deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();Require(hud.GetComponentsInChildren<Text>(true).Count(t=>t.transform.parent.name.StartsWith("NpcName_FacilityNpc_"))==8,"relogin recreates exactly eight captions");
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;while(hud&&Time.realtimeSinceStartup<deadline)yield return null;
        server.Dispose();Require(true,"ALL");
    }
}
