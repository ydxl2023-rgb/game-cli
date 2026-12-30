using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Registers a serialized UI target independently of any task ID or gameplay system.</summary>
[RequireComponent(typeof(Button))]
public sealed class TaskGuideTarget : MonoBehaviour
{
    /// <summary>Live targets exposed by currently open pages.</summary>
    private static readonly Dictionary<string, TaskGuideTarget> targets =
        new Dictionary<string, TaskGuideTarget>();

    /// <summary>Stable target token referenced by guide expressions.</summary>
    [SerializeField]
    private string targetKey;

    /// <summary>Authored noninteractive finger presentation.</summary>
    [SerializeField]
    private GameObject finger;

    /// <summary>The presentation currently waiting for this button.</summary>
    private TaskFingerAction action;

    /// <summary>Transient input region released with the presentation or page.</summary>
    private TaskGuideMask mask;

    /// <summary>Checks whether the requested page has registered its authored target.</summary>
    /// <param name="key">Configured target token.</param>
    /// <param name="target">The available target.</param>
    /// <returns>Whether the target is currently registered.</returns>
    public static bool TryResolve(string key, out TaskGuideTarget target)
    {
        if (targets.TryGetValue(key, out target))
            return true;

        // Deployment and roster share the selected hero tab in the product's combined page.
        if (key == "Hero/DeployHeroPage/PageBottomTab/pageList/1")
            return targets.TryGetValue("Hero/HeroMainPage/pageList/1", out target);

        // The source material hint uses buyBtn for the same TradeMarket BuyBtn.
        const string suffix = "/buyBtn";
        if (key.StartsWith("Shop/TradeMarketPage/SellItems/", StringComparison.Ordinal)
            && key.EndsWith(suffix, StringComparison.Ordinal))
            return targets.TryGetValue(key.Substring(0, key.Length - suffix.Length) + "/BuyBtn", out target);

        return false;
    }

    /// <summary>Resolves a visible target without searching scene paths.</summary>
    /// <param name="key">Configured target token.</param>
    /// <returns>The currently registered target.</returns>
    public static TaskGuideTarget Resolve(string key)
    {
        if (!TryResolve(key, out var target))
            throw new InvalidOperationException("Task guide target is not registered: " + key);

        return target;
    }

    /// <summary>Changes a reusable button's identity without keeping its previous guide alive.</summary>
    /// <param name="key">The original path for the displayed row, or empty to release it.</param>
    public void BindKey(string key)
    {
        if (targetKey != key)
        {
            enabled = false;
            targetKey = key;
        }
        else if (isActiveAndEnabled && !string.IsNullOrEmpty(key))
        {
            // SyncClick.UnSync removes all listeners on a recycled cell, including this observer.
            var click = GetComponent<Button>().onClick;
            click.RemoveListener(OnClicked);
            click.AddListener(OnClicked);
        }

        Select(!string.IsNullOrEmpty(key));
    }

    /// <summary>Selects one contextual list item without registering duplicate target tokens.</summary>
    /// <param name="selected">Whether this live item represents the current guide target.</param>
    public void Select(bool selected)
    {
        if (selected && targets.TryGetValue(targetKey, out var previous) && previous != this)
            previous.enabled = false;

        enabled = selected;
    }

    /// <summary>Tests actual button availability, including inherited canvas group state.</summary>
    /// <returns>Whether the button can currently receive a click.</returns>
    public bool CanShow()
    {
        var button = GetComponent<Button>();

        return isActiveAndEnabled && button.isActiveAndEnabled && button.IsInteractable();
    }

    /// <summary>Waits for the same topmost click handler that would receive a real pointer.</summary>
    /// <param name="request">The guide waiting for a real click.</param>
    /// <param name="strong">Whether to block input outside the target.</param>
    /// <returns>Whether the button is ready and the finger was shown.</returns>
    public bool TryShow(TaskFingerAction request, bool strong)
    {
        if (!CanShow())
            return false;

        var rect = (RectTransform)transform;
        RevealRow(rect);

        var page = GetComponentInParent<Canvas>();
        if (page && !ReceivesClick(rect, page.rootCanvas))
            return false;

        action = request;
        finger.SetActive(true);
        if (page)
            mask = TaskGuideMask.Show(page, rect, request, strong);

        return true;
    }

    /// <summary>Releases only the requesting guide's presentation.</summary>
    /// <param name="request">The owning guide.</param>
    public void Hide(TaskFingerAction request)
    {
        if (action != request)
            return;

        action = null;
        finger.SetActive(false);
        ReleaseMask();
    }

    /// <summary>Registers page-owned identity and observes its existing button.</summary>
    private void OnEnable()
    {
        if (string.IsNullOrEmpty(targetKey))
        {
            enabled = false;

            return;
        }

        if (targets.TryGetValue(targetKey, out var previous) && previous != this)
            previous.enabled = false;

        targets[targetKey] = this;
        finger.SetActive(false);
        GetComponent<Button>().onClick.AddListener(OnClicked);
    }

    /// <summary>Unregisters closed targets and releases any pending presentation.</summary>
    private void OnDisable()
    {
        if (!string.IsNullOrEmpty(targetKey) && targets.TryGetValue(targetKey, out var owner) && owner == this)
            targets.Remove(targetKey);
        GetComponent<Button>().onClick.RemoveListener(OnClicked);
        ReleaseMask();
        if (action != null)
            action.OnTargetClosed();
    }

    /// <summary>Releases input immediately even when destruction is deferred to frame end.</summary>
    private void ReleaseMask()
    {
        if (!mask)
            return;

        mask.gameObject.SetActive(false);
        Destroy(mask.gameObject);
        mask = null;
    }

    /// <summary>Reveals an offscreen row in the live list before verifying the pointer hit.</summary>
    /// <param name="rect">Button on the actual bound row.</param>
    private static void RevealRow(RectTransform rect)
    {
        var list = rect.GetComponentInParent<ScrollRect>();
        if (!list || !list.content || !rect.IsChildOf(list.content))
            return;

        var viewport = list.viewport ? list.viewport : (RectTransform)list.transform;
        var point = viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
        if (viewport.rect.Contains(point))
            return;

        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, list.content);
        list.StopMovement();

        float height = bounds.size.y - viewport.rect.height;
        float width = bounds.size.x - viewport.rect.width;
        if (list.vertical && height > 0)
            list.verticalNormalizedPosition =
                Mathf.Clamp01((point.y - bounds.min.y - viewport.rect.height * .5f) / height);
        if (list.horizontal && width > 0)
            list.horizontalNormalizedPosition =
                Mathf.Clamp01((point.x - bounds.min.x - viewport.rect.width * .5f) / width);
    }

    /// <summary>Checks the center against the current page stack before installing the mask.</summary>
    /// <param name="rect">Actual target in the current layout.</param>
    /// <param name="root">Canvas determining the projection camera.</param>
    /// <returns>Whether the target is visible and receives the top click.</returns>
    private static bool ReceivesClick(RectTransform rect, Canvas root)
    {
        var events = EventSystem.current;
        if (!events)
            return false;

        var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;

        var pointer = new PointerEventData(events) {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center))
        };

        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);

        return hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == rect.gameObject;
    }

    /// <summary>Completes guidance only after the actual button was clicked.</summary>
    private void OnClicked()
    {
        if (action != null)
            action.Finish(true);
    }
}
