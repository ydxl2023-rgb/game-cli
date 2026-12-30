using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Bind the task sweep to the serialized completed plate without runtime allocation.</summary>
public static class MiniwowHomeHighlightSetup
{
    /// <summary>Reapply after rebuilding the home HUD.</summary>
    public static void Install()
    {
        const string path = "Assets/Data/Widgets/Home/UIHome.prefab";
        using (var edit = new PrefabUtility.EditPrefabContentsScope(path))
        {
            var plate = edit.prefabContentsRoot.GetComponentsInChildren<RectTransform>(true)
                .Single(item => item.name == "TaskCompleted");
            var existing = plate.Find(nameof(HomeTaskHighlight));
            if (existing)
                return;

            var child = new GameObject(nameof(HomeTaskHighlight), typeof(RectTransform));
            child.layer = plate.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(plate, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            child.AddComponent<HomeTaskHighlight>().raycastTarget = false;
        }
    }
}
