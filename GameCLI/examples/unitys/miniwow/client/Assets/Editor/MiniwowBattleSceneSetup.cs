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
    private const string page = "Assets/Data/Widgets/Battle/UIFight.prefab";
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
        string operation;
        try
        {
            operation = File.ReadAllText(request).Trim();
        }
        catch (IOException exception) when ((exception.HResult & 0xffff) == 32)
        {
            // An external writer still owns the request. Retry after it closes its handle.
            return;
        }
        bool hudOnly = operation == "hud" || operation == "strict-assets";
        File.Delete(request);
        try
        {
            if (operation == "hud-plan" || operation == "full-plan")
            {
                File.WriteAllText(result, Newtonsoft.Json.JsonConvert.SerializeObject(new
                {
                    operation,
                    prefab = page,
                    room = folder + "map_0.prefab",
                    replacesRoom = operation == "full-plan",
                    preservesExistingOverlay = true,
                    routeAfterHudSave = Newtonsoft.Json.Linq.JObject.Parse(MiniwowBattleRouteSetup.Install(true))
                }));
                return;
            }
            if (operation == "clear-console")
            {
                typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "presentation-plan" || operation == "presentation-native")
            {
                File.WriteAllText(result, MiniwowBattlePresentationSetup.Install(operation == "presentation-plan"));
                return;
            }
            if (operation == "exit-for-prefs-guard")
            {
                UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
                AssetDatabase.SaveAssets();
                File.WriteAllText(result, "exit-for-prefs-guard");
                EditorApplication.quitting += () => File.WriteAllText(result, "editor-quitting-for-prefs-guard");
                EditorApplication.Exit(0);
                return;
            }
            if (operation == "preview-portal")
            {
                MiniwowBattleFidelitySetup.PreviewPortal();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "map-motion")
            {
                MiniwowBattleMapSetup.Install();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "explore-map-details-plan" || operation == "explore-map-details-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.InstallMapDetails(
                    operation == "explore-map-details-plan"));

                return;
            }
            if (operation == "explore-map-rebind-plan" || operation == "explore-map-rebind-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.RebindMapDetails(
                    operation == "explore-map-rebind-plan"));

                return;
            }
            if (operation == "explore-map-geometry-plan" || operation == "explore-map-geometry-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.RepairMapDetailGeometry(
                    operation == "explore-map-geometry-plan"));

                return;
            }
            if (operation == "explore-map-region-plan" || operation == "explore-map-region-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.RepairMapRegionEntry(
                    operation == "explore-map-region-plan"));

                return;
            }
            if (operation == "explore-page-roots-plan" || operation == "explore-page-roots-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.RepairPageRoots(
                    operation == "explore-page-roots-plan"));

                return;
            }
            if (operation == "explore-cloud-presentation-plan" || operation == "explore-cloud-presentation-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.RepairCloudPresentation(
                    operation == "explore-cloud-presentation-plan"));

                return;
            }
            if (operation == "explore-bigmap-plan" || operation == "explore-bigmap-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.InstallBigMap(operation == "explore-bigmap-plan"));

                return;
            }
            if (operation == "explore-supplement-plan" || operation == "explore-supplement-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.InstallSupplement(
                    operation == "explore-supplement-plan"));

                return;
            }
            if (operation == "explore-preview-plan" || operation == "explore-preview-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.InstallPreview(
                    operation == "explore-preview-plan"));

                return;
            }
            if (operation == "explore-preview-inspect")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.InspectPreviewItem());

                return;
            }
            if (operation == "explore-selection-plan" || operation == "explore-selection-native")
            {
                File.WriteAllText(result, MiniwowExploreWorldSetup.InstallSelection(
                    operation == "explore-selection-plan"));

                return;
            }
            if (operation == "result-native-plan" || operation == "result-native")
            {
                File.WriteAllText(result, MiniwowBattleResultSetup.Install(operation == "result-native-plan"));
                return;
            }
            if (operation == "map-cell-plan" || operation == "map-cell")
            {
                File.WriteAllText(result, MiniwowBattleMapCellSetup.Install(operation == "map-cell-plan"));
                return;
            }
            if (operation == "map-identities-plan" || operation == "map-identities")
            {
                File.WriteAllText(result, MiniwowBattleMapExplorerSetup.InstallIdentities(operation == "map-identities-plan"));
                return;
            }
            if (operation == "map-explorer-plan" || operation == "map-explorer")
            {
                File.WriteAllText(result, MiniwowBattleMapExplorerSetup.Install(operation == "map-explorer-plan"));
                return;
            }
            if (operation == "map-star-icons-plan" || operation == "map-star-icons")
            {
                File.WriteAllText(result, MiniwowBattleMapSetup.MoveStarIcons(operation == "map-star-icons-plan"));
                return;
            }
            if (operation == "map-task-plan" || operation == "map-task")
            {
                File.WriteAllText(result, MiniwowBattleMapTaskSetup.Install(operation == "map-task-plan"));
                return;
            }
            if (operation == "map-reward-plan" || operation == "map-reward")
            {
                File.WriteAllText(result, MiniwowBattleMapRewardSetup.Install(operation == "map-reward-plan"));
                return;
            }
            if (operation == "transition-native-plan" || operation == "transition-native")
            {
                File.WriteAllText(result, MiniwowBattleTransitionSetup.Install(operation == "transition-native-plan"));
                return;
            }
            if (operation == "battle-numbers-plan" || operation == "battle-numbers")
            {
                File.WriteAllText(result, MiniwowBattleNumberSetup.Install(operation == "battle-numbers-plan"));
                return;
            }
            if (operation == "battle-numbers-audit")
            {
                File.WriteAllText(result, MiniwowBattleNumberProbe.AuditAssets());
                return;
            }
            if (operation == "room-flow-audit")
            {
                File.WriteAllText(result, MiniwowBattleRouteSetup.Audit());
                return;
            }
            if (operation == "room-flow-plan" || operation == "room-flow")
            {
                File.WriteAllText(result, MiniwowBattleRouteSetup.Install(operation == "room-flow-plan"));
                return;
            }
            if (operation == "map-source-preview")
            {
                MiniwowBattleMapSetup.RestoreMapShader();
                MiniwowBattleMapSetup.PreviewSourceLandscape();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "map-audit")
            {
                MiniwowBattleMapSetup.Audit();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "portal-source")
            {
                MiniwowBattleFidelitySetup.RestorePortalShader();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "preview-impact")
            {
                MiniwowBattleFidelitySetup.PreviewImpacts();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "open-app")
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "gather-camera")
            {
                MiniwowBattleFidelitySetup.BindGatheringCamera();
                File.WriteAllText(result, "ok");
                return;
            }
            if (operation == "strict-assets")
            {
                MiniwowBattleFidelitySetup.RestoreEffects();
                MiniwowBattleFidelitySetup.BuildChoreographyEffects();
                MiniwowBattleFidelitySetup.BindGatheringCamera();
                MiniwowBattleFidelitySetup.BakeMapLandscape();
            }
            if (hudOnly) BindHud();
            else Build();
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
            var data = new MiniwowBattleAuthoring(lane);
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
            MiniwowBattleRouteSetup.ApplyRoom(root);
            PrefabUtility.SaveAsPrefabAsset(root,folder+"map_0.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        BindHud();
        MiniwowBattleNumberSetup.Install(false);
    }

    /// <summary>Refreshes authored model keys and HUD bindings without rebuilding the rooms.</summary>
    public static void BindHud()
    {
        var hud = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var data = new SerializedObject(hud.GetComponent<UIFight>());
            data.FindProperty("room").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                folder+"map_0.prefab").GetComponent<BattleLaneView>();
            var nodes = hud.GetComponentsInChildren<Transform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
            foreach (var text in hud.GetComponentsInChildren<Text>(true))
                text.font = font;
            foreach (var image in hud.GetComponentsInChildren<Image>(true))
            {
                image.preserveAspect = false;
                if (image.sprite && image.sprite.border.sqrMagnitude > 0)
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }
            }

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
            nodes["SummaryBacking"].GetComponent<Image>().color = Color.black;
            data.FindProperty("overview").objectReferenceValue=nodes["Overview"].gameObject;
            data.FindProperty("title").objectReferenceValue=nodes["SummaryTitle"].GetComponent<Text>();
            data.FindProperty("continueButton").objectReferenceValue=nodes["ContinueClick"].GetComponent<RectTransform>();
            data.FindProperty("continueLabel").objectReferenceValue=nodes["ContinueLabel"].GetComponent<RectTransform>();
            var powerFields = data.FindProperty("combatPowers");
            powerFields.arraySize = 3;
            for (int i = 0; i < 3; i++)
                powerFields.GetArrayElementAtIndex(i).objectReferenceValue = nodes["CombatPower"+(i+1)].GetComponent<Text>();
            var keys = new[] { 125, 129, 133 };
            var keyField = data.FindProperty("heroIds");
            keyField.arraySize = keys.Length;
            var models = new[] {"hero_20025","hero_20029","hero_20033"};
            data.FindProperty("middleProgress").arraySize = 3;
            data.FindProperty("bossProgress").arraySize = 3;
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
                var middle = nodes["Progress"+suffix+"Part2"].GetComponent<Image>();
                middle.type = Image.Type.Filled;
                middle.fillMethod = Image.FillMethod.Horizontal;
                Set(data,"middleProgress",i,middle);
                var boss = nodes["Progress"+suffix+"Part3"].GetComponent<Image>();
                boss.type = Image.Type.Filled;
                boss.fillMethod = Image.FillMethod.Horizontal;
                Set(data,"bossProgress",i,boss);
                keyField.GetArrayElementAtIndex(i).intValue = keys[i];
                Set(data,"heroes",i,AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                    "Assets/Data/Scenes/Town/Spine/"+models[i]+"/Skeleton.asset"));
            }
            MiniwowBattlePassageSetup.Install(hud,data);
            data.ApplyModifiedPropertiesWithoutUndo();
            if (File.Exists("Assets/Data/Widgets/Battle/Numbers/BattleText_Damage.prefab"))
                MiniwowBattleNumberSetup.Apply(hud);
            PrefabUtility.SaveAsPrefabAsset(hud,page);
        }
        finally { PrefabUtility.UnloadPrefabContents(hud); }
        MiniwowBattleRouteSetup.Install(false);
    }

    private static void Set(SerializedObject data,string name,int index,UnityEngine.Object value)
    {
        if(!value) throw new InvalidDataException(name);
        var field=data.FindProperty(name);
        field.arraySize=3;
        field.GetArrayElementAtIndex(index).objectReferenceValue=value;
    }

    internal static SkeletonDataAsset ImportModel(string name)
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
