using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Newtonsoft.Json;
using Object=UnityEngine.Object;

[InitializeOnLoad]
static class WildAudit
{
    const string folder = "Assets/Models/Wilds/";
    const string work = "Library/GuardWork/";
    static WildAudit(){EditorApplication.update+=Run;}
    class Model{public Vector3[] vertices;public Color32[] colors;public int[] triangles;}
    class Spot{public string kind;public int x,z,r,yaw,id;public float scale;}
    static void Log(string line)=>File.AppendAllText(work+"wild.log",line+"\n");
    static Transform Child(Transform parent,string name){
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    static void Attach(Transform tr,Mesh mesh,Material mat,bool batch=true){
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var view=tr.gameObject.AddComponent<MeshRenderer>();
        view.sharedMaterial=mat;view.shadowCastingMode=ShadowCastingMode.Off;
        if(batch)GameObjectUtility.SetStaticEditorFlags(tr.gameObject,StaticEditorFlags.BatchingStatic);
    }
    static void SaveMesh(Mesh m,string name){
        var path=folder+name+".asset";
        var orig=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(orig){EditorUtility.CopySerialized(m,orig);EditorUtility.SetDirty(orig);AssetDatabase.SaveAssetIfDirty(orig);Object.DestroyImmediate(m);}
        else AssetDatabase.CreateAsset(m,path);
    }
    static void Make(Transform root){
        if(root.Find("GroundCover")||root.Find("Harvest"))throw new Exception("already placed");
        if(!AssetDatabase.IsValidFolder("Assets/Models/Wilds"))AssetDatabase.CreateFolder("Assets/Models","Wilds");
        foreach(var kv in JsonConvert.DeserializeObject<Dictionary<string,Model>>(File.ReadAllText(work+"wilds.json"))){
            var m=new Mesh{name=kv.Key,vertices=kv.Value.vertices,colors32=kv.Value.colors,triangles=kv.Value.triangles};
            m.RecalculateBounds();m.RecalculateNormals();SaveMesh(m,kv.Key);
        }
        var mat=AssetDatabase.LoadAssetAtPath<Material>(folder+"Wilds.mat");
        if(!mat){mat=new Material(Resources.Load<Shader>("HomeWeather/BerryBush"));AssetDatabase.CreateAsset(mat,folder+"Wilds.mat");}
        var spots=JsonConvert.DeserializeObject<Spot[]>(File.ReadAllText(work+"placement.json"));
        var ground=Child(root,"GroundCover");var herbs=Child(root,"Harvest");var ruins=Child(root,"Ruins");
        var bushes=Child(root,"Shrubs");var props=Child(root,"Landmarks");
        foreach(var group in spots.Where(x=>x.r==0).GroupBy(x=>(x.x/32)+"_"+(x.z/32))){
            var parts=group.Select(x=>new CombineInstance{mesh=AssetDatabase.LoadAssetAtPath<Mesh>(folder+x.kind+".asset"),
                transform=Matrix4x4.TRS(new Vector3(x.x*.5f+.25f,0,x.z*.5f+.25f),Quaternion.Euler(0,x.yaw,0),Vector3.one*x.scale)}).ToArray();
            string name="Cover_"+group.Key;
            var combined=new Mesh{name=name};combined.CombineMeshes(parts);combined.RecalculateBounds();SaveMesh(combined,name);
            Attach(Child(ground,name),AssetDatabase.LoadAssetAtPath<Mesh>(folder+name+".asset"),mat,false);
        }
        int i=0;
        foreach(var spot in spots.Where(x=>x.r>0)){
            var item=new Oathx.MapGen.MapPlacement{kind=spot.kind,point=new Oathx.MapGen.MapPoint(spot.x,spot.z),radius=spot.r,yaw=spot.yaw};
            if(spot.kind=="Deadwood"||spot.kind=="Grave")item.variant=i%3;
            if(spot.kind=="Bush")item.variant=i%3;
            var key=LevelEnvironment.Key(item);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(LevelEnvironment.Path(key));
            if(!mesh)throw new Exception(key);
            var layer=spot.id>=0?herbs:spot.kind=="Bush"?bushes:spot.kind.StartsWith("Ruined")||spot.kind=="FallenHall"||spot.kind=="BrokenArch"?ruins:props;
            var node=Child(layer,spot.kind+"_"+(++i));
            Attach(node,mesh,AssetDatabase.LoadAssetAtPath<Material>(LevelEnvironment.MaterialPath(key)),spot.id<0);
            if(spot.id<0){LevelEnvironment.Place(node.gameObject,mesh,item);continue;}
            node.position=LevelGround.Position(item.point);node.rotation=Quaternion.Euler(0,spot.yaw,0);
            var so=new SerializedObject(node.gameObject.AddComponent<LevelPlant>());
            so.FindProperty("resource").intValue=spot.id;
            if(spot.id==0){
                var fruit=Child(node,"Fruit");
                Attach(fruit,AssetDatabase.LoadAssetAtPath<Mesh>(folder+"BerryFruit.asset"),mat,false);
                so.FindProperty("fruit").objectReferenceValue=fruit.gameObject;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Log("cover "+ground.childCount+" harvest "+herbs.childCount+" ruins "+ruins.childCount+" bushes "+bushes.childCount+" landmarks "+props.childCount);
    }
    static void Render(string label,float x,float z,float size){
        var go=new GameObject("ChapterPhoto");go.hideFlags=HideFlags.HideAndDontSave;var cam=go.AddComponent<Camera>();
        var target=new RenderTexture(1024,1024,24);var prior=RenderTexture.active;
        cam.orthographic=true;cam.orthographicSize=size;cam.transform.rotation=Quaternion.Euler(size>60?90:52,0,0);
        cam.transform.position=new Vector3(x,0,z)-cam.transform.forward*140;cam.targetTexture=target;cam.farClipPlane=300;
        cam.Render();RenderTexture.active=target;
        var image=new Texture2D(1024,1024,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1024,1024),0,0);image.Apply();
        File.WriteAllBytes(work+label+".png",image.EncodeToPNG());
        RenderTexture.active=prior;cam.targetTexture=null;Object.DestroyImmediate(go);Object.DestroyImmediate(target);Object.DestroyImmediate(image);
    }
    static void Lite(Transform root){
        var mats=AssetDatabase.LoadAssetAtPath<Material>(folder+"Wilds.mat");
        foreach(var kv in JsonConvert.DeserializeObject<Dictionary<string,Model>>(File.ReadAllText(work+"wilds.json"))){
            if(!kv.Key.StartsWith("Oak")&&!kv.Key.StartsWith("Hedge")&&kv.Key!="Tuft")continue;
            var m=new Mesh{name=kv.Key,vertices=kv.Value.vertices,colors32=kv.Value.colors,triangles=kv.Value.triangles};
            m.RecalculateBounds();m.RecalculateNormals();SaveMesh(m,kv.Key);
        }
        var index=LevelEnvironment.ModelIndex();
        int count=0;
        foreach(var mf in root.GetComponentsInChildren<MeshFilter>()){
            var prev=mf.sharedMesh;
            if(!index.TryGetValue(AssetDatabase.GetAssetPath(prev),out var item))continue;
            if(item.kind!="Bush"&&(item.kind!="Tree"||item.variant>4))continue;
            var tr=mf.transform;
            var b=prev.bounds;var pivot=tr.TransformPoint(new Vector3(b.center.x,b.min.y,b.center.z));
            string model=item.kind=="Bush"?"Hedge"+(count%5):"Oak"+item.variant;
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(folder+model+".asset");
            mf.sharedMesh=mesh;mf.GetComponent<MeshRenderer>().sharedMaterial=mats;
            var nb=mesh.bounds;
            tr.localScale=Vector3.Scale(tr.localScale,new Vector3(b.size.x/nb.size.x,b.size.y/nb.size.y,b.size.z/nb.size.z));
            tr.position=pivot-tr.TransformVector(new Vector3(nb.center.x,nb.min.y,nb.center.z));
            count++;
        }
        Log("lighter meshes "+count);
        var ground=root.Find("GroundCover");
        var spots=JsonConvert.DeserializeObject<Spot[]>(File.ReadAllText(work+"placement.json"));
        var seed=new System.Random(846);
        foreach(var group in spots.Where(x=>x.r==0).GroupBy(x=>(x.x/32)+"_"+(x.z/32))){
            var parts=new List<CombineInstance>();
            foreach(var x in group){
                var pos=new Vector3(x.x*.5f+.25f,0,x.z*.5f+.25f);
                string key=x.kind=="Fern"&&x.yaw%2==0?"Tuft":x.kind;
                parts.Add(new CombineInstance{mesh=AssetDatabase.LoadAssetAtPath<Mesh>(folder+key+".asset"),transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,x.yaw,0),Vector3.one*x.scale*1.21f)});
                for(int i=0;i<3;i++){
                    var at=pos+Quaternion.Euler(0,x.yaw+120*i,0)*Vector3.right*(.75f+(float)seed.NextDouble()*.82f);
                    string extra=i==0&&x.kind=="Rushes"?"Rushes":i==0&&x.yaw%3==0?"Hedge1":"Tuft";
                    parts.Add(new CombineInstance{mesh=AssetDatabase.LoadAssetAtPath<Mesh>(folder+extra+".asset"),transform=Matrix4x4.TRS(at,Quaternion.Euler(0,x.yaw+i*40,0),Vector3.one*(.64f+(float)seed.NextDouble()*.75f))});
                }
            }
            string name="Cover_"+group.Key;
            var combined=new Mesh{name=name};combined.CombineMeshes(parts.ToArray());combined.RecalculateBounds();SaveMesh(combined,name);
        }
    }
    static void Run(){
        string trigger=work+"wild.request";if(!File.Exists(trigger)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
        string cmd=File.ReadAllText(trigger).Trim();File.Delete(trigger);
        try{
            if(cmd=="clean"){AssetDatabase.DeleteAsset("Assets/Editor/Level/WildAudit.cs");return;}
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=LevelGround.ScenePath(1))throw new Exception(scene.path);
            var root=scene.GetRootGameObjects().Single(x=>x.name==scene.name).transform;
            if(cmd=="create"){
                if(scene.isDirty)throw new Exception("unsaved changes");
                Make(root);Lite(root);
            }
            if(cmd=="lite"){Lite(root);cmd="save";}
            var route=LevelSceneAuthoring.Read(LevelRegionPlan.Load(1));
            Log("route objects="+route.terrain.objects.Count+" harvests="+route.harvests.Count);
            if(cmd=="create"||cmd=="save"){
                LevelMapGenWindow.Export(1);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new Exception("save failed");
            }
            var all=root.GetComponentsInChildren<MeshFilter>();
            Log("triangles "+all.Sum(m=>m.sharedMesh.GetIndexCount(0)/3L)+" renderers "+all.Length);
            Render("chapter-wild",64,64,65);Render("gate-wild",17,8,11);Render("town-wild",24,32,15);
            Render("arch-wild",36,15,9);Render("mines-wild",98,27,17);Render("camp-wild",94,83,14);
            Log("DONE");
        }catch(Exception ex){Log(ex.ToString());}
    }
}
