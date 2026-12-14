using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using Oathx.Core;
using Oathx.Battle.Render;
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
public static class WarbandProbe
{
    const string output="../runs/20261214-warband/";

    static WarbandProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        if(!File.Exists("Library/WarbandProbe.request")||EditorApplication.isCompiling)return;
        var action=File.ReadAllText("Library/WarbandProbe.request").Trim();File.Delete("Library/WarbandProbe.request");
        if(action=="setup")
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
            AssetDatabase.Refresh();
            return;
        }
        XCoroutine.Run(Guard(Verify()));
    }
    static IEnumerator Guard(IEnumerator routine)
    {
        while(true){bool more;try{more=routine.MoveNext();}catch(Exception e){File.AppendAllText(output+"result.txt","FAIL "+e);Debug.LogException(e);yield break;}if(!more)yield break;yield return routine.Current;}
    }
    static void Require(bool value,string text){if(!value)throw new Exception(text);File.AppendAllText(output+"result.txt","PASS "+text+"\n");}
    static IEnumerator Verify()
    {
        Application.runInBackground=true;
        File.WriteAllText(output+"result.txt","RUNNING\n");
        while(!UnityEngine.Object.FindObjectOfType<UILogin>())yield return null;
        var root=new GameObject("WarbandVerification");
        var type=typeof(WorldEventConfiguration).GetNestedType("ConfiguredMonster",BindingFlags.NonPublic);
        for(int id=28013; id<=28020; id++)
        {
            var c=Config.Excel.characterConfig[id];
            var avatar=WorldEventConfiguration.BuildAvatar(id);
            ActorShape shape=null;
            Exception failure=null;
            yield return ActorShapeFactory.LoadAsync(avatar,root.transform,value=>{shape=value;return true;},e=>failure=e);
            if(failure!=null)throw failure;
            Require(shape!=null,"loaded "+id+" "+CommonText.GetLegacy(c.Name));
            var unit=(UnitEntity)Activator.CreateInstance(type,new object[]{id});
            var entry=WorldEventConfiguration.BuildCombatant(unit,shape);
            Require(entry.skills.Count==1&&entry.skills[0].skill.timeline!=null&&entry.detectionRadius>f64.Zero,"combat "+id);
            unit.Destroy();
            shape.SetPosition(new Vector3((id-28013)%4*3,0,(id-28013)/4*4));
            var anim=shape.transform.GetComponentInChildren<Animator>();
            anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var skin=shape.transform.GetComponentInChildren<SkinnedMeshRenderer>();
            Require(skin.sharedMaterials.All(m=>m&&m.shader.isSupported),"materials "+id);
            var mesh=new Mesh();
            shape.Play("Idle");
            anim.Update(0.1f);
            skin.BakeMesh(mesh);
            var verts=mesh.vertices.Select(p=>skin.transform.TransformDirection(p)).ToArray();
            var height=verts.Max(p=>p.y)-verts.Min(p=>p.y);
            File.AppendAllText(output+"result.txt",id+" bounds "+skin.bounds.size+" scales "+skin.transform.lossyScale+" verts "+height+" local "+mesh.bounds.size+"\n");
            Require(height>0.7f&&height<3f&&skin.bounds.size.y<6f,"idle height "+id+" "+height);
            shape.PlaySkill(1,"Attack1",1);
            anim.Update(0.01f);
            anim.Update((float)shape.skillPresentations[0].duration*0.4f);
            skin.BakeMesh(mesh);
            var pose=mesh.vertices.Select(p=>skin.transform.TransformDirection(p)).ToArray();
            Require(verts.Zip(pose,Vector3.Distance).Max()>0.01f,"animated "+id);
            var live=skin.sharedMaterial;
            var visible=live.GetTexture("_EmissionMap");
            shape.PlayDeath();
            var death=skin.sharedMaterial;
            Require(visible && death!=live && death.GetTexture("_MainTex")==visible,"death texture "+id);
            Require(death.GetTextureScale("_MainTex")==live.GetTextureScale("_EmissionMap")
                && death.GetTextureOffset("_MainTex")==live.GetTextureOffset("_EmissionMap"),"UV "+id);
            anim.Update(0.02f);
            Require(anim.GetCurrentAnimatorStateInfo(0).IsName("Dead"),"death "+id);
            anim.Update(0.65f);
            shape.Update(3f,1);
            Require(Mathf.Approximately(death.GetFloat("_Clip"),0.25f)&&death.GetTexture("_MainTex")==visible,"mid dissolve "+id);
            shape.Update(3f,1);
            Require(!shape.transform.gameObject.activeSelf && live.GetTexture("_EmissionMap")==visible,"complete "+id);
            UnityEngine.Object.Destroy(mesh);
            shape.Dispose();
            yield return null;
        }
        UnityEngine.Object.Destroy(root);
        Require(true,"ALL");
    }
}
