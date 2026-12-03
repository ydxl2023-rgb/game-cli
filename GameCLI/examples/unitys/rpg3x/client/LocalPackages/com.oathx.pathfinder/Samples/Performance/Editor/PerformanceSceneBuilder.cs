using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Oathx.Pathfinder.Samples
{
    /// <summary>Create the package's standalone performance scene through Unity serialization.</summary>
    public static class PerformanceSceneBuilder
    {
        /// <summary>Scene stored with the writable local package.</summary>
        private const string scenePath =
            "Packages/com.oathx.pathfinder/Samples/Performance/Scenes/PathfinderPerformance.unity";

        /// <summary>Create a new sample scene without replacing an existing asset.</summary>
        [MenuItem("Tools/Oathx/Pathfinder/Create Performance Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
            {
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath));

                return;
            }
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = new GameObject("Pathfinder Performance");
                root.AddComponent<PathfinderPerformanceDemo>();
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                    throw new InvalidOperationException("Could not save the package performance scene.");
            }
            finally
            {
                if (previous.IsValid())
                    SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath));
        }
    }
}
