using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

/// <summary>Apply a temporary preview inset to the collection foreground only.</summary>
public static class RelicSafePreview
{
    /// <summary>Use the same normalized area contract as the device component.</summary>
    /// <param name="preview">Simulate the upper cutout and gesture inset.</param>
    /// <returns>Active foreground count and applied normalized bounds.</returns>
    public static string Apply(bool preview)
    {
        if (!MiniwowStore.isolated)
            throw new System.InvalidOperationException("Isolated editor required.");

        var area = preview ? new Rect(0, 72, Screen.width, Screen.height - 168) : Screen.safeArea;
        var normalized = new Rect(area.x / Screen.width, area.y / Screen.height,
            area.width / Screen.width, area.height / Screen.height);
        int count = 0;
        foreach (var layer in Object.FindObjectsOfType<ViewportSafeArea>())
        {
            if (!layer.GetComponentInParent<UIRelicAlbum>() && !layer.GetComponentInParent<UIRelicDraw>())
                continue;

            layer.Apply(normalized);
            count++;
        }

        return JsonConvert.SerializeObject(new { count, area.x, area.y, area.width, area.height });
    }

    /// <summary>Measure visible primary controls in physical viewport pixels.</summary>
    /// <returns>Coordinates of every active collection button, including scroll content.</returns>
    public static string Bounds()
    {
        var buttons = Selectable.allSelectablesArray.OfType<Button>().Where(b =>
            b.GetComponentInParent<UIRelicAlbum>() || b.GetComponentInParent<UIRelicDraw>());
        return JsonConvert.SerializeObject(buttons.Select(button =>
        {
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);

            return new { button.name, x0 = a.x, y0 = a.y, x1 = b.x, y1 = b.y };
        }));
    }
}
