using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects original opening resource bubbles and item flights onto the Home overlay.</summary>
public sealed partial class UIHomeOpening
{
    /// <summary>Original resource bubble mounted at the well or above the player.</summary>
    [SerializeField]
    private RectTransform resourceBubble;

    /// <summary>Original operation bubble mounted above the target building.</summary>
    [SerializeField]
    private RectTransform operationBubble;

    /// <summary>Authored resource flight images, reused for each operation.</summary>
    [SerializeField]
    private RectTransform[] resourceIcons;

    /// <summary>Well button enabled only when the original second collection allows navigation.</summary>
    [SerializeField]
    private Button resourceButton;

    /// <summary>Water cost icon used only by resource-consuming operations.</summary>
    [SerializeField]
    private GameObject operationWater;

    /// <summary>Original construction countdown mounted at the people-bubble point.</summary>
    [SerializeField]
    private RectTransform countdownBubble;

    /// <summary>Original construction progress fill.</summary>
    [SerializeField]
    private Image countdownFill;

    /// <summary>Original gold interaction used by clearing and rescue operations.</summary>
    [SerializeField]
    private GameObject dryOperation;

    /// <summary>Resource-cost operation used only for firefighting.</summary>
    [SerializeField]
    private GameObject waterOperation;

    /// <summary>Original instruction bubble following the hospital's people mount.</summary>
    [SerializeField]
    private RectTransform operationHint;

    /// <summary>World projection supplied by the owning Home runtime.</summary>
    private HomeScene openingScene;

    /// <summary>Authoritative opening data used only to display resource state.</summary>
    private HomeOpening openingData;

    /// <summary>Whether an item flight currently owns the pooled images.</summary>
    private bool resourceFlight;

    /// <summary>Collection flies toward the moving player; consumption has a fixed endpoint.</summary>
    private bool receivingResources;

    /// <summary>Elapsed time since this flight started.</summary>
    private float resourceElapsed;

    /// <summary>Number of original resource icons in the current flight.</summary>
    private int resourceCount;

    /// <summary>Fixed source captured when the operation begins.</summary>
    private Vector3 resourceStart;

    /// <summary>Fixed building endpoint for consumption.</summary>
    private Vector3 resourceEnd;

    /// <summary>Supplies original scene mounts without hierarchy searches.</summary>
    /// <param name="scene">The Home scene projection adapter.</param>
    public void BindScene(HomeScene scene)
    {
        openingScene = scene;
        StopResourceFlight();
    }

    /// <summary>Starts the original staggered resource flight.</summary>
    /// <param name="opening">Current configuration and water amount.</param>
    /// <param name="receiving">Whether the well is sending water to the player.</param>
    public void PlayResourceFlight(HomeOpening opening, bool receiving)
    {
        openingData = opening;
        var config = opening.configuration;
        receivingResources = receiving;
        resourceCount = receiving ? config.ResourceFlyCount
            : Mathf.Min(config.ResourceFlyCount, opening.rescue.WaterCost);
        resourceStart = receiving ? openingScene.GetOpeningWaterSource() - Vector3.up
            : openingScene.GetOpeningPlayerPosition() + Vector3.up * config.ResourceActorHeight;
        resourceEnd = openingScene.GetOpeningResourceTarget() - Vector3.up;
        resourceElapsed = 0f;
        resourceFlight = true;
        if (!receiving)
            vm.RescueVisible = false;
    }

    /// <summary>Follows original world mounts and advances only presentation time.</summary>
    private void LateUpdate()
    {
        if (!openingScene || openingData == null)
            return;

        Vector3 resourcePoint = openingData.fetchingWater ? openingScene.GetOpeningWaterSource()
            : openingScene.GetOpeningPlayerPosition() + Vector3.up * 3f;
        Place(resourceBubble, resourcePoint);
        resourceBubble.localScale = Vector3.one * (openingData.fetchingWater ? 1.25f : 1f);
        Place(operationBubble, openingScene.GetOpeningOperationPoint());
        var canvas = (RectTransform)transform;
        float originalScale = Mathf.Min(canvas.rect.width / 1080f, canvas.rect.height / 2340f);
        waterOperation.transform.localScale = Vector3.one * originalScale;
        countdownBubble.localScale = Vector3.one * originalScale;
        if (recruitButton.gameObject.activeSelf)
        {
            Place(recruitButton, openingScene.GetOpeningHeroPosition() + Vector3.up * 2.5f);
            recruitButton.localScale = Vector3.one * originalScale;
        }
        if (dryOperation.activeSelf)
        {
            Vector3 origin = openingScene.ProjectOpeningPoint(openingScene.GetOpeningOperationPoint());
            Vector3 hint = openingScene.ProjectOpeningPoint(openingScene.GetOpeningResourceTarget()
                + new Vector3(-0.93f, 0f, -2.39f));
            var root = (RectTransform)transform;
            float scale = Mathf.Min(root.rect.width / 1080f, root.rect.height / 2340f);
            dryOperation.transform.localScale = Vector3.one * scale;
            operationHint.localPosition = new Vector3((hint.x - origin.x) * root.rect.width / Screen.width / scale,
                (hint.y - origin.y) * root.rect.height / Screen.height / scale, 0f);
        }
        Place(countdownBubble, openingScene.GetOpeningResourceTarget());
        if (!resourceFlight)
            return;

        resourceElapsed += Time.deltaTime;
        var config = openingData.configuration;
        Vector3 end = receivingResources
            ? openingScene.GetOpeningPlayerPosition() + Vector3.up * config.ResourceActorHeight : resourceEnd;
        Vector3 middle = (resourceStart + end) * 0.5f + Vector3.up * config.ResourceArcHeight;
        for (int index = 0; index < resourceIcons.Length; index++)
        {
            float progress = (resourceElapsed - (index + 1) * config.ResourceFlyInterval)
                / config.ResourceFlyDuration;
            bool visible = index < resourceCount && progress >= 0f && progress < 1f;
            resourceIcons[index].gameObject.SetActive(visible);
            if (!visible)
                continue;

            float inverse = 1f - progress;
            Vector3 point = inverse * inverse * resourceStart + 2f * inverse * progress * middle
                + progress * progress * end;
            Place(resourceIcons[index], point);
        }

        if (resourceElapsed < resourceCount * config.ResourceFlyInterval + config.ResourceFlyDuration)
            return;

        StopResourceFlight();
        if (!receivingResources)
        {
            int remaining = openingData.water - openingData.rescue.WaterCost;
            vm.ObjectiveVisible = remaining > 0;
            vm.WaterCount = remaining.ToString();
        }
    }

    /// <summary>Positions an authored center-anchored element in the overlay coordinate system.</summary>
    /// <param name="target">Authored presentation element.</param>
    /// <param name="point">Original or authoritative world position.</param>
    private void Place(RectTransform target, Vector3 point)
    {
        Vector3 screenPoint = openingScene.ProjectOpeningPoint(point);
        var root = (RectTransform)transform;
        target.anchoredPosition = new Vector2((screenPoint.x / Screen.width - 0.5f) * root.rect.width,
            (screenPoint.y / Screen.height - 0.5f) * root.rect.height);
    }

    /// <summary>Returns all authored icons to their inactive presentation state.</summary>
    private void StopResourceFlight()
    {
        resourceFlight = false;
        foreach (var icon in resourceIcons)
            icon.gameObject.SetActive(false);
    }
}
