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
    const string Output = "../runs/20261209-attack-return/unity-result.txt";
    static LocalServer server;
    static SkillTimelineProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/SkillTimelineProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "audit")
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Resources/Effects/Prefabs/Skills/Sword01_Attack01.prefab");
            File.WriteAllText("../runs/20261209-attack-return/missing-scripts.txt", "Attack1 missing scripts=" + prefab.GetComponentsInChildren<Transform>(true).Sum(v => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(v.gameObject)));
            File.WriteAllLines("../runs/20261209-attack-return/material-audit.txt", prefab.GetComponentsInChildren<Renderer>(true)
                .SelectMany(v => v.sharedMaterials).Distinct().Select(m => !m ? "NULL MATERIAL" : AssetDatabase.GetAssetPath(m) + " shader=" + m.shader.name + " supported=" + m.shader.isSupported + " errors=" + string.Join(";", ShaderUtil.GetShaderMessages(m.shader).Select(e => e.message))));
            File.WriteAllLines("../runs/20261209-attack-return/null-slots.txt", prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)
                .Where(v => v.sharedMaterials.Any(m => !m)).Select(v => v.name + " enabled=" + v.enabled + " mode=" + v.renderMode + " trails=" + v.GetComponent<ParticleSystem>().trails.enabled));
            return;
        }
        if (action == "export") { SkillTimelineExporter.Export(); return; }
        if (action == "prepare")
        {
            const string materialPath = "Assets/Data/Widgets/Skill/SkillUnlearned.mat";
            if (!AssetDatabase.LoadAssetAtPath<Material>(materialPath))
                AssetDatabase.CreateAsset(new Material(Shader.Find("UI/UIGradientGray")), materialPath);
            AssetDatabase.SaveAssets();
            foreach (var icon in Directory.GetFiles("Assets/Data/Widgets/Skill/Icons", "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(icon.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath("9cc22a46d753150469d6fd31221de411"));
            return;
        }
        if(action=="fix")
        {
            var paths=Directory.GetFiles("Assets/Data/Art/Heros/Boy01/Animations","Boy01@Fight.fbx",SearchOption.AllDirectories).ToList();
            paths.Add("Assets/Data/Art/Controller/Animations/General@Fight.FBX");
            File.WriteAllText("../runs/20261209-attack-return/imports.txt","");
            foreach(var path in paths)
            {
                var importer=(ModelImporter)AssetImporter.GetAtPath(path.Replace((char)92,'/'));
                var clips=importer.clipAnimations;
                if(clips.Length==0) clips=importer.defaultClipAnimations;
                foreach(var clip in clips)
                {
                    if(clip.name!="Fight") continue;
                    File.AppendAllText("../runs/20261209-attack-return/imports.txt",path+" "+clip.name+" loop "+clip.loopTime+" -> true\n");
                    clip.loopTime=true;
                }
                importer.clipAnimations=clips;
                importer.SaveAndReimport();
                var loaded=AssetDatabase.LoadAllAssetsAtPath(path.Replace((char)92,'/')).OfType<AnimationClip>().First(v=>v.name=="Fight");
                if(!loaded.isLooping) throw new Exception("Fight loop import failed: "+path);
            }
            AssetDatabase.SaveAssets();
            File.AppendAllText("../runs/20261209-attack-return/imports.txt","PASS ALL\n");
            return;
        }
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
        string root = Path.GetFullPath("../runs/20261209-attack-return/profile-" + Guid.NewGuid().ToString("N"));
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
        Require(animator.runtimeAnimatorController.animationClips.All(v => v.events.Length == 0), "runtime animation events removed");
        var runtime = (AnimatorOverrideController)animator.runtimeAnimatorController;
        Require(runtime["Attack1"].length == .5f, "original Boy01 Attack1 duration preserved");
        animator.SetBool("fight",true);
        animator.Play("Fight",0,0f);
        yield return null;
        Require(world.RequestSkillSlot(0),"real Attack1 request accepted");
        int idleFrames=0;
        string previous="";
        deadline=Time.realtimeSinceStartup+2;
        while(Time.realtimeSinceStartup<deadline)
        {
            yield return new WaitForEndOfFrame();
            var current=animator.GetCurrentAnimatorStateInfo(0);
            var next=animator.GetNextAnimatorStateInfo(0);
            string state=current.IsName("Idle")?"Idle":current.IsName("Fight")?"Fight":current.IsName("Attack1")?"Attack1":current.fullPathHash.ToString();
            string trace=state+" transition="+animator.IsInTransition(0)+" nextIdle="+next.IsName("Idle");
            if(trace!=previous) File.AppendAllText(Output,trace+" normalized="+current.normalizedTime+Environment.NewLine);
            previous=trace;
            if(current.IsName("Idle") || animator.IsInTransition(0) && next.IsName("Idle")) idleFrames++;
        }
        File.AppendAllText(Output,"Idle frames="+idleFrames+Environment.NewLine);
        Require(idleFrames==0,"armed attack returns without any Idle frame");
        Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Fight"),"attack returns to Fight");
        XPluginUtility.FireEvent(new ReturnToLogin());
        deadline = Time.realtimeSinceStartup + 30;
        while (!UnityEngine.Object.FindObjectOfType<UILogin>() && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null; yield return null;
        Require(!view, "world shutdown releases actor and owned resources");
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










