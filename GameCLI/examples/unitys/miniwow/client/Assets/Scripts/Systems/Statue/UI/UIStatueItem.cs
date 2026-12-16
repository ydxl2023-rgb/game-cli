using Oathx.Widget;
using UnityEngine;

/// <summary>Bind the original first-row target after filtering and release recycled rows.</summary>
public sealed class UIStatueItem : UIWidget<VMStatueItem>
{
    /// <summary>Task pointer at the actual hit target.</summary>
    [SerializeField]
    private TaskGuideTarget guide;

    /// <summary>Associate only the displayed bag item with its live position.</summary>
    /// <returns>Whether the target was bound.</returns>
    protected override bool Bind()
    {
        guide.BindKey(vm.target);

        return true;
    }

    /// <summary>Release list row bindings when the parent page is destroyed.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
