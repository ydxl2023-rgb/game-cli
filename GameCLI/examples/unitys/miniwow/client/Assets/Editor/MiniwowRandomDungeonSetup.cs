using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Installs verified matching original models for the first area's third encounter.</summary>
[InitializeOnLoad]
public static class MiniwowRandomDungeonSetup
{
    /// <summary>Explicit integration requests belong to the stopped editor only.</summary>
    static MiniwowRandomDungeonSetup()
    {
        EditorApplication.update += Process;
    }

    /// <summary>Consumes the request once and preserves exception evidence outside Assets.</summary>
    private static void Process()
    {
        const string folder = "Library/GameCLI/RandomDungeon/";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || !File.Exists(folder + "install.request"))
            return;

        string operation = File.ReadAllText(folder + "install.request").Trim();
        File.Delete(folder + "install.request");
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (operation == "backdrop")
            {
                File.WriteAllText(folder + "backdrop.result", MiniwowBattleSearchSetup.InstallBackdrop());
                return;
            }
            foreach (var icon in JObject.Parse(File.ReadAllText(folder + "icons.json")).Properties())
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(icon.Name);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            InstallRoom();
            InstallEntrance();
            File.WriteAllText(folder + "search.result", MiniwowBattleSearchSetup.Install());
            AssetDatabase.SaveAssets();
            File.WriteAllText(folder + "install.result", "installed");
        }
        catch (Exception error)
        {
            File.WriteAllText(folder + "install.result", error.ToString());
        }
    }

    /// <summary>Maps the seven original blue monster IDs to identical installed Spine resources.</summary>
    private static void InstallRoom()
    {
        const string path = "Assets/Data/Scenes/FirstBattle/map_11.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
            for (int index = 0; index < 7; index++)
            {
                int id = 30099 + index;
                int original = 30085 + index;
                MiniwowDungeonTaxSetup.Alias(fields, "monsterIds", new[] { "monsterModels" }, id, original);
                MiniwowDungeonTaxSetup.Alias(fields, "nativeModelIds", new[]
                {
                    "nativeMeshPositions", "nativeMeshScales", "nativeMeshRotations", "nativeMeshOrders",
                    "legacyColumns", "legacyElites", "legacyBosses"
                }, id, original);
                MiniwowDungeonTaxSetup.Alias(fields, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints", "upPoints" },
                    id, original);
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Uses original MonsterShow 91097 and the Transform delta from the ordinary preview.</summary>
    private static void InstallEntrance()
    {
        const string path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = root.GetComponentInChildren<BattleRandomEntranceView>(true);
            var previews = view.GetComponentsInChildren<SkeletonGraphic>(true);
            var ordinary = previews.Single(item => item.name == "PreviewMonster90001");
            var blue = previews.SingleOrDefault(item => item.name == "PreviewMonster91097");
            if (!blue)
                blue = Object.Instantiate(ordinary, ordinary.transform.parent);

            blue.name = "PreviewMonster91097";
            blue.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                "Assets/Data/Scenes/FirstBattle/moster_37_zhizhu/Skeleton.asset");
            blue.Initialize(true);
            blue.transform.localPosition = ordinary.transform.localPosition + Vector3.up * ((70.81f - 58.95f) * 1.5f);
            blue.gameObject.SetActive(false);
            var data = new SerializedObject(view);
            var ids = data.FindProperty("previewStageIds");
            var models = data.FindProperty("qualityPreviews");
            ids.arraySize = models.arraySize = Math.Max(3, models.arraySize);
            for (int index = 0; index < 3; index++)
                ids.GetArrayElementAtIndex(index).intValue = 201001 + index;

            models.GetArrayElementAtIndex(2).objectReferenceValue = blue.gameObject;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
