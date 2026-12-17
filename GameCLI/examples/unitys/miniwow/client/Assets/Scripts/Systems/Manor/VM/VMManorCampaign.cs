using Oathx.Widget;

/// <summary>Bound campaign lists and local player artwork.</summary>
public partial class VMManorCampaign : VM
{
    /// <summary>Virtual stage rows.</summary>
    [Binding(typeof(SyncFancyView))]
    VList<VMManorCampaignStage> stages;

    /// <summary>Owned heroes in the selected profession.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMArenaHero> heroes;

    /// <summary>Recorded attempts in newest-first order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorCampaignRecord> records;

    /// <summary>Captain avatar.</summary>
    [Binding(typeof(SyncSprite))]
    string captain;

    /// <summary>Result avatar.</summary>
    [Binding(typeof(SyncSprite))]
    string participant;
}
