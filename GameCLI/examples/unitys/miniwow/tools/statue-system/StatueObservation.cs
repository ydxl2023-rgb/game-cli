using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>External geometry observer. Only the existing safe-area preview is adjusted.</summary>
public static class StatueObservation
{
    /// <summary>Compare the actual blacksmith projection with the live prebattle inputs.</summary>
    public static string Equipment()
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIStatue>().Single();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var owner = typeof(UIStatue).GetField("village", flags).GetValue(page);
        var type = typeof(HomeVillageEntity);
        var live = (HomeVillageSave)type.GetField("state", flags).GetValue(owner);
        var copy = (HomeVillageSave)type.GetMethod("CaptureEquipmentView", flags).Invoke(owner, null);
        var capture = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", BindingFlags.Static | BindingFlags.NonPublic,
            null, new[] { typeof(HomeVillageSave), typeof(int) }, null);
        Func<HomeVillageSave,int,long> rating = (save, id) =>
            ((BlacksmithAttributes)capture.Invoke(null, new object[] { save, id })).power;
        return JsonConvert.SerializeObject(new
        {
            detached = copy.statueParts != live.statueParts && copy.totems != live.totems &&
                live.totems.Values.Where(item => item.inStatue).All(item => copy.totems[item.id] != item &&
                copy.totems[item.id].attrList != item.attrList),
            ratings = live.recruit.heroes.Select(id => new { id, full = rating(live,id), smith = rating(copy,id) })
        });
    }

    /// <summary>Read the bounds of actual visible controls and full-screen surfaces.</summary>
    /// <param name="preview">Whether to apply the representative safe area first.</param>
    /// <returns>Device-space bounds and the frame of observation.</returns>
    public static string Geometry(bool preview)
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIStatue>().Single();
        var safe = page.GetComponentInChildren<ViewportSafeArea>();
        if (preview)
        {
            safe.Apply(new Rect(0, 64f / Screen.height, 1, 1 - 160f / Screen.height));
            Canvas.ForceUpdateCanvases();
        }

        var area = (RectTransform)safe.transform;
        var canvas = area.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        object Bounds(RectTransform node)
        {
            var corners = new Vector3[4];
            node.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);

            return new
            {
                node.name,
                left = min.x,
                right = max.x,
                bottom = min.y,
                top = max.y
            };
        }

        return JsonConvert.SerializeObject(new
        {
            Screen.width,
            Screen.height,
            Time.frameCount,
            safe = Bounds(area),
            cards = page.GetComponentsInChildren<UIStatueItem>().Select(card => new {
                ((VMStatueItem)card.GetVM()).instanceId, rect=Bounds((RectTransform)card.transform)
            }),
            buttons = page.GetComponentsInChildren<Button>().Select(b => Bounds((RectTransform)b.transform))
        });
    }
}
