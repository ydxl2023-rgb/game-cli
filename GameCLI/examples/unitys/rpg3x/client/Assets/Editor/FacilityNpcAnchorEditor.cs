using UnityEditor;
using UnityEngine;

/// <summary>Edits the station radius and provides the configuration publication entry point.</summary>
[CustomEditor(typeof(FacilityNpcAnchor))]
public sealed class FacilityNpcAnchorEditor : Editor
{
    /// <summary>Display the bound identity without allowing accidental reassignment.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("facilityId"), new GUIContent("建筑 ID"));

        EditorGUILayout.PropertyField(serializedObject.FindProperty("interactionRadius"), new GUIContent("交互半径"));
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("用 W 移动、E 调整朝向。保存场景保留编辑位置；同步到配置后游戏才会使用新位置。", MessageType.Info);
        if (GUILayout.Button("打开 NPC 站位编辑器"))
            FacilityNpcEditorWindow.Open();
    }

    /// <summary>Draw authoring feedback only in Scene cameras.</summary>
    /// <param name="anchor">Station being drawn.</param>
    /// <param name="type">Selection state supplied by Unity.</param>
    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    private static void DrawStation(FacilityNpcAnchor anchor, GizmoType type)
    {
        if (Application.isPlaying || !Camera.current || Camera.current.cameraType != CameraType.SceneView)
            return;

        Handles.color = Selection.activeGameObject == anchor.gameObject ? Color.yellow : Color.cyan;
        var position = anchor.transform.position;
        Handles.DrawWireDisc(position, Vector3.up, anchor.radius);
        Handles.ArrowHandleCap(0, position + Vector3.up * 0.1f,
            Quaternion.Euler(0f, anchor.transform.eulerAngles.y, 0f), 1.5f, EventType.Repaint);
        Handles.Label(position + Vector3.up * 2.2f, "NPC " + anchor.id);
    }
}
