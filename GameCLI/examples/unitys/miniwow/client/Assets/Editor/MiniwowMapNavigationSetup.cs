using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Binds the existing map return control to the real product viewport.</summary>
[InitializeOnLoad]
public static class MiniwowMapNavigationSetup
{
    /// <summary>Explicit request following the existing Miniwow editor authoring workflow.</summary>
    private const string requestPath = "Library/miniwow-map-navigation.request";

    /// <summary>Product map prefab whose GUID and Metadata remain owned by Unity.</summary>
    private const string prefabPath = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";

    /// <summary>Registers an edit-mode request handler.</summary>
    static MiniwowMapNavigationSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Consumes dry-run or apply requests only after Unity is idle.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            return;

        bool dryRun = File.ReadAllText(requestPath).Trim() == "dry-run";
        File.Delete(requestPath);

        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var close = root.GetComponentsInChildren<RectTransform>(true)
                    .Single(item => item.name == "CloseClick");
                var widget = root.GetComponent<UIBattleEntry>();
                var data = new SerializedObject(widget);
                data.FindProperty("mapViewport").objectReferenceValue = root.GetComponent<RectTransform>();
                data.FindProperty("mapCloseControl").objectReferenceValue = close;
                data.FindProperty("mapCloseInset").vector2Value = new Vector2(90, 220);
                data.ApplyModifiedPropertiesWithoutUndo();
                if (!dryRun)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                string result = "{\"ok\":true,\"dryRun\":" + (dryRun ? "true" : "false")
                    + ",\"existingReturnBindingPreserved\":true}";
                File.WriteAllText("../tools/android-build/explore-return/navigation-result.json", result);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText("../tools/android-build/explore-return/navigation-error.txt", exception.ToString());
        }
    }
}
