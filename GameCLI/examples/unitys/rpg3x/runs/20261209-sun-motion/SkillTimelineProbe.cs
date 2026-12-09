using Newtonsoft.Json;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;
using Oathx.Sql;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SkillTimelineProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-sun-motion/unity-result.txt";
    static LocalServer server;
    static SkillTimelineProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/SkillTimelineProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "export") { SkillTimelineExporter.Export(); return; }
        if (!EditorApplication.isPlaying) return;
        File.WriteAllText(Output, "RUNNING\n");
        XCoroutine.Run(Guard(Verify()));
    }
    static IEnumerator Guard(IEnumerator routine)
    {
        while (true)
        {
            bool more;
            try { more = routine.MoveNext(); }
            catch (Exception e) { File.AppendAllText(Output, "FAIL " + e); Debug.LogException(e); yield break; }
            if (!more) yield break;
            yield return routine.Current;
        }
    }
    static IEnumerator Verify()
    {
        Application.runInBackground = true;
        Rpg3xIntegration.SetGameView();
        float deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(1);
        string root = Path.GetFullPath("../runs/20261209-sun-motion/profile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        server = new LocalServer(root, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        ClickLogin();
        deadline = Time.realtimeSinceStartup + 90;
        while ((!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null; yield return null;
        yield return null;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var hero = master.GetHero(master.mainHeroId);
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
        world.failed += e => File.AppendAllText(Output,"WORLD FAILURE "+e+Environment.NewLine);
        var logic = (HomeVirtualWorld)world.virtualWorld;
        var view = (Transform)typeof(HomeWorld).GetField("actorView", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(world);
        var animator = view.GetComponentInChildren<Animator>();
        deadline=Time.realtimeSinceStartup+20;
        while(!UnityEngine.Object.FindObjectOfType<UIWorldTime>() && Time.realtimeSinceStartup<deadline) yield return null;
        var clockWidget=UnityEngine.Object.FindObjectOfType<UIWorldTime>();
        Require(clockWidget,"clock widget loaded");
        var text=clockWidget.GetComponentsInChildren<Text>().Single(v=>v.name=="WorldTimeText");
        yield return new WaitForSecondsRealtime(.5f);
        var sun=UnityEngine.Object.FindObjectsOfType<Light>().Single(v=>v.name=="Sun" && v.gameObject.scene.name=="Home");
        var sky=RenderSettings.skybox;
        float noonIntensity=0;
        var originalShadows=sun.shadows;
        var originalResolution=sun.shadowResolution;
        var directions=new System.Collections.Generic.Dictionary<string,Vector3>();
        foreach(var sample in new[]{(420L,"Morning"),(780L,"Noon"),(1140L,"Dusk"),(1320L,"Night"),(1920L,"NextMorning")})
        {
            var seconds=f64.FromInt((int)((sample.Item1-360)/3));
            logic.clock.Update(seconds-logic.clock.elapsedSeconds);
            yield return new WaitForSecondsRealtime(1);
            Require(world.displayWorld.worldTime.totalMinutes==logic.clock.time.totalMinutes,"clock frame received "+sample.Item2);
            directions[sample.Item2]=sun.transform.forward;
            File.AppendAllText(Output,sample.Item2+" direction="+sun.transform.forward+" "+" light="+sun.intensity+" color="+sun.color+" ambient="+RenderSettings.ambientLight+Environment.NewLine);
            if(sample.Item2=="Noon") noonIntensity=sun.intensity;
            if(sample.Item2=="Night") Require(sun.intensity<noonIntensity*.35f && sun.color.b>sun.color.r,"night dims and cools light");
            if(sample.Item2=="NextMorning") Require(sun.intensity>noonIntensity*.95f,"next morning restores daylight");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-sun-motion/"+sample.Item2+".png"));
            yield return new WaitForEndOfFrame();
        }
        Require(Vector3.Angle(directions["Morning"],directions["Dusk"])>80,"sun traverses the sky");
        Require(-directions["Noon"].y > -directions["Morning"].y && -directions["Noon"].y > -directions["Dusk"].y,"midday elevation shortens shadows");
        Require(sun.shadows==originalShadows && sun.shadowResolution==originalResolution,"shadow quality and light count unchanged");
        logic.Pause();
        var pausedTime=logic.clock.time.totalMinutes;
        yield return new WaitForSecondsRealtime(.5f);
        var pausedIntensity=sun.intensity;
        yield return new WaitForSecondsRealtime(1);
        Require(pausedTime==logic.clock.time.totalMinutes && Mathf.Abs(sun.intensity-pausedIntensity)<.001f,"paused calendar does not drift lighting");
        var lighting=(HomeDaylight)typeof(HomeDisplayWorld).GetField("daylight",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world.displayWorld);
        var timing=new FrameTiming[1];
        var settings=new WorldTimeConfigure();
        for(int pass=0;pass<4;pass++)
        {
            bool moving=pass%2==1;
            var samples=new System.Collections.Generic.List<double>();
            var gpu=new System.Collections.Generic.List<double>();
            var cpu=new System.Collections.Generic.List<double>();
            lighting.SetTime(new WorldTime(780,settings));
            yield return new WaitForSecondsRealtime(.5f);
            for(int index=0;index<120;index++)
            {
                var watch=System.Diagnostics.Stopwatch.StartNew();
                if(moving) lighting.SetTime(new WorldTime(780+index/20,settings));
                lighting.Update(1f/60f);
                watch.Stop(); samples.Add(watch.Elapsed.TotalMilliseconds);
                FrameTimingManager.CaptureFrameTimings();
                yield return new WaitForEndOfFrame();
                if(FrameTimingManager.GetLatestTimings(1,timing)>0)
                {
                    if(timing[0].gpuFrameTime>0) gpu.Add(timing[0].gpuFrameTime);
                    if(timing[0].cpuFrameTime>0) cpu.Add(timing[0].cpuFrameTime);
                }
            }
            samples.Sort();gpu.Sort();cpu.Sort();
            File.AppendAllText(Output,"PERF "+(moving?"moving":"static")+" lightUpdateMedianMs="+samples[samples.Count/2]+" gpuMedianMs="+(gpu.Count>0?gpu[gpu.Count/2]:0)+" cpuFrameMedianMs="+(cpu.Count>0?cpu[cpu.Count/2]:0)+Environment.NewLine);
        }
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null; yield return null;
        Require(!view, "world shutdown releases actor and owned resources");
        Require(!clockWidget,"world shutdown closes clock HUD");
        Require(!sky,"private sky material released");
        Require(!UnityEngine.Object.FindObjectsOfType<Transform>().Any(v=>v.name.StartsWith("BattleVisual_")),"world shutdown leaves no battle visuals");
        File.AppendAllText(Output, "PASS ALL\n");
        server.Dispose();
    }
    static Transform FindRow(UISkill page, int skillId)
    {
        var name = CommonText.GetLegacy(Config.Excel.skillConfig[skillId].Name);
        return page.GetComponentsInChildren<Text>().Single(v => v.name == "SkillName" && v.text.EndsWith(" " + name)).transform.parent;
    }
    static void Click(Button button)
    {
        Require(button && button.interactable, "button available: " + button.name);
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, "actual raycast reaches " + button.name);
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
    }
    static void ClickLogin()
    {
        var login = UnityEngine.Object.FindObjectOfType<UILogin>();
        Require(login, "Login widget available");
        Click(login.GetComponentsInChildren<Button>().Single(v => v.name == "Enter"));
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        File.AppendAllText(Output, "PASS " + message + "\n");
    }
}











