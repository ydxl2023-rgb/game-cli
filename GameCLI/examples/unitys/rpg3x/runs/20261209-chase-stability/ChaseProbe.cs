using Newtonsoft.Json;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Oathx.Battle;
using Oathx.Battle.Render;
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
public static class ChaseProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-chase-stability/unity-result.txt";
    static LocalServer server;
    static ChaseProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/ChaseProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/ChaseProbe.cs"); return; }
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
        Require(!ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Data/Resources/Shaders/Effects/DistortionURP.shader")), "URP distortion shader compiles");
        Application.runInBackground = true;

        Rpg3xIntegration.SetGameView();
        float deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(1);
        string root = Path.GetFullPath("../runs/20261209-chase-stability/profile-" + Guid.NewGuid().ToString("N"));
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
        var actor = logic.actor;
        var animator = view.GetComponentInChildren<Animator>();
        actor.SetPropertyBaseValue((int)UnitProperty.MaxHp, f64.FromInt(1000000));
        actor.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(1000000));
        deadline = Time.realtimeSinceStartup + 20;
        while (actor.enemies.Count == 0 && Time.realtimeSinceStartup < deadline) yield return null;
        Require(actor.enemies.Count == 3, "natural spawn");
        var previous = actor.enemies.ToDictionary(v => v.actorId, v => logic.GetActorPosition(v.actorId));
        var directions = actor.enemies.ToDictionary(v => v.actorId, v => Vector3.zero);
        var turns = actor.enemies.ToDictionary(v => v.actorId, v => 0);
        var steps = actor.enemies.ToDictionary(v => v.actorId, v => 0);
        File.WriteAllText("../runs/20261209-chase-stability/frames.csv", "tick,id,x,z,dx,dz,angle,distance,casting\n");
        logic.frameProduced += frame =>
        {
            foreach(var enemy in actor.enemies)
            {
                if (!previous.ContainsKey(enemy.actorId)) continue;
                var point = logic.GetActorPosition(enemy.actorId);
                var delta = point - previous[enemy.actorId];
                var direction = new Vector3(delta.X.Float,0,delta.Z.Float);
                float angle = direction.sqrMagnitude > .000001f && directions[enemy.actorId].sqrMagnitude > .000001f
                    ? Vector3.Angle(direction,directions[enemy.actorId]) : 0;
                if (angle > 60) turns[enemy.actorId]++;
                if (direction.sqrMagnitude > .000001f) steps[enemy.actorId]++;
                File.AppendAllText("../runs/20261209-chase-stability/frames.csv", frame.tick+","+enemy.actorId+","+point.X+","+point.Z+","+delta.X+","+delta.Z+","+angle+","+F64Vector3D.Distance(point,logic.position)+","+(enemy.currentSkillExecution!=null)+"\n");
                previous[enemy.actorId]=point;
                if (direction.sqrMagnitude > .000001f) directions[enemy.actorId]=direction;
            }
        };
        logic.SetMoveDirection(new F64Vector3D(f64.One,f64.Zero,f64.Zero));
        yield return new WaitForSecondsRealtime(12);
        logic.SetMoveDirection(new F64Vector3D(f64.Zero,f64.Zero,f64.One));
        yield return new WaitForSecondsRealtime(8);
        logic.SetMoveDirection(F64Vector3D.Zero);
        yield return new WaitForSecondsRealtime(5);
        foreach(var pair in turns) File.AppendAllText(Output,"METRIC actor="+pair.Key+" turnsOver60="+pair.Value+" movingTicks="+steps[pair.Key]+"\n");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-chase-stability/Chase.png"));
        yield return new WaitForEndOfFrame();
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline = Time.realtimeSinceStartup + 30;
        while ((view || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        Require(!view, "shutdown releases actor and hit effects");
        server.Dispose();
        File.AppendAllText(Output, "PASS ALL\n");
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        camera.transform.position=target.position+new Vector3(-3f,2.2f,-4f);
        camera.transform.LookAt(target.position+Vector3.up*.9f);
        camera.fieldOfView=30;
        var texture=new RenderTexture(640,640,24);
        camera.targetTexture=texture;
        camera.Render();
        var previous=RenderTexture.active;
        RenderTexture.active=texture;
        var pixels=new Texture2D(640,640,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,640,640),0,0);
        pixels.Apply();
        File.WriteAllBytes(Path.GetFullPath(path),pixels.EncodeToPNG());
        RenderTexture.active=previous;
        camera.targetTexture=null;
        texture.Release();
        UnityEngine.Object.Destroy(pixels);
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(go);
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











