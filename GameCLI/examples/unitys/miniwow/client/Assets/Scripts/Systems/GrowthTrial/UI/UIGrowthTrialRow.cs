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
