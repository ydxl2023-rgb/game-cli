using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Project a noninteractive NPC caption into the Home HUD.</summary>
public sealed class NpcNameView : IDisposable
{
    /// <summary>Owned full-screen caption instance.</summary>
    private readonly GameObject widget;

    /// <summary>Single text element authored in the caption prefab.</summary>
    private readonly RectTransform label;

    /// <summary>NPC followed by the caption.</summary>
    private readonly Transform target;

    /// <summary>World camera used for screen projection.</summary>
    private readonly Camera camera;

    /// <summary>Canvas containing the caption.</summary>
    private readonly Canvas canvas;

    /// <summary>Standing model height plus a small head clearance.</summary>
    private readonly float height;

    /// <summary>Shared projection point for the NPC name and overhead interaction.</summary>
    public Vector3 headPosition => target.position + Vector3.up * height;

    /// <summary>Create a caption with a stable screen-space text size.</summary>
    /// <param name="template">Authored caption prefab.</param>
    /// <param name="parent">Home HUD transform.</param>
    /// <param name="actor">NPC transform.</param>
    /// <param name="viewCamera">World camera.</param>
    /// <param name="name">Localized NPC title.</param>
    public NpcNameView(GameObject template, Transform parent, Transform actor, Camera viewCamera, string name)
    {
        widget = UnityEngine.Object.Instantiate(template, parent, false);
        widget.name = "NpcName_" + actor.name;
        widget.transform.SetAsFirstSibling();
        var text = widget.GetComponentInChildren<Text>(true);
        text.text = name;
        label = text.rectTransform;
        target = actor;
        camera = viewCamera;
        canvas = widget.GetComponentInParent<Canvas>();
        float top = actor.position.y;
        foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            top = Mathf.Max(top, renderer.bounds.max.y);

        height = top - actor.position.y + 0.25f;
        Canvas.willRenderCanvases += OnWillRenderCanvases;
        OnWillRenderCanvases();
    }

    /// <summary>Remove the owned HUD instance when the world closes.</summary>
    public void Dispose()
    {
        Canvas.willRenderCanvases -= OnWillRenderCanvases;
        UnityEngine.Object.Destroy(widget);
    }

    /// <summary>Follow the NPC and hide captions outside the view or before unlock.</summary>
    private void OnWillRenderCanvases()
    {
        var point = camera.WorldToViewportPoint(headPosition);
        bool visible = target.gameObject.activeInHierarchy && point.z > 0f
            && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
        widget.SetActive(visible);
        if (visible)
        {
            var screen = camera.ViewportToScreenPoint(point);
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)widget.transform,
                screen, uiCamera, out var position);
            label.position = position;
        }
    }


}
