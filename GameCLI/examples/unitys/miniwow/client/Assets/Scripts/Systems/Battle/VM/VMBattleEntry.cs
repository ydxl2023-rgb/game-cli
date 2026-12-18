using Oathx.Widget;

/// <summary>Bindings for the original map and first-stage list.</summary>
public partial class VMBattleEntry : VM
{
    /// <summary>Map entrance click.</summary>
    [Binding]
    ButtonClick stageClick;


    /// <summary>Gather intention.</summary>
    [Binding]
    ButtonClick gatherClick;

    /// <summary>Returns from the level list to the area map.</summary>
    [Binding]
    ButtonClick stageBackClick;

    /// <summary>Page closure.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Original scene title.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Original title repeated on the stage panel.</summary>
    [Binding(typeof(SyncText))]
    string detailTitle;

    /// <summary>Original first-stage name.</summary>
    [Binding(typeof(SyncText))]
    string stageName;


    /// <summary>Original area description.</summary>
    [Binding(typeof(SyncText))]
    string description;

    /// <summary>Original recommended power.</summary>
    [Binding(typeof(SyncText))]
    string power;

    /// <summary>Numerical recommended power beside its original icon.</summary>
    [Binding(typeof(SyncText))]
    string powerNumber;

    /// <summary>Original order signature below the area description.</summary>
    [Binding(typeof(SyncText))]
    string descriptionSource;

    /// <summary>Actual entry outcome.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>First area drop preview.</summary>
    [Binding(typeof(SyncSprite))]
    string firstDrop;

    /// <summary>Second area drop preview.</summary>
    [Binding(typeof(SyncSprite))]
    string secondDrop;

    /// <summary>Third area drop preview.</summary>
    [Binding(typeof(SyncSprite))]
    string thirdDrop;

    /// <summary>Current first-stage quest progress.</summary>
    [Binding(typeof(SyncText))]
    string mapTaskText;

    /// <summary>Actual dungeon horn count and configured capacity.</summary>
    [Binding(typeof(SyncText))]
    string mapResource;


    /// <summary>Closes the item description.</summary>
    [Binding]
    ButtonClick dropTipClose;

    /// <summary>Original drop-preview description visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool dropTipVisible;

    /// <summary>Original map layer.</summary>
    [Binding(typeof(SyncVisible))]
    bool mapVisible;

    /// <summary>Map footer hidden while stage details own the view.</summary>
    [Binding(typeof(SyncVisible))]
    bool mapControlsVisible;

    /// <summary>Original stage detail layer.</summary>
    [Binding(typeof(SyncVisible))]
    bool stageVisible;


    /// <summary>First-clear items for the selected fixed stage in source quality order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleSettlementItem> dropItems;

    /// <summary>Original reusable boss list in configured area order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleStage> stages;

    /// <summary>Original parameterized special-item explanation.</summary>
    [Binding(typeof(SyncText))]
    string dropTipText;

    /// <summary>Original map level button intention.</summary>
    [Binding]
    ButtonClick exploreLevelClick;

    /// <summary>Original map horn-resource intention.</summary>
    [Binding]
    ButtonClick strengthClick;

    /// <summary>Actual original regional exploration level.</summary>
    [Binding(typeof(SyncText))]
    string exploreLevel;

    /// <summary>Original EventLevel feature gate projected from the committed prerequisite reward.</summary>
    [Binding(typeof(SyncVisible))]
    bool exploreLevelVisible;

    /// <summary>Original map-switch intention.</summary>
    [Binding]
    ButtonClick regionLabelClick;

    /// <summary>Current original area background resolved by the existing sprite loader.</summary>
    [Binding(typeof(SyncSprite))]
    string mapBackground;

    /// <summary>Opens the complete original area preview from its first common-item thumbnail.</summary>
    [Binding]
    ButtonClick firstDropClick;

    /// <summary>Opens the complete original area preview from its second common-item thumbnail.</summary>
    [Binding]
    ButtonClick secondDropClick;

    /// <summary>Opens the complete original area preview from its third common-item thumbnail.</summary>
    [Binding]
    ButtonClick thirdDropClick;

    /// <summary>Original quality border for the first configured map-preview item.</summary>
    [Binding(typeof(SyncSprite))]
    string dropFrame0;

    /// <summary>Original quality border for the second configured map-preview item.</summary>
    [Binding(typeof(SyncSprite))]
    string dropFrame1;

    /// <summary>Original quality border for the third configured map-preview item.</summary>
    [Binding(typeof(SyncSprite))]
    string dropFrame2;

    /// <summary>Original map-cell scene caption, independent from the stage-detail title.</summary>
    [Binding(typeof(SyncText))]
    string mapName;
}
