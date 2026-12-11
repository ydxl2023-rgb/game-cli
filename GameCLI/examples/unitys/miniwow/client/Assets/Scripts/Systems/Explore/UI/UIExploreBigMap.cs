using System;
using System.Linq;
using Oathx.Widget;
using UnityEngine;

/// <summary>Opens the original continent map from its source switch-map control.</summary>
public sealed class ReqExploreAreaOpen : UIRequestEvent { }

/// <summary>Closes the original continent map without changing departure intent.</summary>
public sealed class ReqExploreAreaClose : UIRequestEvent { }

/// <summary>Selects a particular original area through the existing aggregate transaction.</summary>
public sealed class ReqExploreAreaSelect : UIRequestEvent
{
    /// <summary>Original area identity carried by the actual raycast target.</summary>
    public int areaId
    { get; set; }
}

/// <summary>Reports a committed area selection so the existing map owner can reopen its page.</summary>
public sealed class ExploreAreaSelected : Oathx.Core.IEvent { }

/// <summary>Projects the original continent map and emits typed area-selection intentions.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreBigMap.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIExploreBigMap : UIWidget<VMExploreBigMap>
{
    /// <summary>Native source world-map camera, drag behavior and area mounts.</summary>
    [SerializeField]
    private ExploreBigMapView map;

    /// <summary>Projects the single authoritative region owner without creating another unlock state.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <param name="village">Current aggregate snapshot owner.</param>
    public void Invalidate(ExploreEntity explore, HomeVillageEntity village)
    {
        if (!vm)
            return;

        var saved = village.Snapshot();
        map.Show(explore.ReadAreas(saved, DateTime.UtcNow.Ticks), explore.ReadStages(saved),
            SelectArea, FocusStage);
    }

    /// <summary>Projects the actual unmet gate for the clicked area.</summary>
    /// <param name="area">Actual clicked area snapshot.</param>
    public void ShowLocked(ExploreAreaSnapshot area)
    {
        if (!vm)
            return;

        vm.Feedback = area.unlockTicks > DateTime.UtcNow.Ticks
            ? CommonText.Get(Config.Excel.TEXT_EXPLORE_AREA_LOCK_NOT_READY)
            : string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_AREA_LOCK_BATTLE),
                CommonText.Get(area.requiredBattleTextId));
    }

    /// <summary>Connects only the original close button; native area mounts use their actual identities.</summary>
    /// <returns>Whether the live binding accepted these intentions.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.CloseClick = Send<ReqExploreAreaClose>;
        vm.Feedback = string.Empty;

        return true;
    }

    /// <summary>Sends the clicked original region identity without changing business state.</summary>
    /// <param name="areaId">Actual clicked region.</param>
    private void SelectArea(int areaId)
    {
        Send(new ReqExploreAreaSelect { areaId = areaId });
    }

    /// <summary>Updates the original focused continent name during dragging.</summary>
    /// <param name="stageId">Actual focused stage.</param>
    private void FocusStage(int stageId)
    {
        if (!vm)
            return;

        vm.Title = CommonText.Get(Config.Excel.exploreStageConfig[stageId].NameTextID);
    }
}
