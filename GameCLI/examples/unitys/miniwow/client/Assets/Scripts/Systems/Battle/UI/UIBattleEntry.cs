using Oathx.Widget;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>Shows the configured item associated with an original special stage.</summary>
public sealed class ReqBattleEntryDropTip : UIRequestEvent
{
    /// <summary>Original item shown by the selected stage row.</summary>
    public int itemId { get; set; }
}

/// <summary>Starts the unlocked first stage.</summary>
public sealed class ReqBattleEntryGather : UIRequestEvent { }

/// <summary>Selects an actual discovered event on its original map cell.</summary>
public sealed class ReqBattleRandomEvent : UIRequestEvent
{
    /// <summary>Actual discovery instance selected by the native raycast button.</summary>
    public string eventId { get; set; }
}

/// <summary>Requests gathering for the actual event displayed by the original popup.</summary>
public sealed class ReqBattleRandomGather : UIRequestEvent
{
    /// <summary>Actual discovery instance displayed by the originating popup.</summary>
    public string eventId { get; set; }
}

/// <summary>Closes exploration entry.</summary>
public sealed class ReqBattleEntryClose : UIRequestEvent { }

/// <summary>Requests one paid search for the region currently displayed.</summary>
public sealed class ReqBattleSearch : UIRequestEvent
{
    /// <summary>Displayed region at click time.</summary>
    public int areaId
    { get; set; }

    /// <summary>One immutable request identity across repeated deliveries.</summary>
    public string requestId
    { get; set; }
}

/// <summary>Reports successful initialization of the actual region background and live detail scene.</summary>
public sealed class ReqExploreAreaViewed : UIRequestEvent
{
    /// <summary>Actual region whose required map resources are ready.</summary>
    public int areaId
    { get; set; }
}

