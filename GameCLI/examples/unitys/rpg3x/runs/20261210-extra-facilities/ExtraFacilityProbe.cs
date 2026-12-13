using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class ExtraFacilityProbe
{
    static ExtraFacilityProbe(){EditorApplication.update+=Check;}
    static void Check()
    {
        const string marker="Library/ExtraFacilityProbe.request";
        if(!File.Exists(marker)||EditorApplication.isCompiling||EditorApplication.isPlaying)return;
        var action=File.ReadAllText(marker).Trim();File.Delete(marker);
        try{Run(action);}catch(Exception error){Debug.LogException(error);}
    }
    static object V(Vector3 p){return new{x=p.x,y=p.y,z=p.z};}
    static string PathOf(Transform t){return t.parent?PathOf(t.parent)+"/"+t.name:t.name;}
    static void Run(string action)
    {
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        var selected=all.Where(t=>t.name=="rubble_building-60016-6034b8473a1e7dfc69d3"||t.name=="wellrim").ToArray();
        var output="../runs/20261210-extra-facilities";Directory.CreateDirectory(output);
        var results=selected.Select(t=>
        {
            var renderers=t.GetComponentsInChildren<Renderer>(true).Where(r=>(r.hideFlags&HideFlags.DontSaveInEditor)==0).ToArray();
            var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            return new{path=PathOf(t),position=V(t.position),center=V(bounds.center),size=V(bounds.size),nodes=t.GetComponentsInChildren<Transform>(true).Where(n=>n.name.ToLower().Contains("npc")).Select(n=>new{path=PathOf(n),position=V(n.position),yaw=n.eulerAngles.y,anchor=n.GetComponent<FacilityNpcAnchor>()?n.GetComponent<FacilityNpcAnchor>().id:0}).ToArray()};
        }).ToArray();
        File.WriteAllText(output+"/inventory.json",JsonConvert.SerializeObject(results,Formatting.Indented,new JsonSerializerSettings{ReferenceLoopHandling=ReferenceLoopHandling.Ignore}));
        if(action=="preview")
        {
            var map=AssetDatabase.LoadAssetAtPath<Oathx.Pathfinder.GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset").CreateMap();
            string report="";
            foreach(var t in selected)
            {
                var p=t.name=="wellrim"?new Vector3(-14,0,18):new Vector3(-9,0,38);
                bool clear=true;
                foreach(var d in new[]{Vector3.zero,Vector3.left,Vector3.right,Vector3.forward,Vector3.back})
                {
                    var q=p+d*.65f;
                    if(!map.TryWorldToCell(new Oathx.Battle.Maths.F64Vector3D(Oathx.Battle.Maths.f64.FromFloat(q.x),Oathx.Battle.Maths.f64.Zero,Oathx.Battle.Maths.f64.FromFloat(q.z)),out var x,out var z)||!map.IsWalkable(x,z))clear=false;
                }
                report+=t.name+" "+p+" clear="+clear+"\n";
                var npc=GameObject.CreatePrimitive(PrimitiveType.Capsule);npc.transform.position=p+Vector3.up;
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=Color.cyan;npc.GetComponent<Renderer>().sharedMaterial=mat;
                var go=new GameObject("ProbeCamera");var camera=go.AddComponent<Camera>();camera.transform.rotation=Quaternion.Euler(35,-135,0);camera.transform.position=p+Vector3.up-camera.transform.forward*30;
                camera.orthographic=true;camera.orthographicSize=8;var rt=new RenderTexture(800,800,24);camera.targetTexture=rt;camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
                var image=new Texture2D(800,800,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,800,800),0,0);image.Apply();File.WriteAllBytes(output+"/"+t.name+".png",image.EncodeToPNG());
                RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(go);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(npc);UnityEngine.Object.DestroyImmediate(mat);
            }
            File.WriteAllText(output+"/points.txt",report);
        }
        if(action=="move")
        {
            var buildings=all.Single(t=>PathOf(t)=="HomeWorldGeometry/Buildings");
            var rubble=selected.Single(t=>t.name.StartsWith("rubble_"));var old=rubble.localToWorldMatrix;
            var group=rubble.parent;
            Undo.SetTransformParent(rubble,buildings,"Make rubble interactive");
            if(old!=rubble.localToWorldMatrix)throw new Exception("World transform changed");
            if(group.childCount==0)Undo.DestroyObjectImmediate(group.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        if(action=="install")
        {
            var window=EditorWindow.GetWindow<FacilityNpcEditorWindow>();window.CreateAnchors();
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(output+"/anchors.json",JsonConvert.SerializeObject(FacilityNpcEditorWindow.GetAnchors().Select(a=>new{id=a.id,position=V(a.transform.position),yaw=a.transform.eulerAngles.y,path=PathOf(a.transform)}),Formatting.Indented));
            window.Close();EditorSceneManager.CloseScene(scene,true);
        }
    }
}
