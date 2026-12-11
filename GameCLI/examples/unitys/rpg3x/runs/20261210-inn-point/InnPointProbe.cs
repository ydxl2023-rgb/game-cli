using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class InnPointProbe
{
    static InnPointProbe(){EditorApplication.update+=Run;}
    static void Run()
    {
        if(!File.Exists("Library/InnPointProbe.request")||EditorApplication.isCompiling||EditorApplication.isPlaying)return;
        File.Delete("Library/InnPointProbe.request");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        var go=new GameObject("ProbeCamera"); var camera=go.AddComponent<Camera>();
        var center=new Vector3(-16.62f,0,-9.43f);
        camera.transform.position=center+new Vector3(22,30,28);
        camera.transform.LookAt(center);camera.orthographic=true;camera.orthographicSize=17;
        var map=AssetDatabase.LoadAssetAtPath<Oathx.Pathfinder.GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset").CreateMap();
        var points=new[]{new Vector3(-10.3067894f,0,-9.33834648f),new Vector3(-11f,0,-4f)};
        var marks=new System.Collections.Generic.List<GameObject>();
        string report="";
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i]; var marker=GameObject.CreatePrimitive(PrimitiveType.Capsule);marker.transform.position=p+Vector3.up;
            marker.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));marker.GetComponent<Renderer>().sharedMaterial.color=i==0?Color.red:Color.cyan;marks.Add(marker);
            map.TryWorldToCell(new Oathx.Battle.Maths.F64Vector3D(Oathx.Battle.Maths.f64.FromFloat(p.x),Oathx.Battle.Maths.f64.Zero,Oathx.Battle.Maths.f64.FromFloat(p.z)),out var x,out var z);
            report+=p+" walkable="+map.IsWalkable(x,z)+"\n";
        }
        var texture=new RenderTexture(1000,1000,24);camera.targetTexture=texture;camera.Render();
        var previous=RenderTexture.active;RenderTexture.active=texture;
        var image=new Texture2D(1000,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1000,1000),0,0);image.Apply();
        Directory.CreateDirectory("../runs/20261210-inn-point");File.WriteAllBytes("../runs/20261210-inn-point/inn.png",image.EncodeToPNG());
        var roots=scene.GetRootGameObjects();
        File.WriteAllText("../runs/20261210-inn-point/cameras.txt",string.Join("\n",roots.SelectMany(r=>r.GetComponentsInChildren<Camera>()).Select(c=>c.name+" "+c.transform.position+" "+c.transform.eulerAngles)));
        File.WriteAllText("../runs/20261210-inn-point/points.txt",report);
        foreach(var marker in marks){Object.DestroyImmediate(marker.GetComponent<Renderer>().sharedMaterial);Object.DestroyImmediate(marker);}
        RenderTexture.active=previous;Object.DestroyImmediate(image);Object.DestroyImmediate(go);texture.Release();Object.DestroyImmediate(texture);
        EditorSceneManager.CloseScene(scene,true);
    }
}
