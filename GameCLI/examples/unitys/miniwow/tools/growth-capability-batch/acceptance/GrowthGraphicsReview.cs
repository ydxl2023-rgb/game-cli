using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>External read-only graphics-API and actual popup texture metadata, without any presentation mutation.</summary>
public static class GrowthGraphicsReview
{
    /// <summary>Reads actual inherited render and input layers for a Top page that has no local Canvas.</summary>
    /// <param name="type">Concrete current page type name.</param>
    /// <returns>The exact live ancestry component identities and active states.</returns>
    public static string Layers(string type)
    {
        var page = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .Single(value => value.GetType().Name == type);
        return JsonConvert.SerializeObject(new { type, active = page.gameObject.activeInHierarchy,
            canvases = page.GetComponentsInParent<Canvas>(true).Select(value => new {
                id = value.GetInstanceID(), value.name, value.enabled,
                active = value.gameObject.activeInHierarchy, value.overrideSorting, value.sortingOrder }),
            raycasters = page.GetComponentsInParent<GraphicRaycaster>(true).Select(value => new {
                id = value.GetInstanceID(), value.name, value.enabled,
                active = value.gameObject.activeInHierarchy }), readOnly = true });
    }

    /// <summary>Reads the actual active snapshot UV and native graphics convention in the current rendered session.</summary>
    /// <returns>Current frame, API flags, actual native image UV and texture metadata.</returns>
    public static string Capture()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        return JsonConvert.SerializeObject(new { frame = Time.frameCount,
            utc = DateTime.UtcNow.ToString("O"),
            graphicsDeviceType = SystemInfo.graphicsDeviceType.ToString(),
            SystemInfo.graphicsUVStartsAtTop,
            platform = Application.platform.ToString(),
            width = Screen.width, height = Screen.height,
            snapshots = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(value => value.GetType().Name == "GrowthPopupBackdrop").Select(value =>
                {
                    var image = (RawImage)value.GetType().GetField("snapshot", flags).GetValue(value);
                    var texture = image.texture as RenderTexture;
                    return new { value.name, active = value.gameObject.activeInHierarchy,
                        uvRect = new[] { image.uvRect.x, image.uvRect.y, image.uvRect.width, image.uvRect.height },
                        localScale = new[] { image.transform.localScale.x, image.transform.localScale.y },
                        texture = texture ? new { instance = texture.GetInstanceID(), texture.name,
                            texture.width, texture.height, texture.sRGB,
                            format = texture.graphicsFormat.ToString(), filterMode = texture.filterMode.ToString(),
                            created = texture.IsCreated() } : null };
                }),
            readOnly = true, computerUse = false });
    }
}
