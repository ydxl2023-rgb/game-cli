using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reads actual native progress geometry without changing the slider or its value.</summary>
public static class GrowthSliderReview
{
    /// <summary>Checks declared UI-only boundary values and restores the actual inventory-projected slider value.</summary>
    /// <returns>Actual before/after state and zero/partial/full geometry; no inventory or economic method is called.</returns>
    public static string Boundaries()
    {
        var slider = Object.FindObjectsOfType<Slider>().Single(value => value.name == "CapacityProgress");
        float original = slider.value;
        var before = JObject.Parse(Capture());
        var cases = new List<JObject>();
        try
        {
            foreach (float value in new[] { 0f, .2f, 1f })
            {
                slider.SetValueWithoutNotify(value);
                Canvas.ForceUpdateCanvases();
                cases.Add(JObject.Parse(Capture()));
            }
        }
        finally
        {
            slider.SetValueWithoutNotify(original);
            Canvas.ForceUpdateCanvases();
        }
        return JsonConvert.SerializeObject(new { original, before, cases,
            after = JObject.Parse(Capture()), declaredUiOnly = true,
            inventoryFieldsWritten = false, economicMethodsCalled = false, computerUse = false });
    }

    /// <summary>Captures live slider value and actual fill/background bounds for the independent visual review.</summary>
    /// <returns>Current native frame and exact live slider geometry.</returns>
    public static string Capture()
    {
        return JsonConvert.SerializeObject(new { frame = Time.frameCount,
            sliders = Object.FindObjectsOfType<Slider>().Select(value => new {
                value.name, value.minValue, value.maxValue, value.value,
                fill = Rectangle(value.fillRect),
                track = Rectangle((RectTransform)value.transform),
                images = value.GetComponentsInChildren<Image>(true).Select(image => new {
                    image.name, image.type, image.fillAmount,
                    active = image.gameObject.activeInHierarchy,
                    rectangle = Rectangle(image.rectTransform) }) }),
            readOnly = true, computerUse = false });
    }

    /// <summary>Reads the actual rendered screen rectangle and the native anchor arithmetic inputs.</summary>
    /// <param name="rectangle">Current native slider geometry.</param>
    /// <returns>Exact screen corners and local dimensions.</returns>
    private static object Rectangle(RectTransform rectangle)
    {
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var canvas = rectangle.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        return new { rectangle.name,
            rect = new[] { rectangle.rect.width, rectangle.rect.height },
            sizeDelta = new[] { rectangle.sizeDelta.x, rectangle.sizeDelta.y },
            anchorMin = new[] { rectangle.anchorMin.x, rectangle.anchorMin.y },
            anchorMax = new[] { rectangle.anchorMax.x, rectangle.anchorMax.y },
            minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) } };
    }
}
