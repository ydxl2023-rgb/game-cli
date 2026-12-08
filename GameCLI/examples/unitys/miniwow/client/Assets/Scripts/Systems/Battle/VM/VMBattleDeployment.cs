using Oathx.Widget;

/// <summary>Source deployment presentation bindings.</summary>
public partial class VMBattleDeployment : VM
{
    /// <summary>Returns to Home without another commit.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Original fast deployment intention.</summary>
    [Binding]
    ButtonClick fastClick;

    /// <summary>Shows all owned professions.</summary>
    [Binding]
    ButtonClick allClick;

    /// <summary>Filters owned tanks.</summary>
    [Binding]
    ButtonClick tankClick;

    /// <summary>Filters owned captains.</summary>
    [Binding]
    ButtonClick captainClick;

    /// <summary>Filters owned rangers.</summary>
    [Binding]
    ButtonClick rangerClick;

    /// <summary>Filters owned mages.</summary>
    [Binding]
    ButtonClick mageClick;

    /// <summary>Filters owned healers.</summary>
    [Binding]
    ButtonClick healerClick;

    /// <summary>Reports the unsupported hero detail tab.</summary>
    [Binding]
    ButtonClick heroesTabClick;

    /// <summary>Reports the unsupported pet tab.</summary>
    [Binding]
    ButtonClick petsTabClick;

    /// <summary>Reports the supported local profession guidance.</summary>
    [Binding]
    ButtonClick tradeTipsClick;

    /// <summary>Resolves the visible card index into its actual owned identity.</summary>
    [Binding(typeof(SyncFancyGridClick))]
    FancyGridClick heroesClick;

    /// <summary>Fixed fifteen original deployed slots, bound once.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMBattleDeploymentSlot> slots;

    /// <summary>Actual owned heroes in the source four-column virtual grid.</summary>
    [Binding(typeof(SyncFancyGridScrollView))]
    VList<VMBattleDeploymentHero> heroes;

    /// <summary>Actual deployed count and source village capacity.</summary>
    [Binding(typeof(SyncText))]
    string deploymentCount;

    /// <summary>Actually equipped hero and supported piece counts.</summary>
    [Binding(typeof(SyncText))]
    string equipmentCount;

    /// <summary>Current shared gold currency.</summary>
    [Binding(typeof(SyncText))]
    string gold;

    /// <summary>Current shared gem currency.</summary>
    [Binding(typeof(SyncText))]
    string gems;

    /// <summary>Deployed tank count.</summary>
    [Binding(typeof(SyncText))]
    string tankCount;

    /// <summary>Deployed captain count.</summary>
    [Binding(typeof(SyncText))]
    string captainCount;

    /// <summary>Deployed ranger count.</summary>
    [Binding(typeof(SyncText))]
    string rangerCount;

    /// <summary>Deployed mage count.</summary>
    [Binding(typeof(SyncText))]
    string mageCount;

    /// <summary>Deployed healer count.</summary>
    [Binding(typeof(SyncText))]
    string healerCount;

    /// <summary>Source profession balance guidance.</summary>
    [Binding(typeof(SyncText))]
    string tradeTip;

    /// <summary>Localized transaction feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;
}
