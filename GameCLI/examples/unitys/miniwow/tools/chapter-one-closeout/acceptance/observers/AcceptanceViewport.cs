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

/// <summary>Uses existing safe-area methods on live instances and observes actual control and room geometry.</summary>
public static class AcceptanceViewport
{
    /// <summary>Reads actual Editor size selection without creating or focusing a window.</summary>
    private static JObject EditorViewport()
    {
        var result = new JObject();
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var assembly = typeof(Editor).Assembly;
            var viewType = assembly.GetType("UnityEditor.GameView");
            var view = Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(window => window.GetType() == viewType);
            result["focusedWindow"] = EditorWindow.focusedWindow ? EditorWindow.focusedWindow.GetType().FullName : null;
            if (!view)
                return result;

            int selected = (int)viewType.GetProperty("selectedSizeIndex", flags).GetValue(view);
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var group = sizesType.GetProperty("currentGroup").GetValue(sizes);
            int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            result["selectedIndex"] = selected;
            result["totalSizes"] = count;
            result["windowSize"] = new JArray(view.position.width, view.position.height);
            if (selected >= 0 && selected < count)
            {
                var size = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] { selected });
                result["selectedWidth"] = (int)size.GetType().GetProperty("width").GetValue(size);
                result["selectedHeight"] = (int)size.GetType().GetProperty("height").GetValue(size);
                result["selectedType"] = size.GetType().GetProperty("sizeType").GetValue(size).ToString();
            }
        }
        catch (Exception error)
        {
            result["diagnosticError"] = error.ToString();
        }

        return result;
    }

    /// <summary>Applies the same simulation as the retained native preview to live foreground components.</summary>
    /// <param name="inset">Whether to simulate the documented top96/bottom64 device insets.</param>
    /// <returns>The normalized area applied only to current runtime instances.</returns>
    public static string ApplySafeArea(bool inset)
    {
        var area = inset ? new Rect(0, 64f / Screen.height, 1, 1 - 160f / Screen.height) : new Rect(0, 0, 1, 1);
        foreach (var safe in UnityEngine.Object.FindObjectsOfType<SafeAreaLayout>())
            safe.Apply(area);
        foreach (var safe in UnityEngine.Object.FindObjectsOfType<ViewportSafeArea>())
        {
            var rectangle = (RectTransform)safe.transform;
            rectangle.anchorMin = area.min;
            rectangle.anchorMax = area.max;
            rectangle.offsetMin = Vector2.zero;
            rectangle.offsetMax = Vector2.zero;
        }
        // Native preview invokes these existing safe-rectangle overloads because
        // Screen.safeArea remains the physical Editor rectangle during simulation.
        foreach (var view in UnityEngine.Object.FindObjectsOfType<UIFight>())
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var viewport = (RectTransform)view.transform;
            var overview = (GameObject)typeof(UIFight).GetField("overview", flags).GetValue(view);
            var surfaces = (RawImage[])typeof(UIFight).GetField("surfaces", flags).GetValue(view);
            bool result = overview.activeSelf;
            bool battle = surfaces[0].gameObject.activeSelf;
            if (!result && !battle)
                continue;

            var rectangle = new Rect(viewport.rect.min + Vector2.Scale(viewport.rect.size, area.min),
                Vector2.Scale(viewport.rect.size, area.size));
            string method = result ? "FitResultViewport" : "FitBattleViewport";
            typeof(UIFight).GetMethod(method, flags, null, new[] { typeof(Rect) }, null)
                .Invoke(view, new object[] { rectangle });
        }
        Canvas.ForceUpdateCanvases();

        return new JArray(area.x, area.y, area.width, area.height).ToString();
    }

    /// <summary>Captures actual four-corner bounds, hit owners, texture dimensions and room cameras.</summary>
    /// <returns>Evidence without moving controls or advancing gameplay.</returns>
    public static string Snapshot()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        Canvas.ForceUpdateCanvases();
        var widgets = new JArray();
        foreach (var widget in UnityEngine.Object.FindObjectsOfType<IWidget>())
        {
            var buttons = new JArray();
            foreach (var button in widget.GetComponentsInChildren<Button>())
            {
                var rect = (RectTransform)button.transform;
                var canvas = button.GetComponentInParent<Canvas>();
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var points = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();
                Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                var pointer = new PointerEventData(EventSystem.current) { position = center };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                var target = hits.Count == 0 ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                buttons.Add(new JObject
                {
                    ["name"] = button.name,
                    ["interactable"] = button.IsInteractable(),
                    ["corners"] = new JArray(points.Select(point => new JArray(point.x, point.y))),
                    ["minimum"] = new JArray(points.Min(point => point.x), points.Min(point => point.y)),
                    ["maximum"] = new JArray(points.Max(point => point.x), points.Max(point => point.y)),
                    ["hitOwnsCenter"] = target == button.gameObject,
                    ["topHit"] = target ? target.name : null
                });
            }
            widgets.Add(new JObject { ["type"] = widget.GetType().Name, ["buttons"] = buttons });
        }
        var rooms = new JArray();
        foreach (var room in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var camera = (Camera)typeof(BattleLaneView).GetField("laneCamera", flags).GetValue(room);
            var target = (RenderTexture)typeof(BattleLaneView).GetField("target", flags).GetValue(room);
            var surface = (RectTransform)typeof(BattleLaneView).GetField("surface", flags).GetValue(room);
            rooms.Add(new JObject
            {
                ["room"] = room.GetInstanceID(),
                ["cameraAspect"] = camera.aspect,
                ["texture"] = target ? new JArray(target.width, target.height) : null,
                ["cameraOwnsTexture"] = camera.targetTexture == target,
                ["surface"] = new JArray(surface.rect.width, surface.rect.height)
            });
        }

        return new JObject { ["width"] = Screen.width, ["height"] = Screen.height,
            ["editorViewport"] = EditorViewport(), ["widgets"] = widgets, ["rooms"] = rooms }.ToString();
    }
}
