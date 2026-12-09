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
public static class DeathAnimationProbe
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string Output = "../runs/20261209-death-animation/unity-result.txt";
    static LocalServer server;
    static DeathAnimationProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/DeathAnimationProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/DeathAnimationProbe.cs"); return; }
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
        string root = Path.GetFullPath("../runs/20261209-death-animation/profile-" + Guid.NewGuid().ToString("N"));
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
        File.AppendAllText(Output, "initial hp=" + actor.GetPropertyValue((int)UnitProperty.Hp) + "\n");
        deadline = Time.realtimeSinceStartup + 75;
        while (actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero && Time.realtimeSinceStartup < deadline) yield return null;
        Require(actor.GetPropertyValue((int)UnitProperty.Hp) == f64.Zero, "natural monster attacks kill hero");
        yield return new WaitForSecondsRealtime(.3f);
        Require(animator.GetBool("dead"), "hero dead animator parameter set");
        Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Dead"), "hero enters original Dead state");
        Require(!animator.GetBool("run") && animator.GetFloat("speed") == 0, "death clears locomotion");
        Require(actor.currentSkillExecution == null, "death interrupts logical skill");
        var firstTime = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        var position = logic.position;
        logic.SetMoveDirection(new F64Vector3D(f64.One, f64.Zero, f64.Zero));
        Require(logic.TryCastSkill(11001) == SkillCastResult.Unavailable, "dead hero rejects skills");
        yield return new WaitForSecondsRealtime(2);
        Require(logic.position == position, "dead hero cannot move");
        Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Dead"), "corpse does not return to Fight or Idle");
        Require(animator.GetCurrentAnimatorStateInfo(0).normalizedTime > firstTime, "death clip progresses without repeated restart");
        Require(!animator.GetCurrentAnimatorStateInfo(0).loop, "death clip does not loop");
        SaveCloseup(view, "../runs/20261209-death-animation/DeadHero.png");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-death-animation/Death.png"));
        yield return new WaitForEndOfFrame();
        var enemy = actor.enemies[0];
        enemy.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
        yield return new WaitForSecondsRealtime(.3f);
        Require(world.displayWorld.TryGetView(enemy.actorId, out var enemyView), "monster corpse remains visible");
        var enemyAnimator = enemyView.GetComponentInChildren<Animator>();
        Require(enemyAnimator.GetBool("dead") && enemyAnimator.GetCurrentAnimatorStateInfo(0).IsName("Dead"), "monster uses same death presentation");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline = Time.realtimeSinceStartup + 30;
        while ((view || !UnityEngine.Object.FindObjectOfType<UILogin>()) && Time.realtimeSinceStartup < deadline) yield return null;
        Require(!view, "shutdown releases dead actor view");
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











