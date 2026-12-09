using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Rebuilds the changed presentation bindings through current production sources in isolated native copies.</summary>
[InitializeOnLoad]
public static class MiniwowPresentationRebuild
{
    /// <summary>Explicit edit-mode rebuild request, never consumed during gameplay.</summary>
    private const string requestPath = "../tools/presentation-ownership/rebuild.request";

    /// <summary>Dedicated temporary native output, rejected if another run already owns it.</summary>
    private const string folder = "Assets/PresentationOwnershipRebuild";

    /// <summary>Registers the fixed source-chain rebuild processor.</summary>
    static MiniwowPresentationRebuild()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Rebuilds all changed bindings from actual production inputs while retaining original world geometry.</summary>
    /// <returns>Source plans, rebuilt-asset semantic comparisons and unchanged production GUID evidence.</returns>
    public static JObject Rebuild()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.IsValidFolder(folder))
            throw new InvalidOperationException("Rebuild requires edit mode and a new isolated output folder.");

        string pagePath = folder + "/UIFight.prefab";
        string roomPath = folder + "/map_0.prefab";
        string randomPath = folder + "/map_11.prefab";
        string homePath = folder + "/Home.unity";
        string deploymentPath = folder + "/UIBattleDeployment.prefab";
        var output = new JObject { ["isolated"] = true, ["output"] = folder, ["comparisons"] = new JArray() };
        AssetDatabase.CreateFolder("Assets", "PresentationOwnershipRebuild");
        Copy("Assets/Data/Widgets/Battle/UIFight.prefab", pagePath);
        Copy("Assets/Data/Scenes/FirstBattle/map_0.prefab", roomPath);
        Copy("Assets/Scenes/Home.unity", homePath);
        Copy("Assets/Data/Widgets/Battle/UIBattleDeployment.prefab", deploymentPath);
        output["sourcePlans"] = new JArray {
            JObject.Parse(MiniwowFixedBattleSetup.Install(true, roomPath, pagePath)),
            JObject.FromObject(MiniwowHeroRewardSetup.InstallModelBindings(true, roomPath, pagePath, deploymentPath)),
            JObject.FromObject(MiniwowHeroRewardSetup.InstallEffects(true, roomPath)),
            JObject.Parse(MiniwowDungeonTaxSetup.InstallMap(true, randomPath, pagePath, roomPath))
        };

        var root = PrefabUtility.LoadPrefabContents(roomPath);
        try
        {
            Object.DestroyImmediate(root.GetComponent<BattleLaneEffects>());
            MiniwowBattlePassageSetup.BindEffects(root);
            MiniwowBattlePresentationSetup.ApplyRoom(root);
            var input = (JObject)MiniwowBattleAuthoring.ReadSource(
                "../tools/multi-party-battle/b/battle-input-v9/bindings.json");
            typeof(MiniwowBattlePartyPresentationSetup).GetMethod("ApplyRoom",
                BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { root, input });
            PrefabUtility.SaveAsPrefabAsset(root, roomPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            Object.DestroyImmediate(root.GetComponentInChildren<BattlePassageView>(true).gameObject);
            var data = new SerializedObject(root.GetComponent<UIFight>());
            MiniwowBattlePassageSetup.Install(root, data, false);
            data.ApplyModifiedPropertiesWithoutUndo();
            var input = (JObject)MiniwowBattleAuthoring.ReadSource(
                "../tools/multi-party-battle/b/battle-input-v9/bindings.json");
            typeof(MiniwowBattlePartyPresentationSetup).GetMethod("ApplyPassage",
                BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { root.GetComponentInChildren<BattlePassageView>(true), input });
            MiniwowBattleMemberHudSetup.ApplyPage(root);
            var source = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/room-flow-source/source.json"));
            var clips = Enumerable.Range(0, 3).Select(index => AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Data/Widgets/Battle/Route/RouteOutcome" + index + ".anim")).ToArray();
            MiniwowBattleRouteSetup.ApplyPage(root, clips, AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Data/Widgets/Battle/Route/BossReveal.anim"), source);
            PrefabUtility.SaveAsPrefabAsset(root, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        output["fixed"] = JObject.Parse(MiniwowFixedBattleSetup.Install(false, roomPath, pagePath));
        output["pool"] = JObject.Parse(MiniwowFixedBattleSetup.InstallPool(false, roomPath));
        output["heroModel"] = JObject.FromObject(
            MiniwowHeroRewardSetup.InstallModelBindings(false, roomPath, pagePath, deploymentPath));
        output["heroEffects"] = JObject.FromObject(MiniwowHeroRewardSetup.InstallEffects(false, roomPath));
        output["randomMap"] = JObject.Parse(MiniwowDungeonTaxSetup.InstallMap(false, randomPath, pagePath, roomPath));
        ((JArray)output["comparisons"]).Add(JObject.Parse(MiniwowPresentationOwnershipMigration.VerifyRebuiltAsset(
            roomPath, "Assets/Data/Scenes/FirstBattle/map_0.prefab")));
        ((JArray)output["comparisons"]).Add(JObject.Parse(MiniwowPresentationOwnershipMigration.VerifyRebuiltAsset(
            randomPath, "Assets/Data/Scenes/FirstBattle/map_11.prefab")));
        ((JArray)output["comparisons"]).Add(JObject.Parse(MiniwowPresentationOwnershipMigration.VerifyRebuiltAsset(
            pagePath, "Assets/Data/Widgets/Battle/UIFight.prefab")));
        RebuildHome(homePath);
        ((JArray)output["comparisons"]).Add(JObject.Parse(MiniwowPresentationOwnershipMigration.VerifyRebuiltAsset(
            homePath, "Assets/Scenes/Home.unity")));
        output["productionVerification"] = JObject.Parse(MiniwowPresentationOwnershipMigration.Verify());
        AssetDatabase.DeleteAsset(folder);
        output["temporaryAssetsRemoved"] = !AssetDatabase.IsValidFolder(folder);

        return output;
    }

    /// <summary>Runs one explicit isolated rebuild and preserves its raw success or exception.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath)
            || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        try
        {
            File.WriteAllText((string)request["output"], Rebuild().ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText((string)request["output"], new JObject { ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Rebuilds the changed Home input and camera bindings using their production authoring operations.</summary>
    /// <param name="path">Explicit copied Home scene with original world and navigation assets.</param>
    private static void RebuildHome(string path)
    {
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var nodes = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Transform>(true))
                .ToArray();
            var home = nodes.Select(item => item.GetComponent<HomeScene>()).Single(item => item);
            var camera = (Camera)new SerializedObject(home).FindProperty("sceneCamera").objectReferenceValue;
            Object.DestroyImmediate(home.GetComponent<HomeSceneInput>());
            var building = JArray.Parse(File.ReadAllText("../tools/main-scene/building-config.json"))
                .Single(item => ((string)item["npcModel"]).StartsWith("NPC_hotel/",
                    StringComparison.OrdinalIgnoreCase));
            MiniwowTownSetup.BindInput(home, camera,
                nodes.Single(item => item.name == "HotelInteraction").GetComponent<Collider>(),
                nodes.Single(item => item.name == "TownVisitor").GetComponent<Collider>(), (int)building["id"], 1);
            MiniwowPlayerSetup.BindInput(home, camera,
                nodes.Select(item => item.GetComponent<ActorJoystick>()).Single(item => item));
            MiniwowHospitalSetup.BindInput(home, nodes.Single(item => item.name == "Hospital_60018")
                .Find("Collider").GetComponent<Collider>());
            MiniwowBattleFidelitySetup.BindGatheringCamera(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
        }
    }

    /// <summary>Copies one explicit source through the native AssetDatabase API.</summary>
    /// <param name="source">Existing production asset.</param>
    /// <param name="target">New isolated output path.</param>
    private static void Copy(string source, string target)
    {
        if (!AssetDatabase.CopyAsset(source, target))
            throw new IOException("Native rebuild copy failed: " + source + " -> " + target);
    }

}
