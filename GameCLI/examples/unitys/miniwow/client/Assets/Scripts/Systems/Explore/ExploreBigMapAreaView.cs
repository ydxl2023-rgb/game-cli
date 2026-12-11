using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects one original BigMapAreaCom at its recovered world-space UI mount.</summary>
public sealed class ExploreBigMapAreaView : MonoBehaviour
{
    /// <summary>Original area label.</summary>
    [SerializeField]
    private Text areaName;

    /// <summary>Original level-range label.</summary>
    [SerializeField]
    private Text level;

    /// <summary>Original calendar countdown label.</summary>
    [SerializeField]
    private Text unlockTime;

    /// <summary>Original controller decorations in unlocked/current/locked/cleared order.</summary>
    [SerializeField]
    private GameObject[] states;

    /// <summary>Original calendar backing and label group.</summary>
    [SerializeField]
    private GameObject countdown;

    /// <summary>Original newest-unviewed-area bubble.</summary>
    [SerializeField]
    private GameObject unviewed;

    /// <summary>Current actual region, retained only for typed click forwarding.</summary>
    private ExploreAreaSnapshot area;

    /// <summary>Parent widget-owned click callback.</summary>
    private Action<int> select;

    /// <summary>Original local bubble placement restored before each viewport projection.</summary>
    private Vector2 unviewedPosition;

    /// <summary>Forwards this mounted area's actual identity.</summary>
    public void Select()
    {
        select(area.configId);
    }

    /// <summary>Projects current business state into the source controller pages.</summary>
    /// <param name="snapshot">Actual region state.</param>
    /// <param name="selection">Parent widget-owned intention callback.</param>
    /// <param name="newest">Whether this is the newest unlocked region in the current stage.</param>
    public void Show(ExploreAreaSnapshot snapshot, Action<int> selection, bool newest)
    {
        area = snapshot;
        select = selection;
        areaName.text = CommonText.Get(area.definition.NameTextID);
        level.text = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_AREA_LEVEL_RANGE),
            area.definition.MinLevel, area.definition.MaxLevel);
        int state = !area.unlocked ? 2 : area.current ? 1 : area.passed ? 3 : 0;
        for (int index = 0; index < states.Length; index++)
            states[index].SetActive(index == state);

        unviewed.SetActive(newest && !area.viewed);
        UpdateCountdown();
    }

    /// <summary>Keeps the original newest-area caption horizontally inside the actual map viewport.</summary>
    /// <param name="viewport">Existing world-map overlay in its current canvas coordinates.</param>
    public void FitHint(RectTransform viewport)
    {
        if (!unviewed.activeInHierarchy)
            return;

        var rectangle = (RectTransform)unviewed.transform;
        rectangle.anchoredPosition = unviewedPosition;
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, rectangle);
        float offset = Mathf.Clamp(0f, viewport.rect.xMin - bounds.min.x, viewport.rect.xMax - bounds.max.x);
        rectangle.position += viewport.TransformVector(new Vector3(offset, 0, 0));
    }

    /// <summary>Retains the authored bubble position without changing its world mount.</summary>
    private void Awake()
    {
        unviewedPosition = ((RectTransform)unviewed.transform).anchoredPosition;
    }

    /// <summary>Refreshes the original calendar display while a page remains open across a day boundary.</summary>
    private void Update()
    {
        UpdateCountdown();
    }

    /// <summary>Formats the remaining real local-calendar gate without treating it as an unlock receipt.</summary>
    private void UpdateCountdown()
    {
        if (area == null)
            return;

        long remaining = area.unlockTicks - DateTime.UtcNow.Ticks;
        bool visible = !area.unlocked && remaining > 0;
        countdown.SetActive(visible);
        if (visible)
            unlockTime.text = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_AREA_LOCK_TIME),
                ExploreAreaTimeText.Format(remaining));
    }
}
