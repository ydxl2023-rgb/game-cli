using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Oathx.Widget;

/// <summary>Read-only manor evidence for the existing external continuous session.</summary>
public static class ManorObservation
{
    /// <summary>Send a wheel event through the campaign viewport and report the bound rows.</summary>
    /// <param name="delta">Wheel input or zero for observation only.</param>
    /// <returns>Serialized top hit, handler and bound stage IDs.</returns>
    public static string ScrollCampaign(int delta)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIManorCampaign>();
        var scroll = page.GetComponentInChildren<FancyScrollView.Scroller>();
        var rect = (RectTransform)scroll.transform;
        var canvas = scroll.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)),
            scrollDelta = new Vector2(0, delta)
        };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        var top = hits.First().gameObject;
        var matched = ExecuteEvents.GetEventHandler<IScrollHandler>(top) == scroll.gameObject;
        var rows = scroll.GetComponentsInChildren<IWidget>().Select(x => x.GetVM())
            .OfType<VMManorCampaignStage>().Select(x => x.stageId).ToArray();
        if (matched && delta != 0)
            ExecuteEvents.ExecuteHierarchy(top, pointer, ExecuteEvents.scrollHandler);
        return JsonConvert.SerializeObject(new { delta, top.name, matched, rows });
    }

    /// <summary>Capture the actual equipped hero and the physical controls on the active page.</summary>
    /// <returns>Serialized measurements without mutation of runtime state.</returns>
    public static string Read()
    {
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var forge = manager.QueryEntity<BlacksmithEntity>();
        var hero = forge.CaptureAttributes(home.village, 125);
        var page = UnityEngine.Object.FindObjectOfType<UIManor>();
        var describe = typeof(EquipmentReviewObserver).GetMethod("DescribeButton",
            BindingFlags.Static | BindingFlags.NonPublic);
        var meter = typeof(HomeVillageEntity).GetMethod("ManorProgressFor",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var conditions = Config.Excel.taskConfig.Values.Where(t =>
            t.TaskConditionType == Config.ETaskConditionType.ManorHasGatheredResource
            || t.TaskConditionType == Config.ETaskConditionType.ManorGatherResourceTimes
            || t.TaskConditionType == Config.ETaskConditionType.UpBlessTotalTimes);
        return JsonConvert.SerializeObject(new {
            frame = Time.frameCount,
            stamp = DateTime.UtcNow.Ticks,
            width = Screen.width,
            height = Screen.height,
            hero = new {
                hero.heroId, hero.power, hero.modifiers,
                attack = hero.baseAttack + hero.equipmentAttack,
                health = hero.baseHealth + hero.equipmentHealth,
                armor = hero.baseArmor + hero.equipmentArmor
            },
            conditions = conditions.ToDictionary(t => t.ID, t => (long)meter.Invoke(home.village, new object[] { t })),
            open = page != null,
            rows = page ? ReadField<Text[]>(page, "attributes").Where(v => v.isActiveAndEnabled)
                .Select(v => new {
                    title = Measure(v.transform.parent.Find("name").GetComponent<Text>()),
                    value = Measure(v)
                }).ToArray() : null,
            pages = page ? ReadField<GameObject[]>(page, "pages").Select(p => p.activeInHierarchy).ToArray() : null,
            attackTotal = page ? ReadField<Text[]>(page, "plunderLabels")[12].text : null,
            defenseTotal = page ? ReadField<Text[]>(page, "labels")[9].text : null,
            selection = page ? ReadField<System.Collections.Generic.List<long>>(page, "selection").ToArray() : null,
            buttons = page ? page.GetComponentsInChildren<Button>().Select(b =>
                describe.Invoke(null, new object[] { b })).ToArray() : null,
            notice = page && ReadField<Text>(page, "notice").gameObject.activeInHierarchy
        });
    }

    /// <summary>Read the final row coordinates without changing text or forcing a layout pass.</summary>
    /// <param name="label">Rendered attribute label.</param>
    /// <returns>Bounds in shared row coordinates and the most recent line count.</returns>
    private static object Measure(Text label)
    {
        var box = label.rectTransform;
        var center = box.anchoredPosition + box.rect.center;
        return new {
            label.text,
            y = center.y,
            left = center.x - box.rect.width * .5f,
            right = center.x + box.rect.width * .5f,
            lines = label.cachedTextGenerator.lineCount,
            size = label.cachedTextGenerator.fontSizeUsedForBestFit
        };
    }

    /// <summary>Inspect one private presentation field on the active widget.</summary>
    /// <returns>The existing field value.</returns>
    private static T ReadField<T>(UIManor page, string name)
    {
        return (T)typeof(UIManor).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(page);
    }
}
