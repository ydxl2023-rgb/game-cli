using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>External acceptance-only live footer geometry and style telemetry.</summary>
public static class IndependentMapControls
{
    /// <summary>Reads the delivered active page without changing its state.</summary>
    public static string Snapshot()
    {
        var page = Object.FindObjectOfType<UIBattleEntry>();
        var nodes = page.GetComponentsInChildren<RectTransform>(true);
        var close = nodes.Single(node => node.name == "CloseClick");
        var region = nodes.Single(node => node.name == "RegionLabel");
        var text = nodes.Single(node => node.name == "RegionText").GetComponent<Text>();
        var outline = text.GetComponent<Outline>();
        var motion = (Animation)typeof(UIBattleEntry).GetField("mapEntrance", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(page);
        return JsonConvert.SerializeObject(new {
            width = Screen.width, height = Screen.height, frame = Time.frameCount,
            pageInstance = page.GetInstanceID(), entranceTime = motion[BattleEntryAnimationNames.mapEntrance].time,
            close = Rect(close), region = Rect(region),
            caption = text.text, text.fontSize, fontPath = AssetDatabase.GetAssetPath(text.font),
            color = new[] { text.color.r, text.color.g, text.color.b, text.color.a },
            outlineColor = new[] { outline.effectColor.r, outline.effectColor.g, outline.effectColor.b, outline.effectColor.a },
            outlineDistance = new[] { outline.effectDistance.x, outline.effectDistance.y },
            textPosition = new[] { text.rectTransform.anchoredPosition.x, text.rectTransform.anchoredPosition.y }
        });
    }

    /// <summary>Measures actual screen bounds after all parent transforms and source scales.</summary>
    private static object Rect(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        float left = points.Min(point => point.x);
        float right = points.Max(point => point.x);
        float bottom = points.Min(point => point.y);
        float top = points.Max(point => point.y);
        return new { active = rect.gameObject.activeInHierarchy,
            nativeSize = new[] { rect.rect.width, rect.rect.height },
            localScale = new[] { rect.localScale.x, rect.localScale.y },
            screenSize = new[] { right - left, top - bottom },
            screenCenterFromTop = new[] { (left + right) / 2, Screen.height - (top + bottom) / 2 } };
    }
}
