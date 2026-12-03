using UnityEditor;
using UnityEngine;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Inspect map metadata without expanding large serialized cell arrays.</summary>
    [CustomEditor(typeof(GridMapAsset))]
    public sealed class GridMapAssetEditor : UnityEditor.Editor
    {
        /// <summary>Display compact read-only asset metadata.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("version"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("width"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("height"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("diagonal"));
            }
            EditorGUILayout.HelpBox("Baked fixed-point grid. Use Grid Baker to preview or replace this asset. " +
                "Cell arrays are hidden to keep the Inspector responsive.", MessageType.Info);
            if (GUILayout.Button("Open Grid Baker"))
                PathfinderWindow.Open((GridMapAsset)target);
        }
    }
}
