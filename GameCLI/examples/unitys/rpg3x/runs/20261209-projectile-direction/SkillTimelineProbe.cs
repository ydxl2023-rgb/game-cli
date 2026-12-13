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
    const string Output = "../runs/20261209-projectile-direction/unity-result.txt";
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
        string root = Path.GetFullPath("../runs/20261209-projectile-direction/profile-" + Guid.NewGuid().ToString("N"));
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
        var before=JsonConvert.SerializeObject(hero.Capture());
        var previews=HomeWeaponPreview.Create(hero);
        var commands=new System.Collections.Generic.List<BattleVisualCommand>();
        var field=typeof(VirtualWorld).GetField("frameProduced",BindingFlags.Instance|BindingFlags.NonPublic);
        var original=(Action<FightFrame>)field.GetValue(logic);
        field.SetValue(logic,(Action<FightFrame>)(frame=> { try { original(frame); } catch(Exception e) { File.AppendAllText(Output,"PRESENT FAILURE "+e+Environment.NewLine); throw; } }));

        logic.frameProduced += frame => { foreach(var c in frame.commands) if(c.battleVisual!=null) commands.Add(c.battleVisual); };
        for(int index=1;index<=previews.Count;index++)
        {
            var expected=previews[index%previews.Count];
            var old=view;
            Require(world.RequestWeaponSwitch(),"switch "+expected.name);
            deadline=Time.realtimeSinceStartup+60;
            while(view==old && Time.realtimeSinceStartup<deadline)
            {
                yield return null;
                view=(Transform)typeof(HomeWorld).GetField("actorView",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
            }
            Require(view!=old,"model loaded "+expected.name);
            if(expected.name!="Bow" && expected.name!="MagicWand") continue;
            foreach(var skill in logic.actor.GetSkills()) skill.remainingCooldown=f64.Zero;
            commands.Clear();
            Require(world.RequestSkillSlot(0),"remote skill accepted "+expected.name);
            deadline=Time.realtimeSinceStartup+5;
            while(!commands.Any(c=>c.kind==BattleVisualKind.Bullet) && Time.realtimeSinceStartup<deadline) yield return null;
            var bullet=commands.First(c=>c.kind==BattleVisualKind.Bullet);
            Require(bullet.targetActorId==0,"no-target launch "+expected.name);
            var visualRoot=UnityEngine.Object.FindObjectsOfType<Transform>().Single(t=>t.name=="BattleVisual_"+bullet.visualId);
            var prefabRoot=visualRoot.GetChild(0);
            var flight=bullet.targetPosition-bullet.position;
            var flightDirection=new Vector3(flight.X.Float,flight.Y.Float,flight.Z.Float).normalized;
            Require(Vector3.Dot(prefabRoot.forward,flightDirection)>.999f,"projectile forward agrees with flight "+expected.name);
            Require(Quaternion.Angle(prefabRoot.localRotation,Quaternion.identity)<.01f,"prefab root rotation replaced, not compounded");

            Require(UnityEngine.Object.FindObjectsOfType<Transform>().Any(t=>t.name=="BattleVisual_"+bullet.visualId),"rendered projectile exists "+expected.name);
            yield return new WaitForSecondsRealtime(.12f);
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261209-projectile-direction/"+expected.name+".png"));
            deadline=Time.realtimeSinceStartup+5;
            while(!commands.Any(c=>c.kind==BattleVisualKind.Stop && c.visualId==bullet.visualId) && Time.realtimeSinceStartup<deadline) yield return null;
            var moves=commands.Where(c=>c.kind==BattleVisualKind.MoveBullet && c.visualId==bullet.visualId).ToArray();
            Require(moves.Length>2,"logic advances flight "+expected.name);
            Require(commands.Any(c=>c.kind==BattleVisualKind.Stop && c.visualId==bullet.visualId && !c.impacted),"no-target flight completes without fake hit "+expected.name);
            if(expected.name=="MagicWand") Require(moves.Max(c=>c.position.Y.Double)>bullet.position.Y.Double+.1,"gravity arc rises above start");
            else Require(moves.All(c=>c.position.Y==bullet.position.Y),"arrow stays straight");
            yield return new WaitForSecondsRealtime(2);
            if(expected.name=="Bow")
            {
                Oathx.Battle.Render.ActorShape enemyShape=null;
                Oathx.Battle.Render.ActorShapeFactory.LoadAsync(hero.GetAvatar(),view.parent,loaded=> { enemyShape=loaded; return true; },e=> { throw e; });
                deadline=Time.realtimeSinceStartup+30;
                while(enemyShape==null && Time.realtimeSinceStartup<deadline) yield return null;
                Require(enemyShape!=null,"target shape loaded");
                world.displayWorld.AddShape(900,enemyShape);
                var enemy=logic.AddActor(1,900,logic.actor.campId+1);
                enemy.ApplyProperties(logic.actor.CopyProperties());
                var targetPoint=logic.position+F64Vector3D.FromRaw(0,0,f64.FromInt(5).Raw);
                typeof(VirtualWorld).GetMethod("SetActorPosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(logic,new object[]{900,targetPoint});
                typeof(VirtualWorld).GetMethod("EmitCommand",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(logic,new object[]{RenderCommand.CreatePose(900,targetPoint,F64Vector3D.FromRaw(0,0,f64.One.Raw))});
                yield return null;
                var hp=enemy.GetPropertyValue((int)UnitProperty.Hp);
                commands.Clear();
                foreach(var skill in logic.actor.GetSkills()) skill.remainingCooldown=f64.Zero;
                animator=view.GetComponentInChildren<Animator>();
                animator.enabled=false;
                Require(world.RequestSkillSlot(0),"targeted cast with Animator disabled");
                yield return new WaitForSecondsRealtime(.2f);
                Require(!commands.Any(c=>c.kind==BattleVisualKind.Bullet),"no arrow before logical hit frame");
                deadline=Time.realtimeSinceStartup+5;
                while(!commands.Any(c=>c.kind==BattleVisualKind.Stop && c.impacted) && Time.realtimeSinceStartup<deadline) yield return null;
                var impact=commands.First(c=>c.kind==BattleVisualKind.Stop && c.impacted);
                Require(impact.targetActorId==900,"actual target in impact command");
                Require(F64Vector3D.Distance(impact.position,targetPoint)<f64.One,"impact near target, not world origin");
                Require(enemy.GetPropertyValue((int)UnitProperty.Hp)<hp,"flight hit applies damage without Animator");
                Require(UnityEngine.Object.FindObjectsOfType<Transform>().Any(t=>t.name=="BattleParticle" && Vector3.Distance(t.position,enemyShape.transform.position)<3),"impact particles at target");
                animator.enabled=true;
                logic.DestroyActor(900);
                yield return new WaitForSecondsRealtime(2);
            }

        }
        Require(JsonConvert.SerializeObject(hero.Capture())==before,"preview leaves saved hero unchanged");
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











