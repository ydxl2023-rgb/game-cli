using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Read-only capture of the actual activity and its emitted observations.</summary>
public static class FirstRechargeObserver
{
    private static readonly List<object> events = new List<object>();

    public static int Listen()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var owner = plugin.Query<FirstRechargeSystem>();
        return owner.Subscribe<TaskProgressReported>(OnProgress);
    }

    private static void OnProgress(TaskProgressReported value)
    {
        if (value.condition != Config.ETaskConditionType.OpenSystem)
            return;

        var page = Object.FindObjectOfType<UIFirstRecharge>();
        events.Add(new { value.param1, value.value, value.taskId, frame = Time.frameCount,
            stamp = DateTime.UtcNow.Ticks, rendered = page && page.IsPresented(),
            isolated = Config.Excel.taskConfig.Values.Where(r => r.TaskConditionType == value.condition)
                .Select(row => {
                    var detached = new TaskEntity(row);
                    bool accepted = detached.Apply(value);
                    bool duplicate = detached.Apply(value);
                    return new { row.ID, row.Param1, accepted, duplicate, detached.progress };
                }).ToArray() });
    }

    private static float[] Bounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var a = RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
        var b = RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        return new[] { a.x, a.y, b.x, b.y };
    }

    private static string early;
    public static void Arm()
    {
        early=null;
        Canvas.preWillRenderCanvases += TryClose;
    }

    private static void TryClose()
    {
        var page=Object.FindObjectOfType<UIFirstRecharge>();
        if(!page)return;
        var ready=page.IsPresented();
        Canvas.preWillRenderCanvases -= TryClose;
        var click=Chapter076Observer.Pointer("CloseClick",0,true);
        if(click=="null")Canvas.preWillRenderCanvases += TryClose;
        else early=JsonConvert.SerializeObject(new {ready,click});
    }

    public static string Disarm()
    {
        Canvas.preWillRenderCanvases -= TryClose;
        return early??"null";
    }

    public static string State()
    {
        var page = Object.FindObjectOfType<UIFirstRecharge>();
        var entry = Object.FindObjectsOfType<UIHomeEntry>().FirstOrDefault(e => e.vm && e.vm.entryId == 104);
        TaskGuideTarget target;
        bool found = TaskGuideTarget.TryResolve("Main/MainPage/ActivityButtonListCom/Activities/0",out target);
        return JsonConvert.SerializeObject(new {
            stamp = DateTime.UtcNow.Ticks, frame = Time.frameCount, events, width = Screen.width, height = Screen.height,
            guide = found && entry && target.GetComponentInParent<UIHomeEntry>() == entry,
            entry = entry && entry.vm.Visible && !entry.vm.Locked,
            open = page != null, ready = page && page.IsPresented(),
            materials = Object.FindObjectsOfType<Graphic>().Where(g=>g.GetComponentInParent<UIFirstRecharge>() && !(g is Image)).Select(g=>new {g.name,shader=g.material.shader.name,supported=g.material.shader.isSupported}),
            effects = Object.FindObjectsOfType<ParticleSystem>().Select(p=>new {p.name,p.isPlaying,p.particleCount}),
            live = Object.FindObjectsOfType<UIFirstRecharge>().Length,
            details = !page ? null : new { page.vm.Price, page.vm.FeaturedName, page.vm.PreviewVisible,
                page.vm.PreviewName, page.vm.PreviewOwned, page.vm.HeroVisible, page.vm.StatueVisible,
                page.vm.BubbleVisible, page.vm.BubbleName, page.vm.FeedbackVisible },
            buttons = !page ? null : page.GetComponentsInChildren<Button>().Select(b =>
                new { b.name, rect = Bounds((RectTransform)b.transform), enabled = b.IsInteractable() }),
            artwork = !page ? null : page.GetComponentsInChildren<Image>().Select(g =>
                new { g.name, sprite = g.sprite ? g.sprite.name : null, shader = g.material.shader.name,
                    supported = g.material.shader.isSupported, rect = Bounds(g.rectTransform) }),
            labels = !page ? null : page.GetComponentsInChildren<Text>().Select(t => new { t.name,t.text })
        });
    }
}


