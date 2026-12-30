using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Build the original low-poly mine, bin and worker bindings for Home.</summary>
[InitializeOnLoad]
public static class MineBuilder
{
    const string root = "Assets/Models/GoldMine/";
    const string file = "Library/MineBuilder.request";
    const string output = "../runs/20261214-mine/";
    static readonly List<CombineInstance> shapes = new List<CombineInstance>();
    static readonly List<Rect> swatches = new List<Rect>();
    static Mesh stone;
    static Material material;
    static string report;

    static MineBuilder()
    {
        EditorApplication.update += Check;
    }

    private static void Check()
    {
        if (!File.Exists(file) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        File.Delete(file);
        Directory.CreateDirectory(output);
        report = "";

        try
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Home" || scene.isDirty)
                throw new Exception("Open clean Home");

            Build(scene);
            Physics.SyncTransforms();
            report += HomeTerrainSetup.BakeNavigation().ToString();
            EditorSceneManager.SaveScene(scene);
            report += " saved";
        }
        catch (Exception e)
        {
            report += e;
        }

        File.WriteAllText(output + "build.txt", report);
    }

    /// <summary>Use a small palette for all static and carried mine geometry.</summary>
    static void Palette()
    {
        var palette = new[] { "565469","736E82","90859A","413A4B","633720","98552D","CF8646","281E29","F49A11","FFCE32","FFF186","494153","AC7759","875032" };
        var tex = new Texture2D(16, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < palette.Length; i++)
        {
            ColorUtility.TryParseHtmlString("#" + palette[i],out var tint);
            tex.SetPixel(i,0,tint);
        }

        tex.Apply();
        Save(tex, "Palette.asset");
        material = AssetDatabase.LoadAssetAtPath<Material>(root+"Mine.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material,root+"Mine.mat");
        }

        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Palette.asset"));
        material.SetFloat("_Smoothness",0.05f);
        EditorUtility.SetDirty(material);

        var vertices = new List<Vector3>();
        var faces = new List<int>();
        for (int i = 0; i < 7; i++)
        {
            Vector3 Ring(int k, int row)
            {
                var a = Mathf.PI * 2 * k / 7 + row * 0.31f;
                var r = row == 0 ? 0.39f : row == 1 ? 0.52f : 0.32f;
                return new Vector3(Mathf.Cos(a)*r,row == 0 ? -0.48f : row == 1 ? 0.05f : 0.46f,Mathf.Sin(a)*r);
            }

            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                int n = vertices.Count;
                vertices.AddRange(new[]{a,b,c});
                faces.AddRange(new[]{n,n+1,n+2});
            }

            Face(Vector3.up*0.51f,Ring(i+1,2),Ring(i,2));
            Face(Vector3.down*0.5f,Ring(i,0),Ring(i+1,0));
            for (int j = 0; j < 2; j++)
            {
                Face(Ring(i,j),Ring(i,j+1),Ring(i+1,j));
                Face(Ring(i+1,j),Ring(i,j+1),Ring(i+1,j+1));
            }
        }

