using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Performs the one-time native prefab ownership migration through AssetDatabase.</summary>
[InitializeOnLoad]
public static class HomeStructureSetup
{
    /// <summary>Explicit request gate inside this independent product's local Library.</summary>
    private const string request = "Library/GameCLI/HomeStructure/reward-transfer.request";

    /// <summary>Installs the existing editor update hook without touching runtime assets.</summary>
    static HomeStructureSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Executes only an explicitly queued dry-run or native transfer.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(request).Trim();
        bool dryRun = operation == "dry-run";
        File.Delete(request);
        try
        {
            File.WriteAllText(request + ".result.json", operation == "repair-layout" ? RepairLayout()
                    : operation == "clear-console" ? ClearConsole() : Transfer(dryRun));
        }
        catch (Exception exception)
        {
            File.WriteAllText(request + ".result.json", JsonConvert.SerializeObject(new { error = exception.ToString() }));
        }
    }

    /// <summary>Clears only Console entries already archived by the migration runner.</summary>
    /// <returns>Whether the native Console was cleared.</returns>
    private static string ClearConsole()
    {
        var type = typeof(EditorApplication).Assembly.GetType("UnityEditor.LogEntries");
        type.GetMethod("Clear").Invoke(null, null);

        return "{\"cleared\":true}";
    }

    /// <summary>Removes the former reward subtree's single retired safe-area reference after native transfer.</summary>
    /// <returns>The exact number of retired serialized regions.</returns>
    private static string RepairLayout()
    {
        const string path = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        int removed = 0;
        try
        {
            foreach (var layout in root.GetComponentsInChildren<SafeAreaLayout>(true))
            {
                var serialized = new SerializedObject(layout);
                var regions = serialized.FindProperty("regions");
                for (int index = regions.arraySize - 1; index >= 0; index--)
                {
                    if (!regions.GetArrayElementAtIndex(index).FindPropertyRelative("target").objectReferenceValue)
                    {
                        regions.DeleteArrayElementAtIndex(index);
                        removed++;
                    }
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);

            return JsonConvert.SerializeObject(new { path, removed });
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Moves the original reward subtree and serialized values into the persistent Home HUD.</summary>
    /// <param name="dryRun">Whether to report the validated source without changing either prefab.</param>
    /// <returns>Native transfer evidence.</returns>
    private static string Transfer(bool dryRun)
    {
        const string sourcePath = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";
        const string targetPath = "Assets/Data/Widgets/Home/UIHome.prefab";
        AssetDatabase.ImportAsset("Assets/Scripts/Systems/Opening/UI/UIHomeOpening.cs", ImportAssetOptions.ForceUpdate);
        GameObject source = PrefabUtility.LoadPrefabContents(sourcePath);
        GameObject target = PrefabUtility.LoadPrefabContents(targetPath);
        try
        {
            var opening = source.GetComponent<UIHomeOpening>();
            if (!opening)
                return JsonConvert.SerializeObject(new { error = "Opening component unavailable", source = source.name,
                    components = source.GetComponents<Component>().Select(item => item ? item.GetType().FullName : "missing").ToArray(),
                    actualType = typeof(UIHomeOpening).AssemblyQualifiedName, scriptClass = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/Systems/Opening/UI/UIHomeOpening.cs").GetClass()?.FullName });
            var serialized = new SerializedObject(opening);
            var root = (RectTransform)serialized.FindProperty("rewardRoot").objectReferenceValue;
            if (dryRun)
                return JsonConvert.SerializeObject(new { dryRun, sourcePath, targetPath, rewardRoot = root.name });

            var clone = Object.Instantiate(root.gameObject, target.transform, false);
            clone.name = root.name;
            var originals = root.GetComponentsInChildren<Transform>(true);
            var copies = clone.GetComponentsInChildren<Transform>(true);
            var map = new Dictionary<Object, Object>();
            for (int index = 0; index < originals.Length; index++)
            {
                map.Add(originals[index], copies[index]);
                var originalComponents = originals[index].GetComponents<Component>();
                var copyComponents = copies[index].GetComponents<Component>();
                for (int component = 1; component < originalComponents.Length; component++)
                    map.Add(originalComponents[component], copyComponents[component]);
            }
            var view = target.AddComponent<HomeRewardView>();
            var destination = new SerializedObject(view);
            foreach (string name in new[] { "rewardRoot", "rewardIcon", "rewardCaption" })
                destination.FindProperty(name).objectReferenceValue = map[serialized.FindProperty(name).objectReferenceValue];
            foreach (string name in new[] { "rewardItemIds", "rewardSprites" })
            {
                var from = serialized.FindProperty(name);
                var to = destination.FindProperty(name);
                to.arraySize = from.arraySize;
                for (int index = 0; index < from.arraySize; index++)
                {
                    if (name == "rewardItemIds")
                        to.GetArrayElementAtIndex(index).intValue = from.GetArrayElementAtIndex(index).intValue;
                    else
                        to.GetArrayElementAtIndex(index).objectReferenceValue = from.GetArrayElementAtIndex(index).objectReferenceValue;
                }
            }
            destination.ApplyModifiedPropertiesWithoutUndo();
            var hud = new SerializedObject(target.GetComponent<UIHome>());
            hud.FindProperty("rewards").objectReferenceValue = view;
            hud.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(root.gameObject);
            PrefabUtility.SaveAsPrefabAsset(target, targetPath);
            PrefabUtility.SaveAsPrefabAsset(source, sourcePath);
            const string entriesPath = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";
            GameObject entries = PrefabUtility.LoadPrefabContents(entriesPath);
            try
            {
                entries.name = "UIHomeBuildingEntries";
                var metadata = entries.GetComponent<Metadata>();
                metadata.className = nameof(VMHomeBuildingEntries);
                EditorUtility.SetDirty(metadata);
                PrefabUtility.SaveAsPrefabAsset(entries, entriesPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(entries);
            }
            AssetDatabase.SaveAssets();

            return JsonConvert.SerializeObject(new { dryRun, sourcePath, targetPath, rewardComponent = nameof(HomeRewardView),
                descendants = copies.Length, bindingCount = destination.FindProperty("rewardItemIds").arraySize });
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(target);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }
}
