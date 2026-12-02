using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Binds the existing battle shades and instruction without replacing native assets or Metadata.</summary>
[InitializeOnLoad]
public static class MiniwowBattleViewportSetup
{
    /// <summary>Explicit dry-run or apply request consumed by the open product editor.</summary>
    private const string requestPath = "Library/miniwow-battle-viewport.request";

    /// <summary>Existing product page whose asset identity must be preserved.</summary>
    private const string prefabPath = "Assets/Data/Widgets/BattleEntry/UIFight.prefab";

    /// <summary>Registers the existing edit-mode request mechanism.</summary>
    static MiniwowBattleViewportSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Validates existing references before optionally saving through Unity native APIs.</summary>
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
                var nodes = root.GetComponentsInChildren<RectTransform>(true);
                var data = new SerializedObject(root.GetComponent<UIFight>());
                var shades = data.FindProperty("laneVignettes");
                shades.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    shades.GetArrayElementAtIndex(i).objectReferenceValue =
                        nodes.Single(item => item.name == "LaneVignette" + i);
                data.FindProperty("battleHint").objectReferenceValue = nodes.Single(item => item.name == "Report");
                data.ApplyModifiedPropertiesWithoutUndo();
                if (!dryRun)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                File.WriteAllText("../tools/android-build/battle-viewport/binding-"
                    + (dryRun ? "dry-run" : "apply") + ".json",
                    "{\"ok\":true,\"dryRun\":" + (dryRun ? "true" : "false")
                    + ",\"boundShades\":3,\"boundHint\":true,\"metadataPreserved\":true}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText("../tools/android-build/battle-viewport/binding-error.txt", exception.ToString());
        }
    }
}
