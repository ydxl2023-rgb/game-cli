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
public static class MonsterResumeProbe
{
    const string output="../runs/20261214-monster-resume/";
    static LocalServer server;
    static MonsterResumeProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/MonsterResumeProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/MonsterResumeProbe.request").Trim();File.Delete("Library/MonsterResumeProbe.request");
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
        Application.runInBackground=true;
        File.WriteAllText(output+"result.txt","RUNNING\n");
        while(!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        server=new LocalServer(Path.GetFullPath(output+"profile"),Application.version);
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));
        Login();
        while(!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        yield return new WaitForSecondsRealtime(0.2f);
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic=(HomeVirtualWorld)world.virtualWorld;
        world.failed+=error=>File.AppendAllText(output+"result.txt","WORLD FAILURE "+error+"\n");
        var ids=logic.CaptureWorld().monsters.Select(m=>m.actorId).ToArray();
        Require(ids.Length==3,"three saved monsters restored");
        int starts=0,hits=0;
        foreach(int id in ids)
        {
            var monster=logic.FindActor(id);
            Require(monster.GetSkills().Cast<ActorSkill>().Any(s=>s.autoCast),"restored monster has automatic skills "+id);
            monster.skillStarted+=execution=>{starts++;File.AppendAllText(output+"result.txt","CAST "+id+" skill="+execution.skillId+"\n");};
            monster.skillEvent+=(execution,entry)=>{if(entry.kind==SkillEventKind.Hit)hits++;};
        }
        var before=logic.CaptureWorld().buildings.Sum(b=>b.hpRaw);
        yield return new WaitForSecondsRealtime(15);
        Require(starts>0,"restored monsters resume casting");
        Require(hits>0,"restored monster hit frames advance");
        Require(logic.CaptureWorld().buildings.Sum(b=>b.hpRaw)<before,"restored monsters damage nearby buildings");
        Require(Config.Excel.skillConfig[16001].AutoCast == 0,"hailstorm remains manual");
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());
        while(hud || !UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        server.Dispose();Require(true,"ALL");
    }
}
