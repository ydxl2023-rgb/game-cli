using System;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Oathx.Widget;

/// <summary>Read editor isolation, scene safety and live button geometry for collection review.</summary>
public static class RelicWindowProbe
{
    /// <summary>Read scene state before normal editor shutdown.</summary>
    /// <returns>Editor state and live controls, without changing input or storage.</returns>
    public static string Inspect()
    {
        var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i));
        var buttons = Selectable.allSelectablesArray.OfType<Button>();
        return JsonConvert.SerializeObject(new
        {
            sandbox = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"),
            playing = EditorApplication.isPlayingOrWillChangePlaymode,
            busy = EditorApplication.isCompiling || EditorApplication.isUpdating,
            scenes = scenes.Select(scene => new { scene.path, scene.isDirty }),
            controls = buttons.Select(button => new
            {
                button.name,
                parent = button.transform.parent.name,
                owner = button.GetComponentInParent<IWidget>()?.GetType().Name,
                enabled = button.IsInteractable(),
                center = RectTransformUtility.WorldToScreenPoint(null, button.transform.position).ToString()
            })
        });
    }
}
