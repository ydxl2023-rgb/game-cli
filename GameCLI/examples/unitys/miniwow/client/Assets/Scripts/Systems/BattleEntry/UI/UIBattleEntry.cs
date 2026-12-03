using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Recovered entrance clip names authored for the original area map.</summary>
public static class BattleEntryAnimationNames
{
    /// <summary>Original ExploreMapPage entrance transition.</summary>
    public const string mapEntrance = "ExploreMapEntrance";
}

/// <summary>Opens original first-stage detail.</summary>
public sealed class ReqBattleEntryStage : UIRequestEvent { }

/// <summary>Selects a stage for inspection.</summary>
public sealed class ReqBattleEntrySelect : UIRequestEvent
{
    /// <summary>Stage displayed on the selected card.</summary>
    public int stageId { get; set; }
}

/// <summary>Starts the unlocked first stage.</summary>
public sealed class ReqBattleEntryGather : UIRequestEvent { }

/// <summary>Closes exploration entry.</summary>
public sealed class ReqBattleEntryClose : UIRequestEvent { }

/// <summary>Displays original entry assets and emits explicit selection intentions.</summary>
[Config("Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBattleEntry : UIWidget<VMBattleEntry>
{
    /// <summary>Original configuration identity represented by the first boss-list row.</summary>
    [SerializeField]
    private int firstStageId;

    /// <summary>Original configuration identity represented by the old-road boss-list row.</summary>
    [SerializeField]
    private int oldRoadId;

    /// <summary>Original first boss-list backing.</summary>
    [SerializeField]
    private Image firstStageBacking;

    /// <summary>Original old-road boss-list backing.</summary>
    [SerializeField]
    private Image oldRoadBacking;

    /// <summary>Original selected boss backing.</summary>
    [SerializeField]
    private Sprite selectedStageSprite;

    /// <summary>Original unselected boss backing.</summary>
    [SerializeField]
    private Sprite normalStageSprite;

    /// <summary>Original new-boss marker moved to the selected unpassed source row.</summary>
    [SerializeField]
    private RectTransform newStageMarker;

    /// <summary>Original second-stage lock retained until the actual preceding boss is passed.</summary>
    [SerializeField]
    private GameObject oldRoadLock;

    /// <summary>Native animation clip generated from the original map transition tracks.</summary>
    [SerializeField]
    private Animation mapEntrance;

    /// <summary>Native fixed-event icon and localized next-stage caption.</summary>
    [SerializeField]
    private BattleMapCellView mapCell;

    /// <summary>Native six-slot roster presentation bound by the map authoring tool.</summary>
    [SerializeField]
    private BattleMapRosterView mapRoster;

    /// <summary>Original CommonItem tier presentation for the configured area drops.</summary>
    [SerializeField]
    private BattleMapRewardView mapRewards;

    /// <summary>Original TaskCom rectangle whose width follows its localized description.</summary>
    [SerializeField]
    private RectTransform mapTaskRoot;

    /// <summary>Existing VM-bound task description with the original default font.</summary>
    [SerializeField]
    private Text mapTaskLabel;

    /// <summary>Original pending or completed TaskCom backing.</summary>
    [SerializeField]
    private Image mapTaskBacking;

    /// <summary>Original monochrome quest marker with source controller tint.</summary>
    [SerializeField]
    private Image mapTaskIcon;

    /// <summary>Original completion check overlay enabled only for a pending claim.</summary>
    [SerializeField]
    private Image mapTaskTick;

    /// <summary>Source controller backings in active and completed state order.</summary>
    [SerializeField]
    private Sprite[] mapTaskBackings;

    /// <summary>Source quest-marker colors in active and completed state order.</summary>
    [SerializeField]
    private Color[] mapTaskIconColors;

    /// <summary>Source width relation offset between TaskCom and its auto-sized text field.</summary>
    [SerializeField]
    private float mapTaskWidthPadding;

    /// <summary>Original horizontal text gutters in canvas units.</summary>
    [SerializeField]
    private float mapTaskGutter;

    /// <summary>Configuration key of the visible stage.</summary>
    private int displayedStage;

    /// <summary>Restarts the original entrance only when opening the page.</summary>
    /// <returns>Whether the page and its authored transition were activated.</returns>
    public override bool Active()
    {
        if (!base.Active())
            return false;

        mapEntrance.Stop();
        if (!mapEntrance.Play(BattleEntryAnimationNames.mapEntrance))
            return false;

        return mapCell.Open();
    }

    /// <summary>Reads the highlighted card key.</summary>
    /// <returns>Displayed stage configuration.</returns>
    public int DisplayedStage()
    {
        return displayedStage;
    }

    /// <summary>Projects actual dispatched explorers using owned appearance data.</summary>
    /// <param name="roster">Actual recruited hero appearances.</param>
    /// <param name="explorers">Actual exploring heroes, independent from ownership.</param>
    /// <param name="areaId">Visible original exploration area.</param>
    public void InvalidateRoster(HeroCollectionEntity roster, ExploreMapHeroSnapshot[] explorers, int areaId)
    {
        mapRoster.Show(roster, explorers, areaId);
    }

    /// <summary>Maps an entry decision to the configured feedback.</summary>
    /// <param name="status">Entry decision.</param>
    /// <returns>Localized text configuration key.</returns>
    public static int TextFor(BattleEntryStatus status)
    {
        switch (status)
        {
            case BattleEntryStatus.Available: return Config.Excel.TEXT_BATTLE_ENTRY_READY;
            case BattleEntryStatus.Locked: return Config.Excel.TEXT_BATTLE_ENTRY_LOCKED;
            case BattleEntryStatus.MissingHero: return Config.Excel.TEXT_BATTLE_ENTRY_REQUIRES_HERO;
            default: return Config.Excel.TEXT_FIGHT_PARTY;
        }
    }

    /// <summary>Projects configured first-stage labels.</summary>
    /// <param name="definition">Original stage configuration.</param>
    /// <param name="cleared">Whether the stage has a durable pass receipt.</param>
    public void Invalidate(Config.BattleEntry definition, bool cleared)
    {
        if (!vm)
            return;

        displayedStage = definition.ID;
        oldRoadLock.SetActive(definition.ID == firstStageId && !cleared);
        firstStageBacking.sprite = definition.ID == firstStageId ? selectedStageSprite : normalStageSprite;
        oldRoadBacking.sprite = definition.ID == oldRoadId ? selectedStageSprite : normalStageSprite;
        oldRoadBacking.color = Color.white;
        newStageMarker.SetParent(definition.ID == oldRoadId ? oldRoadBacking.transform : firstStageBacking.transform,
            false);
        vm.FirstDrop = DropIcon(definition.PreviewItemIDs[0]);
        vm.SecondDrop = DropIcon(definition.PreviewItemIDs[1]);
        vm.ThirdDrop = DropIcon(definition.PreviewItemIDs[2]);
        mapRewards.Show(definition.PreviewItemIDs);
        vm.NewStageVisible = !cleared;
        vm.Title = CommonText.Get(definition.AreaTitleTextID);
        vm.DetailTitle = CommonText.Get(definition.TitleTextID);
        vm.StageName = CommonText.Get(definition.NameTextID);
        vm.FirstStageName = CommonText.Get(Config.Excel.battleEntryConfig[firstStageId].NameTextID);
        vm.Description = CommonText.Get(definition.DescriptionTextID);
        vm.Power = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_ENTRY_POWER), string.Empty);
        vm.PowerNumber = definition.RecommendPower.ToString();
        vm.DescriptionSource = CommonText.Get(definition.DescriptionSourceTextID);
        vm.Feedback = string.Empty;
    }

    /// <summary>Projects the real stage quest on the area map.</summary>
    /// <param name="task">Tracked first-stage quest.</param>
    public void InvalidateTask(TaskEntity task)
    {
        if (!vm)
            return;

        bool visible = task != null && task.status != TaskStatus.Claimed;
        mapTaskRoot.gameObject.SetActive(visible);
        if (!visible)
        {
            vm.MapTaskText = string.Empty;

            return;
        }

        bool completed = task.status != TaskStatus.Active;
        mapTaskBacking.sprite = mapTaskBackings[completed ? 1 : 0];
        mapTaskIcon.color = mapTaskIconColors[completed ? 1 : 0];
        mapTaskTick.gameObject.SetActive(completed);
        vm.MapTaskText = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_TASK),
            Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
            task.progress, task.configuration.FinishValue);
    }

    /// <summary>Projects the real item count without granting or consuming preview resources.</summary>
    /// <param name="count">Current inventory count.</param>
    /// <param name="limit">Configured original item capacity.</param>
    public void InvalidateResource(long count, int limit)
    {
        if (!vm)
            return;

        vm.MapResource = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_RESOURCE), count, limit);
    }

    /// <summary>Switches between the map and its stage details.</summary>
    /// <param name="visible">Whether the first-stage list is open.</param>
    public void ShowStage(bool visible)
    {
        if (!vm)
            return;

        vm.MapVisible = true;
        vm.MapControlsVisible = !visible;
        vm.StageVisible = visible;
    }

    /// <summary>Displays the actual available selection outcome.</summary>
    /// <param name="textId">Localized outcome.</param>
    public void ShowFeedback(int textId)
    {
        if (!vm)
            return;

        vm.Feedback = textId == Config.Excel.TEXT_BATTLE_ENTRY_READY ? string.Empty : CommonText.Get(textId);
    }

    /// <summary>Binds named page intentions.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.FourthStageDrop = button =>
        {
            vm.DropTipVisible = true;

            return true;
        };
        vm.DropTipClose = button =>
        {
            vm.DropTipVisible = false;

            return true;
        };
        vm.DropTipVisible = false;
        vm.StageClick = Send<ReqBattleEntryStage>;
        vm.SelectClick = button => Send(new ReqBattleEntrySelect { stageId = firstStageId });
        vm.OldRoadClick = button => Send(new ReqBattleEntrySelect { stageId = oldRoadId });
        vm.GatherClick = Send<ReqBattleEntryGather>;
        vm.StageBackClick = button =>
        {
            ShowStage(false);

            return true;
        };
        vm.CloseClick = Send<ReqBattleEntryClose>;

        return true;
    }

    /// <summary>Resolves area previews through the existing product item catalogs.</summary>
    /// <param name="id">Original item identity.</param>
    /// <returns>Shared icon resource path.</returns>
    private static string DropIcon(int id)
    {
        if (Config.Excel.homeBuildingItemConfig.TryGetValue(id, out var buildingItem))
            return buildingItem.IconPath;

        return Config.Excel.blacksmithMaterialConfig[id].IconPath;
    }

    /// <summary>Preserves the source task text-width relation independently of viewport positioning.</summary>
    private void LateUpdate()
    {
        if (!mapTaskRoot.gameObject.activeSelf)
            return;

        float width = mapTaskLabel.preferredWidth;
        mapTaskLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        mapTaskRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            width + mapTaskGutter + mapTaskWidthPadding);
    }

}
