using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using Newtonsoft.Json;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
[InitializeOnLoad]
public static class FacilityVisibilityProbe
{
    static FacilityVisibilityProbe(){EditorApplication.update+=Run;}
    static void Run()
    {
        const string marker="Library/FacilityVisibilityProbe.request";
        if(!File.Exists(marker)||EditorApplication.isCompiling||EditorApplication.isPlaying)return;
        var coordinates=File.ReadAllText(marker).Split(',');
        var candidate=new Vector3(float.Parse(coordinates[0],System.Globalization.CultureInfo.InvariantCulture),0,float.Parse(coordinates[1],System.Globalization.CultureInfo.InvariantCulture));
        File.Delete(marker);
        string output="../runs/20261210-npc-visibility";Directory.CreateDirectory(output);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        var map=AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset").CreateMap();
        var config=JsonConvert.DeserializeObject<Config.FacilityConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FacilityConfig.bytes"));
        string report="";
        foreach(var f in config.data.Values)
        {
            var p=f.ID==3?candidate:new Vector3(f.X,f.Y,f.Z);
            var npc=GameObject.CreatePrimitive(PrimitiveType.Capsule);npc.transform.position=p+Vector3.up;
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=Color.cyan;npc.GetComponent<Renderer>().sharedMaterial=mat;
            var go=new GameObject("VisibilityCamera");var cam=go.AddComponent<Camera>();
            cam.transform.rotation=Quaternion.Euler(35,-135,0);cam.transform.position=p+Vector3.up-cam.transform.forward*32;
            cam.orthographic=true;cam.orthographicSize=9;
            var rt=new RenderTexture(900,900,24);cam.targetTexture=rt;cam.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
            var img=new Texture2D(900,900,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,900,900),0,0);img.Apply();
            File.WriteAllBytes(output+"/facility-"+f.ID+".png",img.EncodeToPNG());
            bool walkable=true;
            foreach(var d in new[]{Vector3.zero,Vector3.left,Vector3.right,Vector3.forward,Vector3.back})
            {
                var q=p+d*.65f;
                if(!map.TryWorldToCell(new F64Vector3D(f64.FromFloat(q.x),f64.Zero,f64.FromFloat(q.z)),out var x,out var z)||!map.IsWalkable(x,z))walkable=false;
            }
            report+=f.ID+" "+p+" clearance="+walkable+"\n";
            RenderTexture.active=previous;Object.DestroyImmediate(img);Object.DestroyImmediate(go);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(npc);Object.DestroyImmediate(mat);
        }
        File.WriteAllText(output+"/points.txt",report);EditorSceneManager.CloseScene(scene,true);
    }
}
