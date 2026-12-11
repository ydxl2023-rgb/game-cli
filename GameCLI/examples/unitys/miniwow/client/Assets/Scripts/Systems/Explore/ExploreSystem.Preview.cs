using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Owns the original complete reward preview through the existing map and Widget lifecycle.</summary>
public sealed partial class ExploreSystem
{
    /// <summary>Opens only the actual currently displayed area's complete original item list.</summary>
    /// <param name="message">Actual original common-item thumbnail intention.</param>
    private void OnRewardPreviewOpen(ReqExploreRewardPreviewOpen message)
    {
        if (!IsActive() || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var map)
            || map.ReadArea() != message.areaId || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (explore.ReadCurrentArea(home.village.Snapshot()) != message.areaId)
            return;

        var definition = Config.Excel.exploreAreaConfig[message.areaId];

        UISystem.GetSingleton().OpenWidget<UIExploreRewardPreview>(widget =>
        {
            if (widget && !widget.Invalidate(definition, map))
                CloseRewardPreview();
        });
    }

    /// <summary>Reads the current owned quantity for a real item already present in this loaded preview.</summary>
    /// <param name="message">Actual original common-item input.</param>
    private void OnRewardPreviewItem(ReqExploreRewardPreviewItem message)
    {
        if (!IsActive() || !UISystem.GetSingleton().TryGetWidget<UIExploreRewardPreview>(out var widget)
            || !Config.Excel.exploreAreaConfig[widget.ReadArea()].RewardItemIDs.Contains(message.itemId)
            || !message.source || !message.source.transform.IsChildOf(widget.transform))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        widget.ShowItem(Config.Excel.homeBuildingItemConfig[message.itemId],
            home.village.Count(message.itemId), message.source);
    }

    /// <summary>Dismisses this read-only original preview without consuming any configured reward.</summary>
    /// <param name="message">Actual original full-page close intention.</param>
    private void OnRewardPreviewClose(ReqExploreRewardPreviewClose message)
    {
        CloseRewardPreview();
    }

    /// <summary>Cancels loading or closes the actual preview when initialization or its capture is rejected.</summary>
    private void CloseRewardPreview()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreRewardPreview)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
