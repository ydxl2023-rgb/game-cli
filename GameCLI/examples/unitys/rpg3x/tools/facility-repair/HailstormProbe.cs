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
public static class HailstormProbe
{
    const string output="../runs/20261211-hailstorm/";
    static LocalServer server;
    static HailstormProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/HailstormProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/HailstormProbe.request").Trim();File.Delete("Library/HailstormProbe.request");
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
        Require(db.StudySkill(1,16001)!=null,"learn environmental skill in isolated SQL");
        XNetRpc.BindSession(XRpcType.Http,new XLocalSession(server));XNetRpc.BindSession(XRpcType.Tcp,new XLocalSession(server));Login();
        deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var world=(HomeWorld)typeof(HomeSystem).GetField("world",flags).GetValue(XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>());
        var logic=(HomeVirtualWorld)world.virtualWorld;
        logic.skillRequested += (id,result) => File.AppendAllText(output+"progress.txt",id+" "+result+"\n");
        world.failed += error => File.AppendAllText(output+"result.txt","WORLD FAILURE "+error+"\n");
        var weaponMethod=typeof(HomeWorld).GetMethod("GetWeaponCondition",flags,null,Type.EmptyTypes,null);
        while((SkillCastCondition)weaponMethod.Invoke(world,null)!=SkillCastCondition.Staff)
        {
            Require(world.RequestWeaponSwitch(),"switch weapon toward staff");
            yield return new WaitForSecondsRealtime(1);
        }
        logic.Pause();world.displayWorld.Pause();
        Require(logic.actor.TryGetSkill(16001,out var owned),"learned skill installed on actor");
        var skill=(ActorSkill)owned;
        Require(skill.castCondition==SkillCastCondition.Staff,"configured staff condition");
        Require(skill.timeline.duration==f64.FromInt(3),"three-second logical timeline");
        Require(!skill.autoCast && skill.castMode==SkillCastMode.Channel && skill.targetMode==SkillTargetMode.Point,"manual channel point configuration");
        Require(skill.animation=="Magic1","legacy fire-rain looping animation selected");
        Require(logic.TryCastSkill(16001)==SkillCastResult.Unavailable,"point skill requires explicit coordinate");
        int completions=0;
        logic.fireExtinguished+=(facility,id,duration)=>{completions++;};
        var center=logic.position;
        logic.SetFireTarget(3,16001,center);
        logic.SetPlayerWeapon(SkillCastCondition.SwordShield);
        logic.SetEnvironmentTarget(16001,center);
        Require(logic.TryCastSkill(16001)==SkillCastResult.ConditionNotMet,"non-staff rejected");
        Require(skill.remainingCooldown==f64.Zero,"rejected cast does not consume cooldown");
        logic.SetEnvironmentTarget(16001,center);
        Require(logic.TryCastSkill(16001,true)==SkillCastResult.ConditionNotMet,"forced cast cannot bypass staff condition");
        Require(!logic.SetEnvironmentTarget(16001,new F64Vector3D(center.X+f64.FromInt(13),center.Y,center.Z)),"outside cast range rejected");
        logic.SetPlayerWeapon(SkillCastCondition.Staff);
        Require(logic.SetEnvironmentTarget(16001,center),"valid ground target");
        Require(logic.TryCastSkill(16001)==SkillCastResult.Accepted,"staff accepted");
        for(int i=0;i<20;i++)logic.actor.Update(f64.FromFloat(0.05f));
        logic.actor.InterruptSkill();
        Require(completions==0,"interruption does not extinguish");
        skill.remainingCooldown=f64.Zero;
        logic.SetFireTarget(3,16001,new F64Vector3D(center.X+f64.FromInt(20),center.Y,center.Z));
        logic.SetEnvironmentTarget(16001,center);
        Require(logic.TryCastSkill(16001)==SkillCastResult.Accepted,"out-of-area test cast accepted");
        for(int i=0;i<61;i++)logic.actor.Update(f64.FromFloat(0.05f));
        Require(completions==0,"outside radius does not extinguish");
        skill.remainingCooldown=f64.Zero;
        logic.SetFireTarget(3,16001,center);
        logic.SetEnvironmentTarget(16001,center);
        Require(logic.TryCastSkill(16001)==SkillCastResult.Accepted,"in-area cast accepted");
        logic.SetEnvironmentTarget(16001,new F64Vector3D(center.X+f64.FromInt(8),center.Y,center.Z));
        Require(logic.TryCastSkill(16001)==SkillCastResult.Unavailable,"repeat rejected without moving active area");
        for(int i=0;i<59;i++)logic.actor.Update(f64.FromFloat(0.05f));
        Require(completions==0,"cannot finish before three seconds");
        for(int i=0;i<2;i++)logic.actor.Update(f64.FromFloat(0.05f));
        Require(completions==1,"logical hit extinguishes exactly once");
        skill.remainingCooldown=f64.Zero;
        logic.SetPlayerWeapon(SkillCastCondition.Staff);
        logic.Run();world.displayWorld.Run();
        var master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(world.GuideTask(59001),"learned task guide accepted");
        deadline=Time.realtimeSinceStartup+15;
        while(master.tasks.GetCurrentTask().taskId==59001&&Time.realtimeSinceStartup<deadline)yield return null;
        Require(master.tasks.GetCurrentTask().taskId==59002,"learning task persisted and advanced");
        int[] taskIds={59002,59003,59004};
        int[] facilities={3,1,2};
        for(int index=0;index<taskIds.Length;index++)
        {
            int taskId=taskIds[index],facility=facilities[index];
            yield return new WaitForSecondsRealtime(0.5f);
            Require(world.GuideTask(taskId),"navigate to fire "+facility+" state="+world.state+" logic="+logic.state+" pos="+logic.position.X.Float+","+logic.position.Z.Float+" hp="+logic.actor.GetPropertyValue((int)UnitProperty.Hp));
            var near=typeof(HomeWorld).GetMethod("IsNearFacility",flags);
            deadline=Time.realtimeSinceStartup+100;
            while(!(bool)near.Invoke(world,new object[]{Config.Excel.facilityConfig[facility]})&&Time.realtimeSinceStartup<deadline)yield return null;
            Require((bool)near.Invoke(world,new object[]{Config.Excel.facilityConfig[facility]}),"arrived at fire "+facility);
            if(index==0)
            {
                Require((SkillCastCondition)weaponMethod.Invoke(world,null)==SkillCastCondition.Staff,"staff appearance installed");
                deadline=Time.realtimeSinceStartup+20;
                while(typeof(HomeWorld).GetField("weaponLoading",flags).GetValue(world)!=null&&Time.realtimeSinceStartup<deadline)yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
                int automatic=0;
                Action<int,F64Vector3D> countCast=(id,p)=>automatic++;
                logic.environmentStarted+=countCast;
                yield return new WaitForSecondsRealtime(7);
                Require(automatic==0,"idle staff never automatically casts hailstorm");
                logic.environmentStarted-=countCast;
                var freePoint=new Vector3(logic.position.X.Float+1,logic.position.Y.Float,logic.position.Z.Float);
                F64Vector3D freeCenter=F64Vector3D.Zero;
                Action<int,F64Vector3D> freeObserve=(id,p)=>freeCenter=p;
                logic.environmentStarted+=freeObserve;
                Require(world.RequestSkillAtPoint(16001,freePoint),"free ground point cast accepted without target actor");
                yield return new WaitForSecondsRealtime(0.5f);
                Require(Mathf.Abs(freeCenter.X.Float-freePoint.x)<0.001f && Mathf.Abs(freeCenter.Z.Float-freePoint.z)<0.001f,"point cast is not redirected to task building");
                var stationary=logic.position;
                Require(!world.RequestSkillAtPoint(16001,freePoint),"repeat input does not restart channel");
                yield return new WaitForSecondsRealtime(0.6f);
                Require(logic.position.X==stationary.X && logic.position.Z==stationary.Z,"channel holds actor position");
                Require(logic.actor.currentSkillExecution!=null,"channel remains active beyond animation cycle");
                var actorView=(Transform)typeof(HomeWorld).GetField("actorView",flags).GetValue(world);
                var animation=actorView.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
                var animator=actorView.GetComponentInChildren<Animator>();
                Require(animation.IsName("Magic1") && animator.GetCurrentAnimatorClipInfo(0).All(c=>c.clip.isLooping),"fire-rain looping clip active during channel");
                var bones=animator.GetComponentsInChildren<Transform>();
                var rotations=bones.Select(b=>b.localRotation).ToArray();
                yield return new WaitForSecondsRealtime(0.2f);
                Require(bones.Where((bone,i)=>Quaternion.Angle(rotations[i],bone.localRotation)>0.05f).Any(),"channel bones keep animating after first cycle");
                logic.SetMoveDirection(new F64Vector3D(f64.One,f64.Zero,f64.Zero));
                yield return new WaitForSecondsRealtime(0.15f);
                Require(logic.actor.currentSkillExecution==null || logic.actor.currentSkillExecution.skillId!=16001,"movement cancels channel");
                logic.SetMoveDirection(F64Vector3D.Zero);world.StopMove();
                var cancelledWeather=(GameObject)typeof(HomeDisplayWorld).GetField("environmentView",flags).GetValue(world.displayWorld);
                Require(cancelledWeather.GetComponentsInChildren<ParticleSystem>().All(p=>!p.isEmitting),"movement stops weather emission");
                Require(master.tasks.GetCurrentTask().taskId==taskId,"cancelled channel does not finish fire task");
                logic.environmentStarted-=freeObserve;
            }
            deadline=Time.realtimeSinceStartup+15;
            while(logic.actor.TryGetSkill(16001,out var current)&&current.remainingCooldown>f64.Zero&&Time.realtimeSinceStartup<deadline)yield return null;
            F64Vector3D observedCenter = F64Vector3D.Zero;
            System.Action<int,F64Vector3D> observe = (id,point) => observedCenter=point;
            logic.environmentStarted += observe;
            File.AppendAllText(output+"progress.txt", "fire="+typeof(HomeVirtualWorld).GetField("fireFacility",flags).GetValue(logic)
                +" point="+Newtonsoft.Json.JsonConvert.SerializeObject(typeof(HomeVirtualWorld).GetField("firePosition",flags).GetValue(logic))
                +" position="+Newtonsoft.Json.JsonConvert.SerializeObject(logic.position)+"\n");
            Require(world.RepairFacility(facility),"fire button queues building point "+facility);
            yield return new WaitForSecondsRealtime(1);
            if(index==0)
            {
                logic.Pause();world.displayWorld.Pause();
                var weather=(GameObject)typeof(HomeDisplayWorld).GetField("environmentView",flags).GetValue(world.displayWorld);
                var particles=weather.GetComponentsInChildren<ParticleSystem>();
                var elapsed=logic.actor.currentSkillExecution.elapsed;
                float particleTime=particles[0].time;
                yield return new WaitForSecondsRealtime(0.3f);
                Require(logic.actor.currentSkillExecution.elapsed==elapsed,"pause freezes logical channel");
                Require(Mathf.Abs(particles[0].time-particleTime)<0.001f,"pause freezes weather particles");
                logic.Run();world.displayWorld.Run();
            }
            var expected=((HomeDisplayWorld)world.displayWorld).GetFirePosition(facility);
            Require(Mathf.Abs(observedCenter.X.Float-expected.x)<0.001f
                && Mathf.Abs(observedCenter.Z.Float-expected.z)<0.001f,"task button cast centered on building "+facility);
            logic.environmentStarted -= observe;
            Capture(UnityEngine.Object.FindObjectOfType<HomeCamera>().GetComponent<Camera>(),index);
            deadline=Time.realtimeSinceStartup+20;
            while(master.tasks.GetCurrentTask().taskId==taskId&&Time.realtimeSinceStartup<deadline)yield return null;
            Require(master.tasks.GetCurrentTask().taskId!=taskId,"fire task completed "+taskId);
            Require((long)sql.Scalar("SELECT claimed FROM master_tasks WHERE task_id=?",taskId)==1,"fire task saved "+taskId);
        }
        Require(master.tasks.GetCurrentTask().taskId==59005,"rescue follows extinguishing");
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while(hud&&Time.realtimeSinceStartup<deadline)yield return null;
        while(!UnityEngine.Object.FindObjectOfType<UILogin>()&&Time.realtimeSinceStartup<deadline)yield return null;
        Login();deadline=Time.realtimeSinceStartup+90;
        while((!UnityEngine.Object.FindObjectOfType<UIHome>()||UnityEngine.Object.FindObjectOfType<UILogin>())&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(1);
        master=XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(master.tasks.GetCurrentTask().taskId==59005,"relogin preserves fire progression");
        Require((long)sql.Scalar("SELECT level FROM hero_ranks WHERE hero_id=1 AND kind=0 AND id=16001")==1,"learned skill persisted");
        Capture(UnityEngine.Object.FindObjectOfType<HomeCamera>().GetComponent<Camera>(),3);
        hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        XPluginUtility.FireEvent(new ReturnToLogin());deadline=Time.realtimeSinceStartup+45;
        while(hud&&Time.realtimeSinceStartup<deadline)yield return null;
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