/// <summary>Displays original entry assets and emits explicit selection intentions.</summary>
[Config("Assets/Data/Widgets/Battle/UIBattleEntry.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBattleEntry : UIWidget<VMBattleEntry>
{
    /// <summary>First original native discovery cell.</summary>
    [SerializeField]
    private BattleRandomMapCellView randomEventCell;

    /// <summary>Additional original map cells with independent button and animation ownership.</summary>
    [SerializeField]
    private BattleRandomMapCellView[] additionalEvents;

    /// <summary>Clickable map faces in placement order, reused across animation frames.</summary>
    private readonly List<Rect> occupiedFaces = new List<Rect>(5);

    /// <summary>Original button and modal page on the existing exploration map.</summary>
    [SerializeField]
    private BattleSearchView search;

    /// <summary>Original BossEntrancePage popup authored as part of this map page.</summary>
    [SerializeField]
    private BattleRandomEntranceView randomEntrance;

    /// <summary>Actual discovery displayed by the currently open random preview.</summary>
    private string displayedRandomEvent;

    /// <summary>Native animation clip generated from the original map transition tracks.</summary>
    [SerializeField]
    private Animation mapEntrance;

    /// <summary>Native fixed-event icon and localized next-stage caption.</summary>
    [SerializeField]
    private BattleMapCellView mapCell;

    /// <summary>Guide on the original map button shared by the region's fixed stages.</summary>
    [SerializeField]
    private TaskGuideTarget fixedGuide;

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

    /// <summary>Original boss list, populated in VM order by SyncScrollRect.</summary>
    [SerializeField]
    private ScrollRect stageScroll;

    /// <summary>One reveal after activating the detail page, independent of later list input.</summary>
    private bool revealStage;

    /// <summary>Actual selected region, independent from the available fixed-battle consumers.</summary>
    private int displayedArea;

    /// <summary>Actual background image whose loaded sprite is checked before acknowledging a view.</summary>
    [SerializeField]
    private Image areaBackground;

    /// <summary>One pending resource-ready acknowledgement for the actual displayed map.</summary>
    private int pendingAreaView;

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

    /// <summary>Reads the actual displayed region without inferring it from a fixed battle.</summary>
    /// <returns>Actual region identity.</returns>
    public int DisplayedArea()
    {
        return displayedArea;
    }

    /// <summary>Projects region data even when its later fixed-battle consumer has not been delivered.</summary>
    /// <param name="area">Actual original region.</param>
    public void InvalidateArea(Config.ExploreArea area)
    {
        if (!vm)
            return;

        if (displayedArea != area.ID)
            search.Close();
        displayedArea = area.ID;
        pendingAreaView = area.ID;
        bool fixedAvailable = Config.Excel.battleEntryConfig.Values.Any(row => row.AreaID == area.ID
            && row.Mode == (int)FightMode.Fixed);
        bool reactivated = fixedAvailable && !mapCell.gameObject.activeSelf;
        fixedGuide.BindKey(fixedAvailable && area.BossIDs.Count > 0
            ? $"Level/ExploreMapPage/BossLayer/{area.BossIDs[0]}/Button" : string.Empty);
        if (fixedAvailable)
            ((RectTransform)mapCell.transform).anchoredPosition = new Vector2(area.FixedBossX, -area.FixedBossY) * 1.5f;
        mapCell.gameObject.SetActive(fixedAvailable);
        if (reactivated)
            mapCell.Open();
        if (!fixedAvailable)
            displayedStage = 0;

        vm.Title = CommonText.Get(area.NameTextID);
        vm.MapBackground = area.MapPath;
        ShowPreview(area.RewardItemIDs);
    }

    /// <summary>Reads the original region actually displayed by this live map.</summary>
    /// <returns>Actual displayed area configuration identity.</returns>
    public int ReadArea()
    {
        return displayedArea;
    }

    /// <summary>Projects the real regional level on the original map entry.</summary>
    /// <param name="level">Current original configuration level.</param>
    /// <param name="visible">Whether the original feature's real reward prerequisite is satisfied.</param>
    /// <returns>Whether the current live binding received the original feature projection.</returns>
    public bool InvalidateExploreLevel(int level, bool visible)
    {
        if (!vm)
            return false;

        vm.ExploreLevel = level.ToString();
        vm.ExploreLevelVisible = visible;

        return true;
    }

    /// <summary>Projects actual dispatched explorers using owned appearance data.</summary>
    /// <param name="roster">Actual recruited hero appearances.</param>
    /// <param name="explorers">Actual exploring heroes, independent from ownership.</param>
    /// <param name="areaId">Visible original exploration area.</param>
    public void InvalidateRoster(HeroCollectionEntity roster, ExploreMapHeroSnapshot[] explorers, int areaId)
    {
        mapRoster.Show(roster, explorers, areaId);
    }

    /// <summary>Projects actual discoveries without creating a fixed boss or a reward from a preview.</summary>
    /// <param name="events">Detached actual discovery instances.</param>
    /// <param name="balance">Actual paid refresh inventory.</param>
    /// <param name="deadline">Next schedule boundary in UTC ticks.</param>
    public void InvalidateRandomEvents(ExploreRandomEventSave[] events, long balance, long deadline)
    {
        var visible = events.Where(item => item.areaId == displayedArea
            && item.status != ExploreRandomEventStatus.Claimed).ToArray();
        var mounted = new HashSet<int>();
        randomEventCell.Show(visible.FirstOrDefault(), OnRandomEvent, mounted);
        for (int index = 0; index < additionalEvents.Length; index++)
            additionalEvents[index].Show(visible.ElementAtOrDefault(index + 1), OnRandomEvent, mounted);

        search.Refresh(visible, areaBackground.sprite, balance, deadline);
        if (!string.IsNullOrEmpty(displayedRandomEvent)
            && !visible.Any(item => item.eventId == displayedRandomEvent
                && item.status == ExploreRandomEventStatus.Available))
            CloseRandomEntrance();
    }

    /// <summary>Requests a new region batch only from the original paid search click.</summary>
    public void Search()
    {
        Send(new ReqBattleSearch { areaId = displayedArea, requestId = System.Guid.NewGuid().ToString("N") });
    }

    /// <summary>Shows an actual request outcome on its originating page.</summary>
    /// <param name="status">Result of the village transaction.</param>
    public void ShowSearchResult(ExploreSearchStatus status)
    {
        search.ShowResult(status);
    }

    /// <summary>Opens the original preview with the selected actual event identity and real horn balance.</summary>
    /// <param name="current">Actual selected discovery.</param>
    /// <param name="definition">Original configured battle.</param>
    /// <param name="source">Original configured discovery definition.</param>
    /// <param name="balance">Actual horn inventory, without charging.</param>
    public void ShowRandomEntrance(ExploreRandomEventSave current, Config.BattleEntry definition,
        Config.ExploreRandomEvent source, long balance)
    {
        displayedRandomEvent = current.eventId;
        randomEntrance.Show(definition, source, balance, OnRandomGather, CloseRandomEntrance);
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
    /// <param name="passedStages">Durable fixed-stage pass receipts.</param>
    public void Invalidate(Config.BattleEntry definition, IReadOnlyCollection<int> passedStages)
    {
        if (!vm)
            return;

        displayedStage = definition.ID;
        displayedArea = definition.AreaID;
        InvalidateStages(definition, passedStages);
        ShowFirstClear(Config.Excel.fightRuleConfig[definition.ID]);
        ShowPreview(definition.PreviewItemIDs);
        vm.Title = CommonText.Get(definition.AreaTitleTextID);
        vm.DetailTitle = CommonText.Get(definition.TitleTextID);
        var area = Config.Excel.exploreAreaConfig[definition.AreaID];
        vm.MapName = area.BossIDs.All(passedStages.Contains)
            ? CommonText.Get(Config.Excel.TEXT_EXPLORE_AREA_CLEARED) : vm.DetailTitle;
        vm.StageName = CommonText.Get(definition.NameTextID);
        vm.Description = CommonText.Get(definition.DescriptionTextID);
        vm.Power = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_ENTRY_POWER), string.Empty);
        vm.PowerNumber = definition.RecommendPower.ToString();
        vm.DescriptionSource = definition.DescriptionSourceTextID > 0
            ? CommonText.Get(definition.DescriptionSourceTextID) : string.Empty;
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
        revealStage = visible && !stageScroll.isActiveAndEnabled;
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

    /// <summary>Shows the original special-item explanation from configured item text.</summary>
    /// <param name="itemId">Original special item identity.</param>
    public void ShowDropTip(int itemId)
    {
        if (!vm || !Config.Excel.homeBuildingItemConfig.TryGetValue(itemId, out var item))
            return;

        vm.DropTipText = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_STAGE_DROP_TIP),
            CommonText.Get(item.NameTextID));
        vm.DropTipVisible = true;
    }

    /// <summary>Binds named page intentions.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.DropTipClose = button =>
        {
            vm.DropTipVisible = false;

            return true;
        };
        vm.DropTipVisible = false;
        randomEntrance.gameObject.SetActive(false);
        search.Close();
        vm.StageClick = Send<ReqBattleEntryStage>;
        vm.GatherClick = Send<ReqBattleEntryGather>;
        vm.StageBackClick = button =>
        {
            ShowStage(false);

            return true;
        };
        vm.CloseClick = Send<ReqBattleEntryClose>;
        vm.RegionLabelClick = Send<ReqExploreAreaOpen>;
        vm.FirstDropClick = OnRewardPreview;
        vm.SecondDropClick = OnRewardPreview;
        vm.ThirdDropClick = OnRewardPreview;
        vm.ExploreLevelClick = button =>
        {
            return Send(new ReqExploreLevelOpen
            {
                areaId = displayedArea
            });
        };
        vm.StrengthClick = Send<ReqExploreHornOpen>;

        return true;
    }

    /// <summary>Forwards any original area thumbnail to the complete configured preview.</summary>
    /// <param name="button">Actual common-item thumbnail.</param>
    /// <returns>Whether the actual map accepted this original preview intention.</returns>
    private bool OnRewardPreview(Button button)
    {
        return Send(new ReqExploreRewardPreviewOpen
        {
            areaId = displayedArea
        });
    }

    /// <summary>Projects the selected stage rewards without affecting settlement eligibility.</summary>
    /// <param name="rule">Fixed stage payout definition, including its original display order.</param>
    private void ShowFirstClear(Config.FightRule rule)
    {
        if (vm.DropItems == null)
            vm.DropItems = new VList<VMBattleSettlementItem>();

        int slot = 0;
        foreach (var reward in FirstClearItems(rule))
        {
            if (slot == vm.DropItems.Count)
                vm.DropItems.Add(new VMBattleSettlementItem());

            var row = vm.DropItems[slot++];
            var item = Config.Excel.homeBuildingItemConfig[reward.itemId];
            row.Icon = item.IconPath;
            row.Frame = FirstClearFrame(item);
            row.Quantity = reward.amount.ToString();
        }

        while (vm.DropItems.Count > slot)
            vm.DropItems.RemoveAt(vm.DropItems.Count - 1);
    }

    /// <summary>Reads both fixed reward formats in the same order as the frozen report.</summary>
    /// <param name="rule">Original fixed rule selected for inspection.</param>
    /// <returns>First-clear rewards sorted by original item quality, retaining ties.</returns>
    private static IEnumerable<FightReward> FirstClearItems(Config.FightRule rule)
    {
        var rewards = new List<FightReward>();
        if (rule.Version >= 4)
        {
            for (int index = 0; index < rule.RewardItemIDs.Count; index++)
            {
                rewards.Add(new FightReward
                {
                    itemId = rule.RewardItemIDs[index],
                    amount = rule.RewardAmounts[index]
                });
            }
        }
        else
        {
            rewards.Add(new FightReward
            {
                itemId = rule.RewardItemID,
                amount = rule.RewardAmount
            });
            if (rule.ExtraRewardItemID > 0 && rule.ExtraRewardAmount > 0)
            {
                rewards.Add(new FightReward
                {
                    itemId = rule.ExtraRewardItemID,
                    amount = rule.ExtraRewardAmount
                });
            }
        }

        return rewards.OrderByDescending(reward => Config.Excel.homeBuildingItemConfig[reward.itemId].Quality);
    }

    /// <summary>Uses the common quality border for legacy items with no individual frame binding.</summary>
    /// <param name="item">Item displayed in the original CommonItem template.</param>
    /// <returns>The original item frame or the unique configured border for its quality.</returns>
    private static string FirstClearFrame(Config.HomeBuildingItem item)
    {
        if (!string.IsNullOrEmpty(item.QualityFramePath))
            return item.QualityFramePath;

        return Config.Excel.homeBuildingItemConfig.Values.Where(row => row.Quality == item.Quality)
            .Select(row => row.QualityFramePath).Where(path => !string.IsNullOrEmpty(path)).Distinct().Single();
    }

    /// <summary>Projects at most the first three configured items, matching the original source list limit.</summary>
    /// <param name="items">Actual complete configured item list.</param>
    private void ShowPreview(IReadOnlyList<int> items)
    {
        if (items.Count > 0)
        {
            vm.FirstDrop = DropIcon(items[0]);
            vm.DropFrame0 = Config.Excel.homeBuildingItemConfig[items[0]].QualityFramePath;
        }
        if (items.Count > 1)
        {
            vm.SecondDrop = DropIcon(items[1]);
            vm.DropFrame1 = Config.Excel.homeBuildingItemConfig[items[1]].QualityFramePath;
        }
        if (items.Count > 2)
        {
            vm.ThirdDrop = DropIcon(items[2]);
            vm.DropFrame2 = Config.Excel.homeBuildingItemConfig[items[2]].QualityFramePath;
        }
        mapRewards.Show(items);
    }

    /// <summary>Updates reusable original boss rows from the ordered configured area entries.</summary>
    /// <param name="selected">Selected actual stage.</param>
    /// <param name="passedStages">Only durable fixed-stage pass receipts.</param>
    private void InvalidateStages(Config.BattleEntry selected, IReadOnlyCollection<int> passedStages)
    {
        if (vm.Stages == null)
            vm.Stages = new VList<VMBattleStage>();

        if (vm.Stages.Count > 0 && Config.Excel.battleEntryConfig[vm.Stages[0].stageId].AreaID != selected.AreaID)
            vm.Stages.Clear();

        var definitions = Config.Excel.exploreAreaConfig[selected.AreaID].BossIDs
            .Where(id => Config.Excel.battleEntryConfig.ContainsKey(id))
            .Select(id => Config.Excel.battleEntryConfig[id])
            .Where(row => row.AreaID == selected.AreaID && row.Mode == (int)FightMode.Fixed).ToArray();
        for (int index = 0; index < definitions.Length; index++)
        {
            var definition = definitions[index];
            if (index >= vm.Stages.Count)
                vm.Stages.Add(new VMBattleStage { stageId = definition.ID });

            var row = vm.Stages[index];
            bool cleared = passedStages.Contains(definition.ID);
            bool locked = index > 0 && !passedStages.Contains(definitions[index - 1].ID);
            row.itemId = definition.DropTipItemID;
            row.StageTitle = CommonText.Get(definition.NameTextID);
            row.Selected = definition.ID == selected.ID;
            row.Latest = !cleared && !locked;
            row.Locked = locked;
            row.Cleared = cleared;
            row.Special = definition.DropTipItemID > 0;
            if (row.Special)
                row.SpecialIcon = DropIcon(definition.DropTipItemID);
        }
        while (vm.Stages.Count > definitions.Length)
            vm.Stages.RemoveAt(vm.Stages.Count - 1);
    }

    /// <summary>Sends the native map button's actual discovery instance.</summary>
    /// <param name="eventId">Displayed actual discovery.</param>
    private void OnRandomEvent(string eventId)
    {
        Send(new ReqBattleRandomEvent { eventId = eventId });
    }

    /// <summary>Sends the popup's actual identity without retrying any business intention.</summary>
    private void OnRandomGather()
    {
        Send(new ReqBattleRandomGather { eventId = displayedRandomEvent });
    }

    /// <summary>Dismisses the original preview without consuming its horn or removing the discovery.</summary>
    private void CloseRandomEntrance()
    {
        displayedRandomEvent = null;
        randomEntrance.gameObject.SetActive(false);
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

    /// <summary>Reveals the selected boss once using the laid-out native row and the current viewport.</summary>
    private void RevealSelectedStage()
    {
        var content = stageScroll.content;
        if (vm.Stages == null || content.childCount != vm.Stages.Count)
            return;

        revealStage = false;
        stageScroll.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        var viewport = stageScroll.viewport;
        float range = content.rect.height - viewport.rect.height;
        if (range <= 0)
            return;

        for (int index = 0; index < vm.Stages.Count; index++)
        {
            if (vm.Stages[index].stageId != displayedStage)
                continue;

            var row = (RectTransform)content.GetChild(index);
            float top = content.InverseTransformPoint(row.TransformPoint(row.rect.max)).y;
            float bottom = content.InverseTransformPoint(row.TransformPoint(row.rect.min)).y;
            float offset = Mathf.Clamp(content.anchoredPosition.y, -bottom - viewport.rect.height, -top);
            stageScroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(offset / range);

            return;
        }
    }

    /// <summary>Completes the initial boss reveal and preserves the task text-width relation.</summary>
    private void LateUpdate()
    {
        var bounds = BattleRandomMapCellView.WorldBounds((RectTransform)transform);
        bounds.yMin = Mathf.Max(bounds.yMin, mapRoster.LandscapeTop());
        occupiedFaces.Clear();
        mapRewards.ReservePreview(occupiedFaces);
        if (fixedGuide.gameObject.activeInHierarchy)
            occupiedFaces.Add(BattleRandomMapCellView.WorldBounds((RectTransform)fixedGuide.transform));
        randomEventCell.Place(bounds, occupiedFaces);
        foreach (var cell in additionalEvents)
            cell.Place(bounds, occupiedFaces);

        if (revealStage && stageScroll.isActiveAndEnabled)
            RevealSelectedStage();

        if (pendingAreaView != 0 && areaBackground.sprite
            && areaBackground.sprite.name == System.IO.Path.GetFileNameWithoutExtension(
                Config.Excel.exploreAreaConfig[pendingAreaView].MapPath)
            && mapRoster.IsDetailReady(pendingAreaView))
        {
            int areaId = pendingAreaView;
            pendingAreaView = 0;

            Send(new ReqExploreAreaViewed { areaId = areaId });
        }
        if (!mapTaskRoot.gameObject.activeSelf)
            return;

        float width = mapTaskLabel.preferredWidth;
        mapTaskLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        mapTaskRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            width + mapTaskGutter + mapTaskWidthPadding);
    }

}
