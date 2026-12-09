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
    const string Output = "../runs/20261209-battle-effects/unity-result.txt";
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
            File.WriteAllText("../runs/20261209-battle-effects/missing-scripts.txt", "Attack1 missing scripts=" + prefab.GetComponentsInChildren<Transform>(true).Sum(v => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(v.gameObject)));
            File.WriteAllLines("../runs/20261209-battle-effects/material-audit.txt", prefab.GetComponentsInChildren<Renderer>(true)
                .SelectMany(v => v.sharedMaterials).Distinct().Select(m => !m ? "NULL MATERIAL" : AssetDatabase.GetAssetPath(m) + " shader=" + m.shader.name + " supported=" + m.shader.isSupported + " errors=" + string.Join(";", ShaderUtil.GetShaderMessages(m.shader).Select(e => e.message))));
            File.WriteAllLines("../runs/20261209-battle-effects/null-slots.txt", prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)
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
        string root = Path.GetFullPath("../runs/20261209-battle-effects/profile-" + Guid.NewGuid().ToString("N"));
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
        var effectRuntime=logic.effects;
        Require(effectRuntime!=null,"Home owns deterministic effect runtime");
        var owner=logic.actor;
        int hp=(int)UnitProperty.Hp;
        var maximum=owner.GetPropertyValue((int)UnitProperty.MaxHp);
        owner.SetPropertyBaseValue(hp,maximum-f64.Ratio(10,1));
        bool heal=BattleEffect.Execute(effectRuntime,owner,owner,effectRuntime.AllocateSourceId(),11001,
            BattleEffectConfiguration.Parse("[[\"Heal\",5,0]]"));
        Require(heal && owner.GetPropertyValue(hp)==maximum-f64.Ratio(5,1),"static Heal updates authoritative HP");
        long source=effectRuntime.AllocateSourceId();
        var original=owner.GetPropertyValue((int)UnitProperty.Defense);
        Require(BattleEffect.Execute(effectRuntime,owner,owner,source,11001,
            BattleEffectConfiguration.Parse("[[\"Attr\",[[\"ADD\",525,7]]]]")),"apply property effect");
        Require(owner.GetPropertyValue((int)UnitProperty.Defense)==original+f64.Ratio(7,1),"property modifier applied");
        BattleEffect.Execute(effectRuntime,owner,owner,source,11001,Array.Empty<BattleEffectDefinition>(),false);
        Require(owner.GetPropertyValue((int)UnitProperty.Defense)==original,"property source removal restores value");
        var display=(HomeDisplayWorld)world.displayWorld;
        var catalog=JsonConvert.DeserializeObject<Oathx.Battle.Render.SkillPresentationCatalog>(File.ReadAllText("Assets/Data/SkillTimelines/catalog.json"));
        foreach(var definition in catalog.battlePresentation.effects.Values.SelectMany(v=>v))
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(definition.path);
            Require(prefab && prefab.GetComponentsInChildren<Transform>(true).Sum(v=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(v.gameObject))==0,"effect prefab references "+definition.path);
        }
        var visualCases=new[]{
            "[[\"Sfx\",0.5,\"effects/configs/common/skill_effect_stun\",1,true]]",
            "[[\"Sound\",\"audio/common/recover\"]]",
            "[[\"Skin\",1,0.5,\"effects/skin/status_super\"]]",
            "[[\"UVChain\",0.5,\"effects/prefabs/lines/skill_effect_lighting_uvchain\"]]"
        };
        foreach(var command in visualCases)
        {
            source=effectRuntime.AllocateSourceId();
            Require(BattleEffect.Execute(effectRuntime,owner,owner,source,11001,BattleEffectConfiguration.Parse(command)),"accept visual effect "+command);
            yield return new WaitForSecondsRealtime(.15f);
            Require(UnityEngine.Object.FindObjectsOfType<Transform>().Any(v=>v.name.StartsWith("BattleVisual_")),"logical frame created owned visual");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-battle-effects/visual-"+Array.IndexOf(visualCases,command)+".png"));
            yield return new WaitForEndOfFrame();
            BattleEffect.Execute(effectRuntime,owner,owner,source,11001,Array.Empty<BattleEffectDefinition>(),false);
            yield return new WaitForSecondsRealtime(1);
        }
        source=effectRuntime.AllocateSourceId();
        var buff=BattleEffectConfiguration.Parse("[[\"AddBuff\",10002,1]]");
        owner.SetPropertyBaseValue(hp,maximum/f64.Ratio(2,1));
        var initialHp=owner.GetPropertyValue(hp);
        Require(BattleEffect.Execute(effectRuntime,owner,owner,source,11001,buff),"real configured periodic healing buff added");
        yield return new WaitForSecondsRealtime(1.2f);
        Require(owner.GetPropertyValue(hp)>initialHp,"buff tick heals in logic");
        Require(!owner.GetBuffs().Any(),"buff expires without duplicate actor countdown");
        var healedHp=owner.GetPropertyValue(hp);
        yield return new WaitForSecondsRealtime(1.2f);
        Require(owner.GetPropertyValue(hp)==healedHp,"expired healing is retained and timer stops");
        Require(world.RequestSkillSlot(0),"existing skill timeline request still works");
        yield return new WaitForSecondsRealtime(.7f);
        Require(owner.currentSkillExecution==null,"existing skill execution completes");
        Oathx.Battle.Render.ActorShape targetShape=null;
        Exception loadError=null;
        Oathx.Battle.Render.ActorShapeFactory.LoadAsync(hero.GetAvatar(),view.parent,v=>{ targetShape=v; return true; },e=>loadError=e);
        deadline=Time.realtimeSinceStartup+30;
        while(targetShape==null && loadError==null && Time.realtimeSinceStartup<deadline) yield return null;
        Require(targetShape!=null,"real second actor presentation loads");
        display.AddShape(900,targetShape);
        var opponent=logic.AddActor(1,900,owner.campId+1);
        foreach(var property in owner.CopyProperties()) opponent.AddProperty(property.propertyId,property.finalValue);
        var origin=logic.position;
        var point=F64Vector3D.FromRaw(origin.RawX+f64.Ratio(24,1).Raw,origin.RawY,origin.RawZ);
        typeof(VirtualWorld).GetMethod("SetActorPosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(logic,new object[]{900,point});
        typeof(VirtualWorld).GetMethod("EmitCommand",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(logic,new object[]{RenderCommand.CreatePose(900,point,F64Vector3D.Zero)});
        yield return new WaitForSecondsRealtime(.1f);
        var shots=BattleEffectConfiguration.Parse("[[\"Bullet\",\"bullets/ArrowFire01\",6,[0,0,0],6]]");
        BattleEffectConfiguration.BindProjectileSpeeds(shots,catalog.battlePresentation.projectileSpeeds.ToDictionary(v=>v.Key,v=>Oathx.Expression.ExpressionFixed.Parse(v.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        var opponentHp=opponent.GetPropertyValue(hp);
        Require(BattleEffect.Execute(effectRuntime,opponent,owner,effectRuntime.AllocateSourceId(),11001,shots),"configured projectile accepted");
        yield return new WaitForSecondsRealtime(.08f);
        Require(UnityEngine.Object.FindObjectsOfType<LegacyBulletSettings>().Any(),"original projectile prefab follows logical flight");
        Require(!UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().Any(v=>v.GetType().Name=="XBulletComponent" && v.enabled),"legacy projectile control is disabled");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-battle-effects/projectile.png"));
        yield return new WaitForEndOfFrame();
        deadline=Time.realtimeSinceStartup+10;
        var shotTick=logic.currentTick;
        while(opponent.GetPropertyValue(hp)==opponentHp && logic.currentTick-shotTick<90 && Time.realtimeSinceStartup<deadline) yield return null;
        File.AppendAllText(Output,"SHOT ticks="+(logic.currentTick-shotTick)+" hp="+opponent.GetPropertyValue(hp)+" old="+opponentHp+" attack="+owner.GetPropertyValue((int)UnitProperty.Attack)+" defense="+opponent.GetPropertyValue((int)UnitProperty.Defense)+" distance="+F64Vector3D.Distance(logic.GetActorPosition(owner.actorId),logic.GetActorPosition(900))+Environment.NewLine);
        Require(opponent.GetPropertyValue(hp)<opponentHp,"logical projectile arrival causes configured damage");
        yield return null;
        Require(!UnityEngine.Object.FindObjectsOfType<LegacyBulletSettings>().Any(),"projectile released after logical impact");
        var moveStart=logic.position;
        bool routeAccepted=false;
        foreach(var offset in new[]{new Vector3(6,0,0),new Vector3(-6,0,0),new Vector3(0,0,6),new Vector3(0,0,-6)})
        {
            var movePoint=F64Vector3D.FromRaw(moveStart.RawX+f64.FromInt((int)offset.x).Raw,moveStart.RawY,moveStart.RawZ+f64.FromInt((int)offset.z).Raw);
            typeof(VirtualWorld).GetMethod("SetActorPosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(logic,new object[]{900,movePoint});
            routeAccepted=BattleEffect.Execute(effectRuntime,opponent,owner,effectRuntime.AllocateSourceId(),11001,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Path,speed=f64.FromInt(6)}});
            if(routeAccepted) break;
        }
        Require(routeAccepted,"Path effect accepts actual grid route");
        var movementTick=logic.currentTick;
        deadline=Time.realtimeSinceStartup+5;
        while(logic.currentTick-movementTick<10 && Time.realtimeSinceStartup<deadline) yield return null;
        Require(F64Vector3D.Distance(moveStart,logic.position)>f64.Zero,"Path effect moves actual Home actor");
        effectRuntime.SetTarget(opponent,owner);
        Require(BattleEffect.Execute(effectRuntime,owner,opponent,effectRuntime.AllocateSourceId(),11001,new[]{new BattleEffectDefinition{kind=BattleEffectKind.AddStatus,id=1,duration=f64.One}}),"stun applied during movement");
        var stoppedAt=logic.position;
        movementTick=logic.currentTick;
        while(logic.currentTick-movementTick<6) yield return null;
        File.AppendAllText(Output,"STUN before="+stoppedAt.RawX+","+stoppedAt.RawY+","+stoppedAt.RawZ+" after="+logic.position.RawX+","+logic.position.RawY+","+logic.position.RawZ+" status="+effectRuntime.HasStatus(owner,1)+Environment.NewLine);
        Require(stoppedAt==logic.position,"stun stops existing effect route");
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








