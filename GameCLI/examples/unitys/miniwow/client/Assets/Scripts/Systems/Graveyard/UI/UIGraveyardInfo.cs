using Oathx.Widget;
using UnityEngine;

/// <summary>Original sanctuary explanation, separate from revival state and economy.</summary>
[Config("Assets/Data/Widgets/Graveyard/UIGraveyardInfo.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIGraveyardInfo : UIWidget<VMGraveyardInfo>
{
    /// <summary>Existing original static screenshot and shade ownership.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Releases the original captured surface before normal explanation destruction.</summary>
    /// <param name="complete">Existing framework close completion.</param>
    public override void Close(System.Action complete)
    {
        backdrop.Release();

        base.Close(complete);
    }

    /// <summary>Captures the actual preceding frame through the existing popup presentation owner.</summary>
    /// <returns>Whether the original capture was accepted.</returns>
    public bool PrepareBackdrop()
    {
        return backdrop.Capture(null);
    }

    /// <summary>Binds the original explanation dismissal.</summary>
    /// <returns>Whether the original explanation input was bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqGraveyardOverlayClose>;

        return true;
    }
}
