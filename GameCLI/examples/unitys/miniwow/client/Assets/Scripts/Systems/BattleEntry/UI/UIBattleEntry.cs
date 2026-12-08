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

/// <summary>Displays original entry assets and emits explicit selection intentions.</summary>
[Config("Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBattleEntry : UIWidget<VMBattleEntry>
{
    /// <summary>Original map-cell subtree for the actual single unhandled discovery.</summary>
    [SerializeField]
    private BattleRandomMapCellView randomEventCell;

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
    public void InvalidateRandomEvents(ExploreRandomEventSave[] events)
    {
        var current = events.FirstOrDefault(item => item.status != ExploreRandomEventStatus.Claimed);
        randomEventCell.Show(current, OnRandomEvent);
        if (!string.IsNullOrEmpty(displayedRandomEvent)
            && (current == null || current.eventId != displayedRandomEvent
                || current.status != ExploreRandomEventStatus.Available))
            CloseRandomEntrance();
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
        InvalidateStages(definition, passedStages);
        vm.FirstDrop = DropIcon(definition.PreviewItemIDs[0]);
        vm.SecondDrop = DropIcon(definition.PreviewItemIDs[1]);
        vm.ThirdDrop = DropIcon(definition.PreviewItemIDs[2]);
        mapRewards.Show(definition.PreviewItemIDs);
        vm.Title = CommonText.Get(definition.AreaTitleTextID);
        vm.DetailTitle = CommonText.Get(definition.TitleTextID);
        vm.StageName = CommonText.Get(definition.NameTextID);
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
        vm.StageClick = Send<ReqBattleEntryStage>;
        vm.GatherClick = Send<ReqBattleEntryGather>;
        vm.StageBackClick = button =>
        {
            ShowStage(false);

            return true;
        };
        vm.CloseClick = Send<ReqBattleEntryClose>;
        vm.ExploreLevelClick = button =>
        {
            return Send(new ReqExploreLevelOpen
            {
                areaId = Config.Excel.battleEntryConfig[displayedStage].AreaID
            });
        };
        vm.StrengthClick = Send<ReqExploreHornOpen>;

        return true;
    }

    /// <summary>Updates reusable original boss rows from the ordered configured area entries.</summary>
    /// <param name="selected">Selected actual stage.</param>
    /// <param name="passedStages">Only durable fixed-stage pass receipts.</param>
    private void InvalidateStages(Config.BattleEntry selected, IReadOnlyCollection<int> passedStages)
    {
        if (vm.Stages == null)
            vm.Stages = new VList<VMBattleStage>();

        var definitions = Config.Excel.battleEntryConfig.Values.Where(row => row.AreaID == selected.AreaID
            && row.Mode == (int)FightMode.Fixed).ToArray();
        for (int index = 0; index < definitions.Length; index++)
        {
            var definition = definitions[index];
            if (index >= vm.Stages.Count)
                vm.Stages.Add(new VMBattleStage());

            var row = vm.Stages[index];
            row.stageId = definition.ID;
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