        stone = new Mesh { vertices=vertices.ToArray(),triangles=faces.ToArray() };
        stone.RecalculateNormals();
        stone.uv = new Vector2[vertices.Count];
    }

    static void Save(Object asset, string name)
    {
        var existing = AssetDatabase.LoadMainAssetAtPath(root+name);
        if (existing)
        {
            EditorUtility.CopySerialized(asset,existing);
            EditorUtility.SetDirty(existing);
        }
        else
            AssetDatabase.CreateAsset(asset,root+name);
    }

    static void Part(int color,float x,float y,float z,float w,float h,float d,float tilt=0,float yaw=0,bool rock=false)
    {
        var mesh = rock ? stone : Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var matrix = Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,tilt),new Vector3(w,h,d));
        shapes.Add(new CombineInstance { mesh=mesh,transform=matrix });
        swatches.Add(new Rect((color+0.5f)/16,0.5f,0,0));
    }

    static void Ore(float x,float y,float z,float r)
    {
        for (int i=0;i<7;i++)
        {
            float a=i*2.4f;
            Part(8+i%3,x+Mathf.Cos(a)*r*0.58f,y+0.12f*r*(i%3),z+Mathf.Sin(a)*r*0.5f,
                r*0.75f,r*(0.72f+0.21f*(i%3)),r*0.78f,i*23,i*71,true);
        }
    }

    static GameObject Finish(string name,Transform parent)
    {
        var mesh = new Mesh {name=name};
        mesh.CombineMeshes(shapes.ToArray());
        var uv = new List<Vector2>();

        for (int i=0;i<shapes.Count;i++)
            uv.AddRange(Enumerable.Repeat(swatches[i].position,shapes[i].mesh.vertexCount));

        mesh.uv=uv.ToArray();
        mesh.RecalculateBounds();
        Save(mesh,name+".asset");
        shapes.Clear();
        swatches.Clear();
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(root+name+".asset");
        var view=go.AddComponent<MeshRenderer>();
        view.sharedMaterial=material;
        view.shadowCastingMode=ShadowCastingMode.Off;
        return go;
    }

    /// <summary>Rock outcrop, supported adit, cart rails and exposed seams.</summary>
    static void Mine(Transform parent)
    {
        Part(0,0,1.35f,0.45f,5.7f,3.9f,4.7f,0,22,true);
        Part(1,-0.62f,2.45f,0.46f,3.55f,3.4f,3.6f,-11,32,true);
        Part(2,0.6f,2.28f,-0.65f,2.8f,2.5f,2.35f,8,78,true);
        for (int i=0;i<10;i++)
        {
            float a=i*0.48f-0.59f;
            Part(i%3,Mathf.Cos(a)*2.36f,0.61f,Mathf.Sin(a)*2.09f,1.85f,2.2f+i%3*0.45f,1.95f,i*17,i*19,true);
        }

        Part(7,0,1.1f,-2.05f,2.5f,2.2f,0.42f);
        for(int side=-1;side<=1;side+=2)
        {
            Part(5,1.14f*side,1.19f,-2.38f,0.36f,2.54f,0.46f,side*4);
            Part(4,1.19f*side,0.19f,-2.38f,0.46f,0.38f,0.56f);
            Part(6,0.85f*side,1.93f,-2.42f,0.24f,0.92f,0.36f,side*45);
            Part(5,0.72f*side,2.77f,-2.4f,1.96f,0.32f,0.68f,-side*24);
            Part(11,0.45f*side,0.13f,-2.86f,0.1f,0.12f,1.6f);
            Part(1,1.82f*side,0.48f,-1.84f,1.48f,1.44f,1.54f,14,12,true);
            Ore(1.83f*side,1.17f,-2.1f,0.57f);
        }

        Part(6,0,2.31f,-2.46f,3.18f,0.36f,0.51f);
        Part(8,0,2.62f,-2.77f,0.53f,0.53f,0.15f,45);
        Part(10,0,2.66f,-2.86f,0.31f,0.31f,0.06f,45);
        for (int i=0;i<4;i++)
            Part(4,0,0.05f,-2.2f-i*0.4f,1.38f,0.1f,0.18f);

        Ore(-0.68f,4.03f,0.19f,0.83f);
        Ore(1.53f,2.96f,0.03f,0.65f);
        Ore(-0.04f,0.3f,-3.2f,0.68f);
        var mine=Finish("GoldMine",parent);
        mine.transform.position=new Vector3(14.5f,0,17.5f);
        mine.transform.rotation=Quaternion.Euler(0,135,0);
        mine.layer=LayerMask.NameToLayer("HomeObstacle");
        var box=mine.AddComponent<BoxCollider>();
        box.center=new Vector3(0,1.9f,-0.15f);
        box.size=new Vector3(6.4f,3.8f,6.42f);
    }
    static AnimatorController Controller()
    {
        const string path=root+"Worker.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!controller)
        {
            controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine=controller.layers[0].stateMachine;
            void Clip(string phase,string file,float speed)
            {
                var motion=AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/Data/Monsters/Minion/Animations/Default/"+file+".fbx")
                    .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
                var state=machine.AddState(phase,new Vector3(300,50*machine.states.Length,0));
                state.motion=motion;
                state.speed=speed;
                state.iKOnFeet=false;
                report+=phase+" "+motion.length+" "+motion.frameRate+" loop "+motion.isLooping+"\n";
            }

            Clip("StartWork","Work_Start",1);
            Clip("Mining","Work_Routine",1);
            Clip("Pickup","Pickup",1);
            Clip("Carry","Walk",1.12f);
            Clip("Unload","Pickup",1);
            Clip("Walk","Walk",1.24f);
        }

        return controller;
    }

    static void Build(Scene scene)
    {
        var buildings=GameObject.Find("HomeWorldGeometry/Buildings").transform;
        var prior=buildings.Find("MiningStation");
        if (prior)
        {
            // Only refresh the mesh assets. Keep all authored transforms, bindings and overrides.
            Palette();
            var scratch = new GameObject("MineMeshPreview");
            try
            {
                Mine(scratch.transform);
            }
            finally
            {
                Object.DestroyImmediate(scratch);
            }

            return;
        }

        var station=new GameObject("MiningStation").transform;
        station.SetParent(buildings,false);
        station.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        if (!AssetDatabase.IsValidFolder("Assets/Models/GoldMine"))
            AssetDatabase.CreateFolder("Assets/Models","GoldMine");

        Palette();
        Mine(station);
        var mine=station.gameObject.AddComponent<HomeMineView>();
        var data=new SerializedObject(mine);
        void Bind(string field,Object value)
        {
            data.FindProperty(field).objectReferenceValue=value;
        }

        void Anchor(string field,float x,float z,float yaw)
        {
            var t=new GameObject(field).transform;
            t.SetParent(station,false);
            t.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
            Bind(field,t);
        }

        var mineModel = station.Find("GoldMine");
        Anchor("seam",11.5f,20.5f,135);
        var seam = station.Find("seam");
        seam.SetParent(mineModel,true);
        seam.rotation = Quaternion.LookRotation(mineModel.position - seam.position);
        var barrier = new GameObject("Barricade").transform;
        barrier.SetParent(mineModel, false);
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/VillageFence/Fence.mat");

        foreach (int side in new[] { -1, 1 })
        {
            var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(plank.GetComponent<Collider>());
            plank.name = "Plank";
            plank.transform.SetParent(barrier, false);
            plank.transform.localPosition = new Vector3(0, 1.17f, -2.78f + 0.07f * side);
            plank.transform.localRotation = Quaternion.Euler(0, 0, side * 27);
            plank.transform.localScale = new Vector3(3.04f, 0.33f, 0.13f);
            plank.GetComponent<Renderer>().sharedMaterial = wood;
            plank.layer = 10;
        }

        Bind("barricade", barrier.gameObject);
        Anchor("drop",9.5f,23.5f,-90);
        Part(4,0,0.09f,0,1.34f,0.18f,0.93f);
        for(int i=-1;i<=1;i+=2)
        {
            Part(5,i*0.63f,0.32f,0,0.1f,0.58f,0.95f);
            Part(6,0,0.33f,i*0.43f,1.35f,0.48f,0.1f);
            Part(11,i*0.47f,0.33f,0,0.11f,0.51f,1.01f);
        }

        var bin=Finish("ForgeOreBin",station);
        bin.transform.SetPositionAndRotation(new Vector3(8.25f,0,23.5f),Quaternion.Euler(0,90,0));
        var loads=data.FindProperty("loads");
        loads.arraySize=3;
        for(int i=0;i<3;i++)
        {
            Ore(0,0,0,0.28f);
            var pile=Finish("Load"+i,bin.transform);
            pile.transform.localPosition=new Vector3((i-1)*0.34f,i==1?0.67f:0.5f,0);
            pile.SetActive(false);
            loads.GetArrayElementAtIndex(i).objectReferenceValue=pile;
        }

        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Monsters/Minion/Minion.prefab");
        var worker=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
        worker.name="GoldWorker";
        worker.transform.SetParent(station,false);
        worker.transform.SetPositionAndRotation(seam.position,seam.rotation);
        worker.transform.localScale=Vector3.one*0.8529f;
        var animator=worker.GetComponentInChildren<Animator>(true);
        animator.runtimeAnimatorController=Controller();
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        animator.applyRootMotion=false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        var backpack=worker.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Backpack");
        report+="back "+worker.transform.InverseTransformPoint(backpack.position)+" "+backpack.lossyScale+"\n";
        Ore(0,0,0,0.38f);
        var cargo=Finish("GoldCargo",backpack);
        cargo.transform.position=worker.transform.TransformPoint(new Vector3(0,1.23f,-0.48f));
        cargo.transform.localScale=Vector3.one*0.85f/Mathf.Abs(backpack.lossyScale.x);
        cargo.SetActive(false);
        var shadow=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Prefabs/Common/common_unit_foot_shadow.prefab");
        PrefabUtility.InstantiatePrefab(shadow,worker.transform);
        worker.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(worker);
        PrefabUtility.RecordPrefabInstancePropertyModifications(worker.transform);
        Bind("worker",worker.transform);
        Bind("animator",animator);
        Bind("cargo",cargo);
        data.ApplyModifiedPropertiesWithoutUndo();
        var bindings=new SerializedObject(Object.FindObjectOfType<HomeSceneBindings>());
        bindings.FindProperty("mine").objectReferenceValue=mine;
        bindings.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
    }
}

