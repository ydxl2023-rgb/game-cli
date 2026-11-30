using UnityEditor;
using UnityEngine;

/// <summary>Provides an explicit editor control for replaying the local new-player experience.</summary>
public sealed class MiniwowProgressWindow : EditorWindow
{
    /// <summary>Opens the progress panel without changing the current save.</summary>
    [MenuItem("Miniwow/进度重置")]
    public static void Open()
    {
        var window = GetWindow<MiniwowProgressWindow>("进度重置");
        window.minSize = new Vector2(360f, 200f);
        window.Show();
    }

    /// <summary>Draws the reset control and explains its exact local scope.</summary>
    private void OnGUI()
    {
        EditorGUILayout.LabelField("Miniwow 新玩家体验", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("重置剧情、任务、建筑、英雄、物品和货币等本地进度。"
            + "\n自动备份当前进度，重新启动后从登录进入新手流程。", MessageType.Info);
        GUILayout.Space(12f);
        using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || EditorApplication.isUpdating))
        {
            if (GUILayout.Button("重置全部进度并重新开始", GUILayout.Height(42f)))
                OnResetClick();
        }

        EditorGUILayout.LabelField("备份目录：Library/OpeningQA/ResetBackups", EditorStyles.wordWrappedLabel);
    }

    /// <summary>Accepts the user's confirmation before requesting session teardown.</summary>
    private void OnResetClick()
    {
        bool confirmed = EditorUtility.DisplayDialog("重置本地进度",
            "当前进度将备份并清空，包括任务、建筑、英雄、物品和货币。是否重新开始？", "重置", "取消");
        if (confirmed)
            MiniwowOpeningReset.Restart();
    }
}
