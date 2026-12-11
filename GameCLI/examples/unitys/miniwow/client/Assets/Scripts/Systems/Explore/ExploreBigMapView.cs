using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Displays the recovered WorldMap with its source drag, focus and cloud-parallax mechanism.</summary>
public sealed class ExploreBigMapView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    /// <summary>Native WorldMap hierarchy detached from the overlay canvas while this page owns it.</summary>
    [SerializeField]
    private Transform worldRoot;

    /// <summary>Private recovered map camera, separate from the Home camera stack.</summary>
    [SerializeField]
    private Camera mapCamera;

    /// <summary>Full-page native camera projection.</summary>
    [SerializeField]
    private RawImage surface;

    /// <summary>Overlay whose fixed mounts follow original world-space UI targets.</summary>
    [SerializeField]
    private RectTransform overlay;

    /// <summary>Original world stage roots in numeric configuration order.</summary>
    [SerializeField]
    private GameObject[] stages;

    /// <summary>Original stage background bounds used by the source drag limiter.</summary>
    [SerializeField]
    private SpriteRenderer[] backgrounds;

    /// <summary>Original third-area focus anchors, in stage order.</summary>
    [SerializeField]
    private Transform[] focusAnchors;

    /// <summary>Original region sprites, in numeric area order.</summary>
    [SerializeField]
    private SpriteRenderer[] regions;

    /// <summary>Original unlocked region artwork in numeric area order.</summary>
    [SerializeField]
    private Sprite[] unlockedSprites;

    /// <summary>Original locked region artwork in numeric area order.</summary>
    [SerializeField]
    private Sprite[] lockedSprites;

    /// <summary>Original uiTarget transforms paired with the twenty region components.</summary>
    [SerializeField]
    private Transform[] mounts;

    /// <summary>Original BigMapAreaCom instances at their source world mounts.</summary>
    [SerializeField]
    private ExploreBigMapAreaView[] areas;

    /// <summary>Original cloud roots, in stage order.</summary>
    [SerializeField]
    private Transform[] clouds;

    /// <summary>Original cloud world positions frozen by native authoring.</summary>
    [SerializeField]
    private Vector3[] cloudOrigins;

    /// <summary>Original next-stage lock hint root.</summary>
    [SerializeField]
    private RectTransform lockHint;

    /// <summary>Original next-stage condition caption.</summary>
    [SerializeField]
    private Text lockCaption;

    /// <summary>Original next-stage lock mount, in stage order.</summary>
    [SerializeField]
    private Transform[] lockMounts;

    /// <summary>Original current-region particle hierarchy owned by this recovered map instance.</summary>
    [SerializeField]
    private GameObject selectionEffect;

    /// <summary>Original graph origins projected from each actual mounted area component.</summary>
    [SerializeField]
    private RectTransform[] selectionPoints;

    /// <summary>Original effect root scale retained independently from projection scaling.</summary>
    [SerializeField]
    private Vector3 selectionScale;

    /// <summary>Owned render target released when this actual map closes.</summary>
    private RenderTexture target;

    /// <summary>Current detached stage states used only for visibility and focus.</summary>
    private ExploreStageSnapshot[] stageStates;

    /// <summary>Current detached area states used only for focus and artwork.</summary>
    private ExploreAreaSnapshot[] areaStates;

    /// <summary>Parent Widget-owned focused-stage callback.</summary>
    private Action<int> focused;

    /// <summary>Original drag-start screen coordinate.</summary>
    private Vector2 dragStart;

    /// <summary>Original drag-start camera position.</summary>
    private Vector3 cameraStart;

    /// <summary>Smoothed camera destination, equivalent to the original touch controller.</summary>
    private Vector3 destination;

    /// <summary>Actual visible-stage drag lower bound.</summary>
    private float minimumY;

    /// <summary>Actual visible-stage drag upper bound.</summary>
    private float maximumY;

    /// <summary>Source cloud-parallax origin following the initial current-area focus.</summary>
    private float parallaxOrigin;

    /// <summary>Current focused stage, independent from the selected business area.</summary>
    private int focusedStage;

    /// <summary>Projects actual region states and focuses the source current-area transform on first open.</summary>
    /// <param name="currentAreas">All original areas with authoritative state.</param>
    /// <param name="currentStages">All original stages with source visibility.</param>
    /// <param name="selected">Widget-owned actual area intention.</param>
    /// <param name="stageFocused">Widget-owned original continent caption.</param>
    public void Show(ExploreAreaSnapshot[] currentAreas, ExploreStageSnapshot[] currentStages,
        Action<int> selected, Action<int> stageFocused)
    {
        bool first = areaStates == null;
        if (first)
        {
            worldRoot.SetParent(null, false);
            worldRoot.position = new Vector3(10000, 10000, 0);
            worldRoot.localScale = Vector3.one;
        }
        areaStates = currentAreas;
        stageStates = currentStages;
        focused = stageFocused;
        foreach (var stage in currentStages)
            stages[stage.configId - 1].SetActive(stage.visible);

        foreach (var area in currentAreas)
        {
            int index = area.configId - 1;
            regions[index].sprite = area.unlocked ? unlockedSprites[index] : lockedSprites[index];
            areas[index].gameObject.SetActive(area.visible);
            int newest = currentAreas.Where(item => item.stageId == area.stageId && item.unlocked)
                .Select(item => item.configId).DefaultIfEmpty().Max();
            areas[index].Show(area, selected, newest == area.configId);
        }

        ResizeTarget();
        UpdateDragBounds();
        if (first)
        {
            var current = currentAreas.Single(item => item.current);
            destination = mapCamera.transform.localPosition;
            destination.y = Mathf.Clamp(mapCamera.transform.parent.InverseTransformPoint(
                regions[current.configId - 1].transform.position).y,
                minimumY, maximumY);
            mapCamera.transform.localPosition = destination;
            parallaxOrigin = destination.y;
            focusedStage = current.stageId;
            focused(focusedStage);
        }
        UpdateMounts();
    }

    /// <summary>Begins the original direct vertical swipe.</summary>
    /// <param name="eventData">Actual EventSystem pointer event.</param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        dragStart = eventData.position;
        cameraStart = mapCamera.transform.localPosition;
    }

    /// <summary>Applies the original 0.015 source-pixel drag coefficient and rubber damping.</summary>
    /// <param name="eventData">Actual EventSystem pointer event.</param>
    public void OnDrag(PointerEventData eventData)
    {
        float sourceScale = 720f / overlay.rect.width;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, dragStart,
            eventData.pressEventCamera, out var start);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, eventData.position,
            eventData.pressEventCamera, out var current);
        float sourceDelta = -(current.y - start.y) * sourceScale;
        destination = cameraStart;
        destination.y = SoftClamp(cameraStart.y + sourceDelta * .015f);
    }

    /// <summary>Releases the camera towards the actual visible-stage range.</summary>
    /// <param name="eventData">Actual EventSystem pointer event.</param>
    public void OnEndDrag(PointerEventData eventData)
    {
        destination.y = Mathf.Clamp(destination.y, minimumY, maximumY);
    }

    /// <summary>Releases only this page's render target.</summary>
    private void OnDestroy()
    {
        if (mapCamera)
            mapCamera.targetTexture = null;
        if (surface)
            surface.texture = null;
        if (target)
        {
            target.Release();
            Destroy(target);
        }
        if (worldRoot)
            Destroy(worldRoot.gameObject);
    }

    /// <summary>Advances native camera smoothing, source cloud parallax and mounted original controls.</summary>
    private void LateUpdate()
    {
        if (areaStates == null)
            return;

        ResizeTarget();
        mapCamera.transform.localPosition = Vector3.Lerp(mapCamera.transform.localPosition,
            destination, .2f * 60f * Time.unscaledDeltaTime);
        float y = mapCamera.transform.localPosition.y;
        foreach (var stage in stageStates.Where(item => item.visible))
        {
            int index = stage.configId - 1;
            if (index >= clouds.Length)
                continue;

            var origin = cloudOrigins[index];
            clouds[index].localPosition = origin + Vector3.up * ((y - parallaxOrigin) * -.100000024f);
        }

        int focus = stageStates.First(item => item.visible).configId;
        foreach (var stage in stageStates.Where(item => item.visible))
        {
            float anchor = mapCamera.transform.parent.InverseTransformPoint(
                focusAnchors[stage.configId - 1].position).y - mapCamera.orthographicSize;
            if (y >= anchor)
                focus = stage.configId;
        }
        if (focusedStage != focus)
        {
            focusedStage = focus;
            focused(focus);
        }
        UpdateMounts();
    }

    /// <summary>Projects source uiTarget positions into the actual full-page render rectangle.</summary>
    private void UpdateMounts()
    {
        for (int index = 0; index < areas.Length; index++)
        {
            ((RectTransform)areas[index].transform).anchoredPosition = Project(mounts[index].position);
            areas[index].FitHint(overlay);
        }

        int next = stageStates.Where(item => item.visible).Max(item => item.configId) + 1;
        bool visible = next <= lockMounts.Length && lockMounts[next - 1]
            && maximumY - mapCamera.transform.localPosition.y <= 2.1f
            && !stageStates.Single(item => item.configId == focusedStage).unlocked;
        lockHint.gameObject.SetActive(visible);
        if (visible)
        {
            var position = lockMounts[next - 1].position;
            float top = mapCamera.transform.position.y + mapCamera.orthographicSize;
            position.y += Mathf.Min(0, top - position.y);
            lockHint.anchoredPosition = Project(position);
            lockCaption.text = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_AREA_LOCK_STAGE),
                CommonText.Get(stageStates.Single(item => item.configId == focusedStage).definition.NameTextID));
        }
        UpdateSelectionEffect();
    }

    /// <summary>Projects the original UI effect into the existing private world-map camera.</summary>
    private void UpdateSelectionEffect()
    {
        if (!selectionEffect)
            return;

        var current = areaStates.SingleOrDefault(area => area.current && area.unlocked && area.visible);
        selectionEffect.SetActive(current != null);
        if (current == null)
            return;

        var origin = overlay.InverseTransformPoint(selectionPoints[current.configId - 1].position);
        var point = new Vector3((origin.x - overlay.rect.xMin) / overlay.rect.width,
            (origin.y - overlay.rect.yMin) / overlay.rect.height, 5);
        selectionEffect.transform.position = mapCamera.ViewportToWorldPoint(point);
        float sourcePixelsPerWorldUnit = 156;
        float canvasScale = overlay.rect.width / 720;
        float projected = sourcePixelsPerWorldUnit * canvasScale * 2 * mapCamera.orthographicSize
            / overlay.rect.height;
        selectionEffect.transform.localScale = selectionScale * projected;
    }

    /// <summary>Converts source world positions into bottom-left overlay coordinates.</summary>
    /// <param name="position">Original mount position.</param>
    /// <returns>Current overlay anchor position.</returns>
    private Vector2 Project(Vector3 position)
    {
        var projected = mapCamera.WorldToViewportPoint(position);

        return new Vector2(projected.x * overlay.rect.width, projected.y * overlay.rect.height);
    }

    /// <summary>Retains the original bounds plus four-world-unit drag edge allowance.</summary>
    private void UpdateDragBounds()
    {
        var visible = stageStates.Where(item => item.visible).Select(item => backgrounds[item.configId - 1]);
        var parent = mapCamera.transform.parent;
        minimumY = Mathf.Max(-21.1f, visible.Min(item => parent.InverseTransformPoint(item.bounds.min).y)
            + mapCamera.orthographicSize - 4);
        maximumY = Mathf.Min(19.6f, visible.Max(item => parent.InverseTransformPoint(item.bounds.max).y)
            - mapCamera.orthographicSize + 4);
        if (minimumY > maximumY)
        {
            minimumY = (minimumY + maximumY) * .5f;
            maximumY = minimumY;
        }
    }

    /// <summary>Applies the original touch controller's rational rubber-band damping.</summary>
    /// <param name="value">Requested camera-local Y.</param>
    /// <returns>Rubber-damped camera-local Y.</returns>
    private float SoftClamp(float value)
    {
        if (value > maximumY)
            value = maximumY + (1f - 1f / (.4f * (value - maximumY) + 1f)) / .4f;
        else if (value < minimumY)
            value = minimumY - (1f - 1f / (.4f * (minimumY - value) + 1f)) / .4f;

        return Mathf.Clamp(value, -21.1f, 19.6f);
    }

    /// <summary>Maintains width-based projection and releases obsolete targets after viewport changes.</summary>
    private void ResizeTarget()
    {
        int width = Mathf.Max(1, Mathf.RoundToInt(overlay.rect.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(overlay.rect.height));
        if (target && target.width == width && target.height == height)
            return;

        if (target)
        {
            target.Release();
            Destroy(target);
        }
        target = new RenderTexture(width, height, 24);
        target.Create();
        mapCamera.targetTexture = target;
        surface.texture = target;
        mapCamera.orthographicSize = 8.3f * ((float)height / width) / (1560f / 720f);
        if (stageStates != null)
            UpdateDragBounds();
    }
}
