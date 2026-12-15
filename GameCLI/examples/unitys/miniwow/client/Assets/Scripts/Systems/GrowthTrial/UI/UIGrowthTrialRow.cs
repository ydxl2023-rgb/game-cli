using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Owns the real indexed guide anchor and actual reward origins.</summary>
public sealed class UIGrowthTrialRow : UIWidget<VMGrowthTrialRow>
{
    /// <summary>Guide on the claim action only.</summary>
    [SerializeField]
    private TaskGuideTarget guide;

    /// <summary>Live icons from the horizontal item list.</summary>
    [SerializeField]
    private RectTransform content;

    /// <summary>Fits the bag between the live reward strip and the shared progress and action column.</summary>
    /// <param name="bag">Original centered bag in the safe canvas.</param>
    /// <param name="viewport">Clipped task area below the tab controls.</param>
    /// <returns>Flight destination in world coordinates, preserved across the immediate row reorder.</returns>
    public Vector3 BagDestination(RectTransform bag, RectTransform viewport)
    {
        var action = (RectTransform)guide.transform;
        var last = (RectTransform)content.GetChild(vm.Rewards.Count - 1);
        float left = last.TransformPoint(last.rect.max).x;
        float right = action.TransformPoint(action.rect.min).x;
        var center = bag.position;
        var half = bag.TransformVector(bag.rect.size * .5f);
        if (center.x + half.x > right && right - left >= half.x * 2)
            center.x = (left + right) * .5f;

        center.y = Mathf.Clamp(center.y, viewport.TransformPoint(viewport.rect.min).y + half.y,
            viewport.TransformPoint(viewport.rect.max).y - half.y);

        return center;
    }

    /// <summary>Releases old guide registration immediately, before deferred destruction.</summary>
    /// <param name="refVM">Row being returned.</param>
    public override void Unref(VM refVM)
    {
        guide.BindKey(string.Empty);
        base.Unref(refVM);
    }

    /// <summary>Resolves the displayed icon and frame through the reward widget metadata.</summary>
    /// <param name="index">Reward index.</param>
    /// <param name="icon">Original image.</param>
    /// <param name="frame">Quality frame.</param>
    public void Images(int index, out Image icon, out Image frame)
    {
        var row = content.GetChild(index).GetComponent<Metadata>();
        icon = (Image)System.Linq.Enumerable.First(row.metadatas, entry => entry.name == "icon").components[0];
        frame = (Image)System.Linq.Enumerable.First(row.metadatas, entry => entry.name == "frame").components[0];
    }

    /// <summary>Binds a fresh actual row to the source guide expression.</summary>
    /// <returns>Whether this row owns a binding.</returns>
    protected override bool Bind()
    {
        guide.BindKey($"Activity/TaskActivityPage/Tasks/{vm.index}/GetBtn");

        return true;
    }
}
