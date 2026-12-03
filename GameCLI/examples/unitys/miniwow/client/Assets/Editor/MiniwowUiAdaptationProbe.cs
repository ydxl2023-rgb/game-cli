using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Observes real Editor widgets and exercises their actual raycast controls.</summary>
public static class MiniwowUiAdaptationProbe
{
    /// <summary>Records active widgets, their real controls and actual CanvasScaler settings.</summary>
    /// <returns>Read-only runtime UI observations.</returns>
    public static string Snapshot()
    {
        Canvas.ForceUpdateCanvases();
        var widgets = new JArray();
        foreach (var widget in Object.FindObjectsOfType<IWidget>())
        {
            var buttons = new JArray();
            foreach (var button in widget.GetComponentsInChildren<Button>())
            {
                var rectangle = (RectTransform)button.transform;
                var canvas = button.GetComponentInParent<Canvas>();
                Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera,
                    rectangle.TransformPoint(rectangle.rect.center));
                buttons.Add(new JObject
                {
                    ["name"] = button.name, ["interactable"] = button.interactable,
                    ["center"] = new JArray(point.x, point.y),
                    ["insideScreen"] = point.x >= 0 && point.x <= Screen.width
                        && point.y >= 0 && point.y <= Screen.height
                });
            }
            widgets.Add(new JObject { ["type"] = widget.GetType().Name, ["buttons"] = buttons });
        }
        var canvases = new JArray(Object.FindObjectsOfType<CanvasScaler>().Select(scaler => new JObject
        {
            ["name"] = scaler.name,
            ["reference"] = new JArray(scaler.referenceResolution.x, scaler.referenceResolution.y),
            ["mode"] = scaler.screenMatchMode.ToString(), ["match"] = scaler.matchWidthOrHeight
        }));

        return new JObject
        {
            ["screen"] = new JArray(Screen.width, Screen.height), ["widgets"] = widgets,
            ["canvases"] = canvases
        }.ToString();
    }

    /// <summary>Exercises the real pointer target without directly changing a VM or a business entity.</summary>
    /// <param name="widgetType">Exact active widget type name.</param>
    /// <param name="buttonName">Exact active button name within that widget.</param>
    /// <returns>The accepted control and physical click point.</returns>
    public static string Click(string widgetType, string buttonName)
    {
        var widget = Object.FindObjectsOfType<IWidget>().Single(item => item.GetType().Name == widgetType);
        var button = widget.GetComponentsInChildren<Button>().Single(item => item.name == buttonName);
        if (!button.IsInteractable())
            throw new InvalidOperationException("The actual control is not interactable: " + buttonName);

        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = point, button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != button.gameObject)
            throw new InvalidOperationException("The actual control is obscured: " + buttonName);

        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);

        return new JObject { ["button"] = buttonName, ["point"] = new JArray(point.x, point.y) }.ToString();
    }

    /// <summary>Clears the Console after its diagnostics have been preserved by the caller.</summary>
    public static void ClearConsole()
    {
        typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear",
            BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
    }
}
