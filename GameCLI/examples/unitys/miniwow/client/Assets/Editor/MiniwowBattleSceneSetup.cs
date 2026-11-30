using System;
using System.IO;
using System.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rebuilds the first battle world and attaches its cameras to the imported group HUD.</summary>
[InitializeOnLoad]
public static class MiniwowBattleSceneSetup
{
    private const string folder = "Assets/Data/Scenes/FirstBattle/";
    private const string page = "Assets/Data/Widgets/BattleEntry/UIFight.prefab";
    private const string request = "Library/MW024/rebuild.request";
    private const string result = "Library/MW024/rebuild.result";

    static MiniwowBattleSceneSetup()
    {
        EditorApplication.update += Check;
    }

    private static void Check()
    {
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        File.Delete(request);
        try
        {
            Build();
            AssetDatabase.SaveAssets();
            File.WriteAllText(result,"ok");
        }
        catch (Exception ex)
        {
            File.WriteAllText(result,ex.ToString());
            Debug.LogException(ex);
        }
    }

    private static void Build()
    {
        var root = new GameObject("map_0");
        try
        {
            var lane = root.AddComponent<BattleLaneView>();
            var data = new SerializedObject(lane);
            var room = new GameObject("rooms").transform;
            room.SetParent(root.transform,false);
            data.FindProperty("rooms").objectReferenceValue = room;
            var camera = new GameObject("BattleCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform,false);
            camera.transform.localPosition = new Vector3(0,0,-20);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.09f,.13f,.14f);
            camera.orthographic = true;
            camera.orthographicSize = 2.55f;
            camera.farClipPlane = 45;
            camera.allowHDR = false;
            data.FindProperty("laneCamera").objectReferenceValue = camera;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"battle-4.png");
            ImportRoom(room,texture);
            var barPath=folder+"HealthPixel.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(barPath);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=8;
            importer.SaveAndReimport();
            data.FindProperty("barSprite").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(barPath);
            var ids = new[] {30001,30005,30006,50001};
            var models = new[] {"moster_1_yezhu","moster_33_heilang","moster_5_chailangren","moster_3_chailangren"};
            var idsProp = data.FindProperty("monsterIds");
            var modelsProp = data.FindProperty("monsterModels");
            idsProp.arraySize = modelsProp.arraySize = ids.Length;
            for(int i=0;i<ids.Length;i++)
            {
                idsProp.GetArrayElementAtIndex(i).intValue=ids[i];
                modelsProp.GetArrayElementAtIndex(i).objectReferenceValue=ImportModel(models[i]);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,folder+"map_0.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        var hud = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var data = new SerializedObject(hud.GetComponent<UIFight>());
            data.FindProperty("room").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                folder+"map_0.prefab").GetComponent<BattleLaneView>();
            var nodes = hud.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.name);
            var backdrop=nodes["Backdrop"].GetComponent<Image>();
            backdrop.sprite=null;
            backdrop.color=new Color(.185f,.148f,.122f,1);
            var backRect=backdrop.rectTransform;
            backRect.anchorMin=Vector2.zero;
            backRect.anchorMax=Vector2.one;
            backRect.offsetMin=new Vector2(-150,-200);
            backRect.offsetMax=new Vector2(150,200);
            var button=nodes["ContinueClick"].GetComponent<Image>();
            button.color=Color.white;
            data.FindProperty("returnSprite").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Shop/Images/common_button_3.png");
            nodes["ContinueLabel"].GetComponent<Text>().color=Color.white;
            nodes["SummaryBacking"].GetComponent<Image>().color=new Color(.12f,.085f,.06f,.99f);
            data.FindProperty("overview").objectReferenceValue=nodes["Overview"].gameObject;
            data.FindProperty("title").objectReferenceValue=nodes["SummaryTitle"].GetComponent<Text>();
            data.FindProperty("continueButton").objectReferenceValue=nodes["ContinueClick"].GetComponent<RectTransform>();
            data.FindProperty("continueLabel").objectReferenceValue=nodes["ContinueLabel"].GetComponent<RectTransform>();
            var models = new[] {"hero_20025","hero_20029","hero_20033"};
            for(int i=0;i<3;i++)
            {
                string suffix=(i+1).ToString();
                var host=nodes["Surface"+suffix].gameObject;
                var surface=host.GetComponent<RawImage>() ?? host.AddComponent<RawImage>();
                surface.raycastTarget=false;
                Set(data,"surfaces",i,surface);
                Set(data,"outcomes",i,nodes["Outcome"+suffix].GetComponent<Text>());
                nodes["Outcome"+suffix].GetComponent<Text>().color=new Color(.20f,.12f,.07f);
                Set(data,"cleared",i,nodes["Cleared"+suffix].gameObject);
                Set(data,"fallen",i,nodes["Fallen"+suffix].gameObject);
                Set(data,"teams",i,nodes["Team"+suffix].GetComponent<Text>());
                Set(data,"stages",i,nodes["Stage"+suffix].GetComponent<Text>());
                var progress=nodes["Progress"+suffix].GetComponent<Image>();
                progress.type=Image.Type.Filled;
                progress.fillMethod=Image.FillMethod.Horizontal;
                Set(data,"progressBars",i,progress);
                Set(data,"heroes",i,AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                    "Assets/Data/Scenes/Town/Spine/"+models[i]+"/Skeleton.asset"));
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(hud,page);
        }
        finally { PrefabUtility.UnloadPrefabContents(hud); }
    }

    private static void Set(SerializedObject data,string name,int index,UnityEngine.Object value)
    {
        if(!value) throw new InvalidDataException(name);
        var field=data.FindProperty(name);
        field.arraySize=3;
        field.GetArrayElementAtIndex(index).objectReferenceValue=value;
    }

    private static SkeletonDataAsset ImportModel(string name)
    {
        string prefix=folder+name+"/";
        var asset=AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(prefix+"Skeleton.asset");
        if(asset) return asset;
        var material=new Material(Shader.Find("Spine/Skeleton"));
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+name+".png");
        AssetDatabase.CreateAsset(material,prefix+"Skeleton.mat");
        var atlas=SpineAtlasAsset.CreateRuntimeInstance(
            AssetDatabase.LoadAssetAtPath<TextAsset>(prefix+name+".atlas.txt"),new[]{material},true);
        AssetDatabase.CreateAsset(atlas,prefix+"Atlas.asset");
        asset=SkeletonDataAsset.CreateRuntimeInstance(
            AssetDatabase.LoadAssetAtPath<TextAsset>(prefix+name+".skel.bytes"),atlas,true);
        AssetDatabase.CreateAsset(asset,prefix+"Skeleton.asset");
        return asset;
    }

    /// <summary>Restores the four original rm5 planes with their map_0 transforms and repeating atlas UVs.</summary>
    private static void ImportRoom(Transform room, Texture2D texture)
    {
        var layers=Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText("../tools/first-battle/map_0.json"));
        var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"Forest.mat");
        if(!material)
        {
            material=new Material(Shader.Find("Sprites/Default"));
            material.mainTexture=texture;
            AssetDatabase.CreateAsset(material,folder+"Forest.mat");
        }
        foreach(var layer in layers)
        {
            string name=(string)layer["name"];
            string path=folder+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh=new Mesh { name=name };
                mesh.vertices=layer["vertices"].Select(v=>new Vector3((float)v["x"],(float)v["y"],(float)v["z"])).ToArray();
                mesh.uv=layer["uv"].Select(v=>new Vector2((float)v["x"],(float)v["y"])).ToArray();
                mesh.triangles=new[]{2,1,0,3,2,0};
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,path);
            }
            var obj=new GameObject(name);
            obj.transform.SetParent(room,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.sortingOrder=name=="Object005" ? 65 : -80-Mathf.RoundToInt(mesh.bounds.center.z);
        }
    }
}
