using Oathx.Widget;

/// <summary>Bindings for the forge presentation.</summary>
public partial class VMBlacksmith : VM
{
    /// <summary>Full-width stock cards with direct lock and disassembly controls.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMForgeShelf> detailedItems;

    /// <summary>Committed input level displayed by the original building panel.</summary>
    public int displayedLevel
    { get; set; }

    /// <summary>Displays or submits entries.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBlacksmithEntry> entries;

    /// <summary>Original heading for the selected recipe or equipment collection.</summary>
    [Binding(typeof(SyncText))]
    string catalogTitle;

    /// <summary>Displays or submits gold.</summary>
    [Binding(typeof(SyncText))]
    string gold;

    /// <summary>Displays or submits feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Displays or submits repairText.</summary>
    [Binding(typeof(SyncText))]
    string repairText;

    /// <summary>Displays or submits revenue.</summary>
    [Binding(typeof(SyncText))]
    string revenue;

    /// <summary>Displays or submits repairVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool repairVisible;

    /// <summary>Displays or submits catalogVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool catalogVisible;

    /// <summary>Displays or submits heroVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroVisible;

    /// <summary>Displays or submits closeClick.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Displays or submits repairClick.</summary>
    [Binding]
    ButtonClick repairClick;

    /// <summary>Displays or submits recipesClick.</summary>
    [Binding]
    ButtonClick recipesClick;

    /// <summary>Displays or submits shelfClick.</summary>
    [Binding]
    ButtonClick shelfClick;

    /// <summary>Displays or submits heroClick.</summary>
    [Binding]
    ButtonClick heroClick;

    /// <summary>Displays or submits collectClick.</summary>
    [Binding]
    ButtonClick collectClick;

    /// <summary>Original vertical ShopHeroCom list of actual owned buyers.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBlacksmithHero> heroes;

    /// <summary>Original building title including its actual committed level.</summary>
    [Binding(typeof(SyncText))]
    string buildingTitle;

    /// <summary>Whether another configured forge level exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Original cost and upgrade control shown when prerequisites are met.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeAvailable;

    /// <summary>Original requirement region shown when prerequisites are unmet.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeRequirementVisible;

    /// <summary>Actual next-level cost from the existing shared building source table.</summary>
    [Binding(typeof(SyncText))]
    string upgradeCost;

    /// <summary>First actual unmet requirement of the displayed next level.</summary>
    [Binding(typeof(SyncText))]
    string upgradeRequirement;

    /// <summary>Requests upgrading the displayed current level.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Follows the original current-level contextual guide when an upgrade requirement is unmet.</summary>
    [Binding]
    ButtonClick upgradeGo;

    /// <summary>Actual refusal text shown by the original transient TipsBar presentation.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;

    /// <summary>Original last-level state in the building panel.</summary>
    [Binding(typeof(SyncVisible))]
    bool maximumVisible;

    /// <summary>Result close for the equipment page.</summary>
    [Binding]
    ButtonClick resultClose;

    /// <summary>Stock mode for the equipment page.</summary>
    [Binding]
    ButtonClick stockMode;

    /// <summary>Batch open for the equipment page.</summary>
    [Binding]
    ButtonClick batchOpen;

    /// <summary>Detail close for the equipment page.</summary>
    [Binding]
    ButtonClick detailClose;

    /// <summary>Detail lock for the equipment page.</summary>
    [Binding]
    ButtonClick detailLock;

    /// <summary>Detail break for the equipment page.</summary>
    [Binding]
    ButtonClick detailBreak;

    /// <summary>Detail trade for the equipment page.</summary>
    [Binding]
    ButtonClick detailTrade;

    /// <summary>Batch close for the equipment page.</summary>
    [Binding]
    ButtonClick batchClose;

    /// <summary>Batch confirm for the equipment page.</summary>
    [Binding]
    ButtonClick batchConfirm;

    /// <summary>Original paper control for paperInfo.</summary>
    [Binding]
    ButtonClick paperInfo;

    /// <summary>Original paper control for paperInfoClose.</summary>
    [Binding]
    ButtonClick paperInfoClose;

    /// <summary>Original paper control for tierDismiss.</summary>
    [Binding]
    ButtonClick tierDismiss;

    /// <summary>Original paper control for tierChoice1.</summary>
    [Binding]
    ButtonClick tierChoice1;

    /// <summary>Original paper control for tierChoice2.</summary>
    [Binding]
    ButtonClick tierChoice2;

    /// <summary>Original paper control for tierChoice3.</summary>
    [Binding]
    ButtonClick tierChoice3;

    /// <summary>Original paper control for tierChoice4.</summary>
    [Binding]
    ButtonClick tierChoice4;

    /// <summary>Original paper control for tierChoice5.</summary>
    [Binding]
    ButtonClick tierChoice5;

    /// <summary>Original paper control for tierChoice6.</summary>
    [Binding]
    ButtonClick tierChoice6;

    /// <summary>Original paper control for paperHelp.</summary>
    [Binding(typeof(SyncVisible))]
    bool paperHelp;

    /// <summary>Original paper control for tierPopup.</summary>
    [Binding(typeof(SyncVisible))]
    bool tierPopup;

    /// <summary>Original paper control for paperTitle.</summary>
    [Binding(typeof(SyncText))]
    string paperTitle;

    /// <summary>Original paper control for paperExplanation.</summary>
    [Binding(typeof(SyncText))]
    string paperExplanation;

    /// <summary>Tier filter for the equipment page.</summary>
    [Binding]
    ButtonClick tierFilter;

    /// <summary>Trade filter for the equipment page.</summary>
    [Binding]
    ButtonClick tradeFilter;

