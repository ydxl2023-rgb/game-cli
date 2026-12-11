using Oathx.Widget;
using UnityEngine;

/// <summary>Shows original sanctuary upgrade statistics after the aggregate committed the target row.</summary>
[Config("Assets/Data/Widgets/Graveyard/UIGraveyardUpgrade.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIGraveyardUpgrade : UIWidget<VMGraveyardOverlay>
{
    /// <summary>Existing original static screenshot and shade ownership.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Releases the original captured surface before normal page destruction.</summary>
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

    /// <summary>Projects the genuine committed level and its original capacity delta.</summary>
    /// <param name="graveyard">Actual sanctuary rule owner.</param>
    /// <param name="village">Current committed village.</param>
    public void Invalidate(GraveyardEntity graveyard, HomeVillageEntity village)
    {
        if (!vm)
            return;

        int level = village.buildings.Level(graveyard.buildingId);
        var current = Config.Excel.homeBuildingLevelConfig[graveyard.buildingId * 1000 + level];
        int previous = level <= 1 ? 0
            : Config.Excel.homeBuildingLevelConfig[current.ID - 1].Capacity;
        vm.Level = string.Format(CommonText.Get(Config.Excel.TEXT_GRAVEYARD_UPGRADE_LEVEL), level);
        vm.Seconds = current.ReviveSeconds.ToString();
        vm.Capacity = "+" + (current.Capacity - previous);
        vm.CapacityVisible = current.Capacity > previous;
    }

    /// <summary>Binds the original full-background dismissal intention.</summary>
    /// <returns>Whether the original overlay received its input binding.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqGraveyardOverlayClose>;

        return true;
    }
}
