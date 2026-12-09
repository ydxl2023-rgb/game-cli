using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Independent read-only observations compiled outside the product Assets directory.</summary>
public static class ChapterTwoObserver
{
    /// <summary>Reads actual controls, text, source animation tracks and image references without changing them.</summary>
    /// <returns>Detached observations of the current rendered page.</returns>
    public static string Snapshot()
    {
        return JsonConvert.SerializeObject(new {
            atUtc = DateTime.UtcNow.ToString("O"),
            width = Screen.width,
            height = Screen.height,
            cameras = UnityEngine.Object.FindObjectsOfType<Camera>().Length,
            opening = DescribeOpening(),
            whistle = DescribeWhistle(),
            buttons = UnityEngine.Object.FindObjectsOfType<Button>().Select(DescribeButton),
            texts = UnityEngine.Object.FindObjectsOfType<Text>().Select(text => new {
                text.name,
                text.text,
                path = Path(text.transform),
                color = text.color.ToString(),
                alpha = text.canvasRenderer.GetAlpha()
            }),
            images = UnityEngine.Object.FindObjectsOfType<Image>().Select(image => new {
                image.name,
                path = Path(image.transform),
                sprite = image.sprite ? image.sprite.name : null,
                image.fillAmount,
                color = image.color.ToString(),
                alpha = image.canvasRenderer.GetAlpha()
            }),
            skeletons = UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>().Select(animation => new {
                animation.name,
                path = Path(animation.transform),
                track = animation.AnimationState?.GetCurrent(0)?.Animation.Name,
                trackTime = animation.AnimationState?.GetCurrent(0)?.TrackTime,
                trackDuration = animation.AnimationState?.GetCurrent(0)?.Animation.Duration,
                animation.timeScale
            }),
            graphics = UnityEngine.Object.FindObjectsOfType<SkeletonGraphic>().Select(graphic => new {
                graphic.name,
                path = Path(graphic.transform),
                track = graphic.AnimationState?.GetCurrent(0)?.Animation.Name,
                trackTime = graphic.AnimationState?.GetCurrent(0)?.TrackTime,
                scale = graphic.transform.localScale.ToString(),
                graphic.MeshScale,
                texture = graphic.mainTexture ? graphic.mainTexture.name : null,
                culled = graphic.canvasRenderer.cull
            }),
            widgets = new[] { typeof(UIRecruit), typeof(UIRecruitCall), typeof(UIRecruitWhistle),
                typeof(UIBattleEntry), typeof(UIFight), typeof(UIHomeHospital), typeof(UIInn) }.Select(type => new {
                    type = type.Name,
                    count = UnityEngine.Object.FindObjectsOfType(type).Length
                })
        });
    }

    /// <summary>Reads the opening's real skip-confirmation flag without resuming or pausing the decoder.</summary>
    /// <returns>The live confirmation state, or null outside the opening page.</returns>
    private static object DescribeOpening()
    {
        var view = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();
        if (!view)
            return null;

        return new { confirmVisible = view.vm && view.vm.ConfirmVisible };
    }

    /// <summary>Reads the source input delay and actual fracture acceptance without invoking it.</summary>
    private static object DescribeWhistle()
    {
        var view = UnityEngine.Object.FindObjectOfType<RecruitWhistleView>();
        if (!view)
            return null;

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        return new {
            elapsed = (float)typeof(RecruitWhistleView).GetField("elapsed", flags).GetValue(view),
            inputDelay = (float)typeof(RecruitWhistleView).GetField("inputDelay", flags).GetValue(view),
            fracturing = (bool)typeof(RecruitWhistleView).GetField("fracturing", flags).GetValue(view),
            completed = (bool)typeof(RecruitWhistleView).GetField("completed", flags).GetValue(view)
        };
    }

    /// <summary>Applies the existing safe-rectangle mechanism to runtime instances only.</summary>
    /// <param name="inset">Whether to use the established top96 and bottom64 simulated device insets.</param>
    /// <returns>The normalized safe area used for this observation.</returns>
    public static string ApplySafeArea(bool inset)
    {
        var area = inset ? new Rect(0, 64f / Screen.height, 1, 1 - 160f / Screen.height)
            : new Rect(0, 0, 1, 1);
        foreach (var safe in UnityEngine.Object.FindObjectsOfType<SafeAreaLayout>())
            safe.Apply(area);
        foreach (var safe in UnityEngine.Object.FindObjectsOfType<HomeSafeArea>())
        {
            var rectangle = (RectTransform)safe.transform;
            rectangle.anchorMin = area.min;
            rectangle.anchorMax = area.max;
            rectangle.offsetMin = Vector2.zero;
            rectangle.offsetMax = Vector2.zero;
        }

        Canvas.ForceUpdateCanvases();

        return JsonConvert.SerializeObject(new[] { area.x, area.y, area.width, area.height });
    }

    /// <summary>Records actual control bounds and the top pointer recipient without clicking.</summary>
    /// <param name="button">Live native control.</param>
    /// <returns>Detached geometry and hit ownership.</returns>
    private static object DescribeButton(Button button)
    {
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var points = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();
        var pointer = new PointerEventData(EventSystem.current) {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center))
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        var target = hits.Count == 0 ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);

        return new {
            button.name,
            path = Path(button.transform),
            interactable = button.IsInteractable(),
            minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) },
            hitOwnsCenter = target == button.gameObject,
            topHit = target ? target.name : null
        };
    }

    /// <summary>Builds a diagnostic path without using it to locate or bind product controls.</summary>
    /// <param name="transform">Actual component owner.</param>
    /// <returns>The current hierarchy path for evidence.</returns>
    private static string Path(Transform transform)
    {
        return transform.parent ? Path(transform.parent) + "/" + transform.name : transform.name;
    }
}