    /// <summary>Affix filter for the equipment page.</summary>
    [Binding]
    ButtonClick affixFilter;

    /// <summary>Recommend click for the equipment page.</summary>
    [Binding]
    ButtonClick recommendClick;

    /// <summary>Production items for the equipment page.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMForgeResult> productionItems;

    /// <summary>Stock tools for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool stockTools;

    /// <summary>Detail panel for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool detailPanel;

    /// <summary>Batch panel for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool batchPanel;

    /// <summary>Recipe tools for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool recipeTools;

    /// <summary>Recommend visible for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool recommendVisible;

    /// <summary>Stock count for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string stockCount;

    /// <summary>Stock mode name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string stockModeName;

    /// <summary>Batch name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string batchName;

    /// <summary>Gear name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string gearName;

    /// <summary>Gear type for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string gearType;

    /// <summary>Gear stats for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string gearStats;

    /// <summary>Gear affixes for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string gearAffixes;

    /// <summary>Lock title for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string lockTitle;

    /// <summary>Break title for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string breakTitle;

    /// <summary>Deal title for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string dealTitle;

    /// <summary>Batch title for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string batchTitle;

    /// <summary>Tier name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string tierName;

    /// <summary>Trade name for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string tradeName;

    /// <summary>Affix name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string affixName;

    /// <summary>Recommend name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string recommendName;

    /// <summary>Recommend text for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string recommendText;

    /// <summary>Gear icon for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string gearIcon;

    /// <summary>Gear frame for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string gearFrame;

    /// <summary>Recommend head for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string recommendHead;

    /// <summary>Batch items for the equipment page.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMForgeStock> batchItems;

    /// <summary>Deal page deal close.</summary>
    [Binding]
    ButtonClick dealClose;

    /// <summary>Deal page deal filter.</summary>
    [Binding]
    ButtonClick dealFilter;

    /// <summary>Deal page deal cancel filter.</summary>
    [Binding]
    ButtonClick dealCancelFilter;

    /// <summary>Deal page deal toggle.</summary>
    [Binding]
    ButtonClick dealToggle;

    /// <summary>Deal page deal jump.</summary>
    [Binding]
    ButtonClick dealJump;

    /// <summary>Deal page deal trade.</summary>
    [Binding]
    ButtonClick dealTrade;

    /// <summary>Deal page deal dismiss trade.</summary>
    [Binding]
    ButtonClick dealDismissTrade;

    /// <summary>Deal page deal collapse.</summary>
    [Binding]
    ButtonClick dealCollapse;

    /// <summary>Deal page deal page.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealPage;

    /// <summary>Deal page deal checked.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealChecked;

    /// <summary>Deal page deal empty.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealEmpty;

    /// <summary>Deal page deal worn.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealWorn;

    /// <summary>Deal page deal bare.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealBare;

    /// <summary>Deal page deal picker.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealPicker;

    /// <summary>Deal page deal instruction.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealInstruction;

    /// <summary>Deal page deal portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string dealPortrait;

    /// <summary>Deal page deal profession.</summary>
    [Binding(typeof(SyncSprite))]
    string dealProfession;

    /// <summary>Deal page deal worn icon.</summary>
    [Binding(typeof(SyncSprite))]
    string dealWornIcon;

    /// <summary>Deal page deal worn frame.</summary>
    [Binding(typeof(SyncSprite))]
    string dealWornFrame;

    /// <summary>Deal page deal buyer.</summary>
    [Binding(typeof(SyncText))]
    string dealBuyer;

    /// <summary>Deal page deal level.</summary>
    [Binding(typeof(SyncText))]
    string dealLevel;

    /// <summary>Deal page deal power.</summary>
    [Binding(typeof(SyncText))]
    string dealPower;

    /// <summary>Deal page deal gold.</summary>
    [Binding(typeof(SyncText))]
    string dealGold;

    /// <summary>Deal page deal worn name.</summary>
    [Binding(typeof(SyncText))]
    string dealWornName;

    /// <summary>Deal page deal worn type.</summary>
    [Binding(typeof(SyncText))]
    string dealWornType;

    /// <summary>Deal page deal worn stats.</summary>
    [Binding(typeof(SyncText))]
    string dealWornStats;

    /// <summary>Deal page deal worn affixes.</summary>
    [Binding(typeof(SyncText))]
    string dealWornAffixes;

    /// <summary>Deal page deal selected.</summary>
    [Binding(typeof(SyncText))]
    string dealSelected;

    /// <summary>Deal page deal list.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMDealItem> dealList;

    /// <summary>Deal page deal options.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMDealOption> dealOptions;

    /// <summary>Deal page deal worn grade visible1.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealWornGradeVisible1;

    /// <summary>Deal page deal worn grade visible2.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealWornGradeVisible2;

    /// <summary>Deal page deal worn grade visible3.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealWornGradeVisible3;

    /// <summary>Deal page deal worn grade visible4.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealWornGradeVisible4;

    /// <summary>Deal page deal worn grade1.</summary>
    [Binding(typeof(SyncSprite))]
    string dealWornGrade1;

    /// <summary>Deal page deal worn grade2.</summary>
    [Binding(typeof(SyncSprite))]
    string dealWornGrade2;

    /// <summary>Deal page deal worn grade3.</summary>
    [Binding(typeof(SyncSprite))]
    string dealWornGrade3;

    /// <summary>Deal page deal worn grade4.</summary>
    [Binding(typeof(SyncSprite))]
    string dealWornGrade4;

    /// <summary>Deal page preview group.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMForgePreview> previewGroup;

    /// <summary>Deal page gathering note.</summary>
    [Binding(typeof(SyncVisible))]
    bool gatheringNote;
}
