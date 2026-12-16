using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Open the tower from trial banner one.</summary>
public sealed class ReqTowerOpen : UIRequestEvent
{
}

/// <summary>Transactional tower requests.</summary>
public enum TowerCommand
{
    /// <summary>Close intent.</summary>
    Close,

    /// <summary>Buy intent.</summary>
    Buy,

    /// <summary>Save intent.</summary>
    Save,

    /// <summary>Challenge intent.</summary>
    Challenge,

    /// <summary>Finish intent.</summary>
    Finish,

    /// <summary>Quit intent.</summary>
    Quit,

    /// <summary>Speed intent.</summary>
    Speed,

    /// <summary>Sweep intent.</summary>
    Sweep,

    /// <summary>Refresh intent.</summary>
    Refresh
}

/// <summary>One displayed tower action.</summary>
public sealed class ReqTower : UIRequestEvent
{
    /// <summary>Operation to validate.</summary>
    public TowerCommand command { get; set; }

    /// <summary>Version of the displayed balance and floor.</summary>
    public long revision { get; set; }

    /// <summary>Selected heroes in column order.</summary>
    public int[] team { get; set; }

    /// <summary>Requested sweep count.</summary>
    public int quantity { get; set; }

    /// <summary>Preferred report speed.</summary>
    public bool fast { get; set; }

    /// <summary>Optional contextual guide selected on defeat.</summary>
    public int guideId { get; set; }
}

/// <summary>Original Dungeon presentation and the selected party draft.</summary>
[Config("Assets/Data/Widgets/Tower/UITower.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UITower : UIWidget<VMTower>
{
    /// <summary>Idle pose shared by the map actors.</summary>
    private const string idle = "idle";

    /// <summary>Ascend animation of the winning heroes.</summary>
    private const string run = "run";

    /// <summary>Original page order.</summary>
    private enum Page
    {
        /// <summary>Main screen.</summary>
        Main,

        /// <summary>Help screen.</summary>
        Help,

        /// <summary>Detail screen.</summary>
        Detail,

        /// <summary>Keys screen.</summary>
        Keys,

        /// <summary>Sweep screen.</summary>
        Sweep,

        /// <summary>Team screen.</summary>
        Team,

        /// <summary>Battle screen.</summary>
        Battle,

        /// <summary>Result screen.</summary>
        Result,

        /// <summary>Stats screen.</summary>
        Stats,

        /// <summary>Drops screen.</summary>
        Drops
    }

    /// <summary>Original safe area.</summary>
    [SerializeField]
    private RectTransform safeArea;

    /// <summary>Original header.</summary>
    [SerializeField]
    private RectTransform header;

    /// <summary>Original footer.</summary>
    [SerializeField]
    private RectTransform footer;

    /// <summary>Original backdrops.</summary>
    [SerializeField]
    private RectTransform[] backdrops;

    /// <summary>Original dialogs.</summary>
    [SerializeField]
    private RectTransform[] dialogs;

    /// <summary>Original floors.</summary>
    [SerializeField]
    private RectTransform[] floors;

    /// <summary>Original pages.</summary>
    [SerializeField]
    private GameObject[] pages;

    /// <summary>Original active layer.</summary>
    [SerializeField]
    private GameObject[] activeLayer;

    /// <summary>Original win parts.</summary>
    [SerializeField]
    private GameObject[] winParts;

    /// <summary>Original lose parts.</summary>
    [SerializeField]
    private GameObject[] loseParts;

    /// <summary>Original filters active.</summary>
    [SerializeField]
    private GameObject[] filtersActive;

    /// <summary>Original empty slots.</summary>
    [SerializeField]
    private GameObject[] emptySlots;

    /// <summary>Original stats selected.</summary>
    [SerializeField]
    private GameObject[] statsSelected;

    /// <summary>Original summit.</summary>
    [SerializeField]
    private GameObject summit;

    /// <summary>Original detail icon underneath the next reward.</summary>
    [SerializeField]
    private GameObject detailGraphic;

    /// <summary>Original last reward.</summary>
    [SerializeField]
    private GameObject lastReward;

    /// <summary>Original cloud.</summary>
    [SerializeField]
    private Image cloud;

    /// <summary>Original shade.</summary>
    [SerializeField]
    private Image shade;

    /// <summary>Original previous shade.</summary>
    [SerializeField]
    private Image previousShade;

    /// <summary>Original key fill.</summary>
    [SerializeField]
    private Image keyFill;

    /// <summary>Original fade.</summary>
    [SerializeField]
    private Image fade;

    /// <summary>Original fires.</summary>
    [SerializeField]
    private Image[] fires;

    /// <summary>Original faces.</summary>
    [SerializeField]
    private Image[] faces;

    /// <summary>Original bodies.</summary>
    [SerializeField]
    private Image[] bodies;

    /// <summary>Original professions.</summary>
    [SerializeField]
    private Image[] professions;

    /// <summary>Original enemies.</summary>
    [SerializeField]
    private Image[] enemies;

    /// <summary>Original slot icons.</summary>
    [SerializeField]
    private Image[] slotIcons;

    /// <summary>Victory item controls, in the same order as the result list.</summary>
    [SerializeField]
    private Button[] resultItems;

    /// <summary>Reset on each result, including unused cells.</summary>
    private readonly int[] resultDefinitions = new int[4];

    /// <summary>Original slot frames.</summary>
    [SerializeField]
    private Image[] slotFrames;

    /// <summary>Original result titles.</summary>
    [SerializeField]
    private Image[] resultTitles;

    /// <summary>Original stat heads.</summary>
    [SerializeField]
    private Image[] statHeads;

    /// <summary>Original stat bars.</summary>
    [SerializeField]
    private Image[] statBars;

    /// <summary>Original door.</summary>
    [SerializeField]
    private Image[] door;

    /// <summary>Original frames.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Original hero heads.</summary>
    [SerializeField]
    private Sprite[] heroHeads;

    /// <summary>Original hero bodies.</summary>
    [SerializeField]
    private Sprite[] heroBodies;

    /// <summary>Original item icons.</summary>
    [SerializeField]
    private Sprite[] itemIcons;

    /// <summary>Original borders.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Original roles.</summary>
    [SerializeField]
    private Sprite[] roles;

    /// <summary>Original win art.</summary>
    [SerializeField]
    private Sprite[] winArt;

    /// <summary>Original lose art.</summary>
    [SerializeField]
    private Sprite[] loseArt;

    /// <summary>Original stat art.</summary>
    [SerializeField]
    private Sprite[] statArt;

    /// <summary>Original hero ids.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Original body ids.</summary>
    [SerializeField]
    private int[] bodyIds;

    /// <summary>Original item ids.</summary>
    [SerializeField]
    private int[] itemIds;

    /// <summary>Original model ids.</summary>
    [SerializeField]
    private int[] modelIds;

    /// <summary>Original jump ids.</summary>
    [SerializeField]
    private int[] jumpIds;

    /// <summary>Original interval.</summary>
    [SerializeField]
    private float interval;

    /// <summary>Original actors.</summary>
    [SerializeField]
    private SkeletonGraphic[] actors;

    /// <summary>Original models.</summary>
    [SerializeField]
    private SkeletonDataAsset[] models;

    /// <summary>Original skip button.</summary>
    [SerializeField]
    private Button skipButton;

    /// <summary>Original sweep button.</summary>
    [SerializeField]
    private Button sweepButton;

    /// <summary>Original empty team button.</summary>
    [SerializeField]
    private Button emptyTeamButton;

    /// <summary>Original filter buttons.</summary>
    [SerializeField]
    private Button[] filterButtons;

    /// <summary>Original remove buttons.</summary>
    [SerializeField]
    private Button[] removeButtons;

    /// <summary>Original stat buttons.</summary>
    [SerializeField]
    private Button[] statButtons;

    /// <summary>Original jump buttons.</summary>
    [SerializeField]
    private Button[] jumpButtons;

    /// <summary>Return follows the visible partner button below the original result background.</summary>
    [SerializeField]
    private RectTransform[] resultActions;

    /// <summary>Original roster scroll.</summary>
    [SerializeField]
    private ScrollRect rosterScroll;

    /// <summary>Original drop scroll.</summary>
    [SerializeField]
    private ScrollRect dropScroll;

    /// <summary>Original key ratio.</summary>
    [SerializeField]
    private Text keyRatio;

    /// <summary>Original buy price.</summary>
    [SerializeField]
    private Text buyPrice;

    /// <summary>Original sweep price.</summary>
    [SerializeField]
    private Text sweepPrice;

    /// <summary>Original enemy powers.</summary>
    [SerializeField]
    private Text[] enemyPowers;

    /// <summary>Original hero names.</summary>
    [SerializeField]
    private Text[] heroNames;

    /// <summary>Original hero powers.</summary>
    [SerializeField]
    private Text[] heroPowers;

    /// <summary>Original monster powers.</summary>
    [SerializeField]
    private Text[] monsterPowers;

    /// <summary>Source tier ribbons on seal drops and previews.</summary>
    [SerializeField]
    private Text[] tierLabels;

    /// <summary>Original slot labels.</summary>
    [SerializeField]
    private Text[] slotLabels;

    /// <summary>Original stat names.</summary>
    [SerializeField]
    private Text[] statNames;

    /// <summary>Original stat amounts.</summary>
    [SerializeField]
    private Text[] statAmounts;

    /// <summary>Original slider.</summary>
    [SerializeField]
    private Slider slider;

    /// <summary>Original cards.</summary>
    [SerializeField]
    private string[] cards;

    /// <summary>Original ribbons.</summary>
    [SerializeField]
    private string[] ribbons;

    /// <summary>Original trades.</summary>
    [SerializeField]
    private string[] trades;

    /// <summary>Original stars.</summary>
    [SerializeField]
    private string[] stars;

    /// <summary>Original playback.</summary>
    [SerializeField]
    private ArenaBattlePlayback playback;

    /// <summary>Original notice.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Original moving controls.</summary>
    [SerializeField]
    private CanvasGroup movingControls;

    /// <summary>Original skip visual.</summary>
    [SerializeField]
    private CanvasGroup skipVisual;

    /// <summary>Snapshot of the last acknowledged player action.</summary>
    private TowerSave state;

    /// <summary>Party draft in configured column order.</summary>
    private readonly List<int> team = new List<int>();

    /// <summary>Owned and deployable cards sorted by combat power.</summary>
    private HeroCard[] roster;

    /// <summary>Committed keys displayed in both key controls.</summary>
    private long keys;

    /// <summary>Committed purchase currency.</summary>
    private long funds;

    /// <summary>Current displayed second.</summary>
    private long second;

    /// <summary>Unscaled time for skip availability.</summary>
    private float skipAt;

    /// <summary>Retained report for the statistics tab until the result closes.</summary>
    private ArenaBattleStatistics[] stats;

    /// <summary>Current statistics animation.</summary>
    private Coroutine filling;

    /// <summary>Release report playback and stop active transitions.</summary>
    public override void Deactive()
    {
        slider.onValueChanged.RemoveListener(Price);
        StopAllCoroutines();
        playback.Close();
        state = null;

        base.Deactive();
    }

    /// <summary>Warm up the original hero card template prior to the first list binding.</summary>
    /// <param name="village">Current hero collection.</param>
    /// <param name="complete">Presentation owner checks the current session on completion.</param>
    public void Prepare(HomeVillageEntity village, Action<bool> complete)
    {
        roster = HeroCard.Capture(village).Where(card => card.star > 0 && HeroResources.BattleReady(card.heroId))
            .OrderByDescending(card => card.power).ToArray();
        var paths = cards.Concat(ribbons).Concat(trades).Concat(stars).Concat(roster.Select(card => card.portrait));

        WidgetSpritePath.Prepare(paths.Where(path => !string.IsNullOrEmpty(path)), complete);
    }

    /// <summary>Enter the current floor or resume the unfinished presentation.</summary>
    /// <param name="village">Current owner of the tower ledger.</param>
    /// <returns>Whether the tower can open.</returns>
    public bool Enter(HomeVillageEntity village)
    {
        state = village.ReadTower();
        if (state == null || !vm)
            return false;

        Layout();
        Balance(village);
        Map();
        Show(Page.Main);
        if (state.pending != null)
            BeginBattle(false);

        return true;
    }

    /// <summary>Route a confirmed entity operation back to the active screen.</summary>
    /// <param name="village">Committed inventory owner.</param>
    /// <param name="latest">New ledger snapshot.</param>
    /// <param name="command">Original request type.</param>
    /// <param name="ok">Whether the operation committed.</param>
    public void Respond(HomeVillageEntity village, TowerSave latest, TowerCommand command, bool ok)
    {
        state = latest;
        Balance(village);
        if (!ok)
        {
            Tip(Excel.TEXT_TOWER_RETRY);

            return;
        }

        switch (command)
        {
            case TowerCommand.Challenge:
                BeginBattle(!Visible(Page.Result));
                break;
            case TowerCommand.Finish:
                Result();
                break;
            case TowerCommand.Sweep:
                SweepRewards(village);
                Show(Page.Drops);
                break;
            case TowerCommand.Quit:
                Return(false);
                break;
            case TowerCommand.Speed:
                playback.SetSpeed(state.speedup);
                break;
        }
    }

    /// <summary>Attach listeners once for this noncached page lifetime.</summary>
    /// <returns>Whether the root metadata and list are initialized.</returns>
    protected override bool Bind()
    {
        vm.GuideText = CommonText.Get(Excel.TEXT_TOWER_INFO);
        vm.ExitClick = button => Request(TowerCommand.Close);
        vm.KeysClick = button => Show(Page.Keys);
        vm.HelpClick = button => Show(Page.Help);
        vm.RankingClick = button => Tip(Excel.TEXT_ARENA_MORE);
        vm.ChallengeClick = button => SelectTeam();
        vm.EmptyTeamClick = button => SelectTeam();
        vm.DetailsClick = button => Show(Page.Detail);
        vm.SweepClick = button => Sweep();
        vm.CloseInfoClick = button => Show(Page.Help, false);
        vm.CloseDetailsClick = button => Show(Page.Detail, false);
        vm.CloseKeysClick = button => Show(Page.Keys, false);
        vm.CloseSweepClick = button => Show(Page.Sweep, false);
        vm.CloseTeamClick = button => Show(Page.Team, false);
        vm.PurchaseClick = button => Buy();
        vm.LessClick = button => Change(-1);
        vm.MoreClick = button => Change(1);
        vm.ConfirmSweepClick = button => keys < Excel.towerSettingConfig[1].KeyCost * (long)Math.Round(slider.value)
            ? Tip(Excel.TEXT_TOWER_KEY) : Request(TowerCommand.Sweep);
        vm.QuickClick = button => Quick();
        vm.StartClick = button => team.Count == 0 ? Tip(Excel.TEXT_TOWER_EMPTY) : Request(TowerCommand.Challenge);
        vm.SkipClick = button => Finish();
        vm.ReturnClick = button => Return(false);
        vm.AdjustClick = button => Return(true);
        vm.ContinueClick = button => state.currentId == 0 ? Return(false) : Request(TowerCommand.Challenge);
        vm.InspectClick = button => Inspect();
        vm.CloseStatsClick = button => Show(Page.Stats, false);
        vm.SweptSeals = new VList<VMStatueItem>();
        vm.CloseDropsClick = button => Show(Page.Drops, false);
        vm.Roster = new VList<VMArenaHero>();

        Connect(filterButtons, Filter);
        Connect(removeButtons, index => Toggle(team[index]));
        Connect(statButtons, Metric);

        Connect(resultItems, index =>
        {
            if (resultDefinitions[index] > 0)
                Send(new ReqStatuePreview { defId = resultDefinitions[index] });
        });

        Connect(jumpButtons, index => Request(TowerCommand.Close, jumpIds[index]));
        slider.onValueChanged.AddListener(Price);

        return true;
    }

    /// <summary>Bind fixed row controls by their original positions.</summary>
    /// <param name="buttons">Serialized controls.</param>
    /// <param name="action">Operation against the current displayed row.</param>
    private static void Connect(Button[] buttons, Action<int> action)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => action(index));
        }
    }

    /// <summary>Send immutable displayed identities with each action.</summary>
    /// <param name="command">Operation to validate.</param>
    /// <param name="guide">Optional configured defeat destination.</param>
    /// <returns>Whether the request was dispatched.</returns>
    private bool Request(TowerCommand command, int guide = 0)
    {
        return Send(new ReqTower {
            command = command,
            revision = state.revision,
            quantity = (int)Math.Round(slider.value),
            team = team.ToArray(),
            fast = !state.speedup,
            guideId = guide
        });
    }

    /// <summary>Show a common nonblocking feedback message.</summary>
    /// <param name="key">Generated language key.</param>
    /// <returns>Whether handled.</returns>
    private bool Tip(int key)
    {
        notice.Show(key);

        return true;
    }

    /// <summary>Format a localized display.</summary>
    /// <param name="key">Generated language key.</param>
    /// <param name="args">Original dynamic values.</param>
    /// <returns>Current localized text.</returns>
    private static string Format(int key, params object[] args)
    {
        return string.Format(CommonText.Get(key), args);
    }

    /// <summary>Toggle one original screen without rebuilding its controls.</summary>
    /// <param name="page">Target layer.</param>
    /// <param name="open">Whether the layer becomes visible.</param>
    /// <returns>Whether handled.</returns>
    private bool Show(Page page, bool open = true)
    {
        pages[(int)page].SetActive(open);

        return true;
    }

    /// <summary>Read actual screen visibility.</summary>
    /// <param name="page">Target layer.</param>
    /// <returns>Whether the layer is active.</returns>
    private bool Visible(Page page)
    {
        return pages[(int)page].activeSelf;
    }

    /// <summary>Project both safe insets back to the full viewport for background coverage.</summary>
    private void Layout()
    {
        var area = new Rect(safeArea.anchorMin, safeArea.anchorMax - safeArea.anchorMin);
        if (area.height <= 0 || area.width <= 0 || safeArea.rect.height <= 0)
            return;

        var lower = new Vector2(-area.xMin / area.width, -area.yMin / area.height);
        var upper = new Vector2((1 - area.xMin) / area.width, (1 - area.yMin) / area.height);
        foreach (var background in backdrops)
        {
            background.anchorMin = lower;
            background.anchorMax = upper;
        }

        header.anchorMax = new Vector2(0, upper.y);
        footer.anchorMin = new Vector2(0, lower.y);
        foreach (var panel in dialogs)
            panel.localScale = Vector3.one * Mathf.Min(1, safeArea.rect.height / panel.sizeDelta.y);
    }

    /// <summary>Sample the source fire frame, countdown and delayed skip on their respective clocks.</summary>
    private void Update()
    {
        if (state == null || !vm)
            return;

        Layout();
        int frame = (int)(Time.unscaledTime / interval) % frames.Length;
        if (fires[0].sprite != frames[frame])
        {
            foreach (var fire in fires)
                fire.sprite = frames[frame];
        }

        if (Visible(Page.Battle) && !skipButton.interactable && Time.unscaledTime >= skipAt)
        {
            skipButton.interactable = true;
            skipVisual.alpha = 1;
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (now == second)
            return;

        second = now;
        if (Visible(Page.Keys) || Visible(Page.Sweep) || state.nextRefresh > 0 && now >= state.nextRefresh)
            Request(TowerCommand.Refresh);
    }

    /// <summary>Recompute availability from the committed key count after every change.</summary>
    /// <param name="village">Owner of both independent balances.</param>
    private void Balance(HomeVillageEntity village)
    {
        var config = Excel.towerSettingConfig[1];
        keys = village.Count(config.KeyItemID);
        funds = village.Count(config.CostItemID);
        Slot(17, config.KeyItemID, config.OnceBuyNum.ToString());
        vm.KeyCount = $"{keys}/{config.Limit}";
        vm.BuyLeft = Format(Excel.TEXT_TOWER_BUY, config.DayBuyLimit - state.purchased, config.DayBuyLimit);
        keyRatio.text = vm.KeyCount;
        keyFill.fillAmount = (float)keys / config.Limit;
        buyPrice.text = $"{funds}/{config.CostItemNum}";
        buyPrice.color = funds < config.CostItemNum ? new Color32(255, 43, 43, 255) : new Color32(79, 236, 24, 255);
        long minutes = Math.Max(1, (state.nextRefresh - DateTimeOffset.UtcNow.ToUnixTimeSeconds()) / 60);
        vm.KeyRecovery = keys >= config.Limit ? CommonText.Get(Excel.TEXT_TOWER_FULL)
            : Format(Excel.TEXT_TOWER_TIME, minutes, config.RefreshNum);
        slider.maxValue = keys / config.KeyCost > 1 ? keys / config.KeyCost : 1.1f;
        slider.SetValueWithoutNotify(Math.Min(slider.value, Math.Max(1, keys / config.KeyCost)));

        Price(slider.value);
    }

    /// <summary>Request one configured key purchase.</summary>
    /// <returns>Whether handled.</returns>
    private bool Buy()
    {
        var rule = Excel.towerSettingConfig[1];
        if (state.purchased >= rule.DayBuyLimit)
            return Tip(Excel.TEXT_TOWER_LIMIT);
        if (funds < rule.CostItemNum)
            return Tip(Excel.TEXT_TOWER_COST);

        return Request(TowerCommand.Buy);
    }

    /// <summary>Preview only the previously cleared row.</summary>
    /// <returns>Whether a cleared floor exists.</returns>
    private bool Sweep()
    {
        if (state.clearedId == 0)
            return false;

        var ids = Excel.towerFloorConfig[state.clearedId].PreviewItemIDs;
        for (int i = 0; i < 5; i++)
            Slot(12 + i, i < ids.Count ? ids[i] : 0, "");

        slider.SetValueWithoutNotify(1);
        Price(1);

        return Show(Page.Sweep);
    }

    /// <summary>Clamp step buttons to actual capacity with a display minimum of one.</summary>
    /// <param name="delta">One unit in either direction.</param>
    /// <returns>Whether handled.</returns>
    private bool Change(int delta)
    {
        slider.value = Mathf.Clamp((int)Math.Round(slider.value) + delta, 1, (int)slider.maxValue);

        return true;
    }

    /// <summary>Preserve source midpoint rounding and insufficient balance feedback.</summary>
    /// <param name="value">Unrounded slider value.</param>
    private void Price(float value)
    {
        long count = (long)Math.Round(value);
        long cost = count * Excel.towerSettingConfig[1].KeyCost;
        vm.SweepAmount = count.ToString();
        sweepPrice.text = $"{cost}/{keys}";
        sweepPrice.color = keys < cost ? new Color32(255, 43, 43, 255) : new Color32(31, 24, 13, 255);
    }

    /// <summary>Apply one reusable original item slot.</summary>
    /// <param name="index">Preassigned visual position.</param>
    /// <param name="id">Item identity, zero hides the cell.</param>
    /// <param name="label">Amount, rate or first-clear label.</param>
    private void Slot(int index, int id, string label)
    {
        var cell = slotIcons[index].transform.parent;
        if (index > 0 && index < 12)
            cell = cell.parent;

        if (index >= 18)
        {
            int definition = id == 0 ? 0 : Excel.towerItemConfig[id].DefID;
            resultDefinitions[index - 18] = definition;
            resultItems[index - 18].targetGraphic.raycastTarget = definition > 0;
        }

        cell.gameObject.SetActive(id != 0);
        if (id == 0)
            return;

        slotIcons[index].sprite = itemIcons[Array.IndexOf(itemIds, id)];
        slotFrames[index].sprite = borders[Excel.towerItemConfig[id].Quality];
        slotLabels[index].text = label;
        int tier = Excel.towerItemConfig[id].Tier;
        tierLabels[index].transform.parent.gameObject.SetActive(tier > 0);
        if (tier > 0)
            tierLabels[index].text = Format(Excel.TEXT_FIRST_RECHARGE_TIER, tier);
    }

    /// <summary>Project the committed grant, never the floor preview, into the reward display.</summary>
    private void Rewards()
    {
        int start = 18;
        int end = 22;
        var ordered = state.rewards.OrderByDescending(pair =>
        {
            int tier = Excel.towerItemConfig[pair.Key].Tier;

            return tier == 0 ? 99 : tier;
        }).ThenByDescending(pair => Excel.towerItemConfig[pair.Key].Quality);

        foreach (var pair in ordered)
            Slot(start++, pair.Key, pair.Value.ToString());

        for (int i = start; i < end; i++)
            Slot(i, 0, "");
    }

    /// <summary>Keep paid sweep instances distinct even when their definition IDs match.</summary>
    /// <param name="village">Current owner of the committed sweep receipt.</param>
    private void SweepRewards(HomeVillageEntity village)
    {
        string receipt = "sweep:" + state.clearedId + ":" + state.revision;
        var rows = new VList<VMStatueItem>();
        var items = village.ReadTotems().Where(item => item.receipt == receipt)
            .OrderByDescending(item => Excel.totemConfig[item.defId].Tier)
            .ThenByDescending(item => Excel.totemConfig[item.defId].Quality);
        foreach (var item in items)
        {
            var seal = Excel.totemConfig[item.defId];
            rows.Add(new VMStatueItem
            {
                instanceId = item.id,
                target = "",
                Badge = false,
                Selected = false,
                SealIcon = seal.IconPath,
                SealBorder = "Assets/Data/Widgets/Common/Icons/" + borders[seal.Quality / 2].name + ".png",
                Tier = Format(Excel.TEXT_STATUE_TIER, seal.Tier),
                ChooseClick = button => Send(new ReqStatuePreview { defId = item.defId, instanceId = item.id })
            });
        }

        vm.SweptSeals = rows;
        dropScroll.StopMovement();
        dropScroll.verticalNormalizedPosition = 1;
    }

    /// <summary>Project current and upcoming opponents, the historical layer and previews.</summary>
    private void Map()
    {
        bool active = state.currentId != 0;
        foreach (var part in activeLayer)
            part.SetActive(active);

        team.Clear();
        team.AddRange(state.team);
        summit.SetActive(!active);
        emptyTeamButton.gameObject.SetActive(active && team.Count == 0);
        sweepButton.gameObject.SetActive(state.clearedId != 0);
        lastReward.SetActive(state.clearedId != 0);
        if (state.clearedId != 0)
            vm.LastFloor = Format(Excel.TEXT_TOWER_LAYER, Excel.towerFloorConfig[state.clearedId].Layer);

        for (int i = 0; i < 5; i++)
            Actor(i, i < team.Count ? team[i] : 0);

        if (!active)
        {
            for (int i = 5; i < actors.Length; i++)
                Actor(i, 0);

            return;
        }

        var floor = Excel.towerFloorConfig[state.currentId];
        vm.FloorLabel = Format(Excel.TEXT_TOWER_LAYER, floor.Layer);
        vm.DetailTitle = vm.FloorLabel;
        vm.TeamTitle = vm.FloorLabel;
        var guards = floor.Heros.Select(id => Excel.towerHeroConfig[id]).ToArray();
        vm.GuardPower = ExploreNumberText.Format(guards.Sum(guard => (long)guard.Power));
        vm.DefensePower = Format(Excel.TEXT_TOWER_POWER, vm.GuardPower);
        Excel.towerFloorConfig.TryGetValue(floor.NextID, out var next);
        for (int i = 0; i < guards.Length; i++)
        {
            var guard = guards[i];
            Actor(5 + i, guard.Hero);
            Actor(10 + i, next == null ? 0 : Excel.towerHeroConfig[next.Heros[i]].Hero);
            faces[i].sprite = heroHeads[Array.IndexOf(heroIds, guard.Hero)];
            enemies[i].sprite = heroBodies[Array.IndexOf(bodyIds, guard.Hero)];
            enemyPowers[i].text = ExploreNumberText.Format(guard.Power);
            monsterPowers[i].text = enemyPowers[i].text;
        }

        Slot(0, floor.NextRewardItemID, "");
        detailGraphic.SetActive(floor.NextRewardItemID == 0);
        vm.NextDrop = floor.NextRewardItemID == 0 ? "" : Format(Excel.TEXT_TOWER_NEXT, floor.NextRewardCount);
        Slot(1, floor.FirstItemIDs.Single(), CommonText.Get(Excel.TEXT_TOWER_FIRST));
        for (int i = 0; i < 5; i++)
        {
            bool show = i < floor.PreviewItemIDs.Count;
            int item = show ? floor.PreviewItemIDs[i] : 0;
            string rate = show ? $"{floor.PreviewWeights[i] / 100}%" : "";
            Slot(2 + i, item, rate);
            Slot(7 + i, item, rate);
        }
    }

    /// <summary>Reuse the authored map projection, reversing only the guards.</summary>
    /// <param name="index">Actor position within the three displayed parties.</param>
    /// <param name="id">Hero identity, zero clears the slot.</param>
    private void Actor(int index, int id)
    {
        var graphic = actors[index];
        graphic.gameObject.SetActive(id != 0);
        if (id == 0)
        {
            graphic.Clear();
            graphic.skeletonDataAsset = null;

            return;
        }

        var model = models[Array.IndexOf(modelIds, id)];
        if (graphic.skeletonDataAsset == model && graphic.IsValid)
            return;

        graphic.skeletonDataAsset = model;
        graphic.Initialize(true);
        graphic.AnimationState.SetAnimation(0, idle, true);
        graphic.Skeleton.SetToSetupPose();
        graphic.Skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
        float[] vertices = null;
        graphic.Skeleton.GetBounds(out _, out _, out _, out float height, ref vertices);
        float scale = 135f / Mathf.Max(1, height * 100f);
        graphic.transform.localScale = new Vector3(index < 5 ? scale : -scale, scale, 1);
    }

    /// <summary>Restore the committed party before any edits.</summary>
    /// <returns>Whether selection is available.</returns>
    private bool SelectTeam()
    {
        if (state.currentId == 0)
            return false;

        team.Clear();
        team.AddRange(state.team.Where(id => roster.Any(card => card.heroId == id)));
        Filter(0);
        RefreshTeam();

        return Show(Page.Team);
    }

    /// <summary>Show the original filtered, horizontal HeroMainCom list.</summary>
    /// <param name="filter">Zero for all, otherwise one-based trade index.</param>
    private void Filter(int filter)
    {
        var list = vm.Roster;
        list.Clear();
        rosterScroll.StopMovement();
        rosterScroll.content.anchoredPosition = Vector2.zero;
        for (int i = 0; i < filtersActive.Length; i++)
            filtersActive[i].SetActive(i == filter);

        foreach (var card in roster)
        {
            if (filter != 0 && card.profession + 1 != filter)
                continue;

            list.Add(new VMArenaHero {
                heroId = card.heroId,
                target = string.Empty,
                ChooseClick = button => Toggle(card.heroId),
                CardName = card.name,
                CardPower = ExploreNumberText.Format(card.power),
                CardLevel = card.level.ToString(),
                CardFrame = cards[card.quality],
                Ribbon = ribbons[card.quality],
                Profession = trades[card.profession],
                Portrait = card.portrait,
                Star0 = Star(card.star, 0),
                Star1 = Star(card.star, 1),
                Star2 = Star(card.star, 2),
                Selected = team.Contains(card.heroId)
            });
        }
    }

    /// <summary>Project the same three-star groups as the hero collection.</summary>
    /// <param name="total">Star count.</param>
    /// <param name="slot">Visible position.</param>
    /// <returns>Asset path for this slot.</returns>
    private string Star(int total, int slot)
    {
        return stars[slot <= (total - 1) % 3 ? (total - 1) / 3 + 1 : 0];
    }

    /// <summary>Choose by combat power from the entire roster or clear the party.</summary>
    /// <returns>Whether handled.</returns>
    private bool Quick()
    {
        if (team.Count == 0)
            team.AddRange(roster.Take(Excel.towerSettingConfig[1].TeamSize).Select(card => card.heroId));
        else
            team.Clear();

        RefreshTeam();

        return true;
    }

    /// <summary>Select or remove an owned hero.</summary>
    /// <param name="hero">Stable card identity.</param>
    /// <returns>Whether handled.</returns>
    private bool Toggle(int hero)
    {
        if (!team.Remove(hero) && team.Count < Excel.towerSettingConfig[1].TeamSize)
            team.Add(hero);

        RefreshTeam();

        return true;
    }

    /// <summary>Update both the card checkmarks and staged body artwork.</summary>
    private void RefreshTeam()
    {
        team.Sort((a, b) => Excel.fightModelConfig[a].Column.CompareTo(Excel.fightModelConfig[b].Column));
        for (int i = 0; i < vm.Roster.Count; i++)
            vm.Roster[i].Selected = team.Contains(vm.Roster[i].heroId);

        long power = 0;
        for (int i = 0; i < removeButtons.Length; i++)
        {
            bool selected = i < team.Count;
            emptySlots[i].SetActive(!selected);
            removeButtons[i].gameObject.SetActive(selected);
            if (!selected)
                continue;

            var card = roster.First(entry => entry.heroId == team[i]);
            bodies[i].sprite = heroBodies[Array.IndexOf(bodyIds, card.heroId)];
            professions[i].sprite = roles[card.profession];
            heroNames[i].text = card.name;
            heroPowers[i].text = ExploreNumberText.Format(card.power);
            power += card.power;
        }

        vm.QuickLabel = CommonText.Get(team.Count == 0 ? Excel.TEXT_TOWER_QUICK : Excel.TEXT_TOWER_CLEAR);
        vm.AttackPower = Format(Excel.TEXT_TOWER_POWER, ExploreNumberText.Format(power));
    }

    /// <summary>Replace only the presentation after a confirmed challenge.</summary>
    /// <param name="transition">Use the full original entry timing on first entry.</param>
    private void BeginBattle(bool transition)
    {
        if (transition)
            StartCoroutine(Transition(Battle));
        else
            Battle();
    }

    /// <summary>Fade to the original black transition and release input after switching.</summary>
    /// <param name="change">Change at the source one-second point.</param>
    /// <returns>Unscaled presentation timeline.</returns>
    private IEnumerator Transition(Action change)
    {
        fade.gameObject.SetActive(true);
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 1)
        {
            fade.color = new Color(0, 0, 0, Mathf.Clamp01((Time.unscaledTime - start) / .4f));

            yield return null;
        }

        change();
        start = Time.unscaledTime;
        while (Time.unscaledTime - start < .4f)
        {
            fade.color = new Color(0, 0, 0, 1 - (Time.unscaledTime - start) / .4f);

            yield return null;
        }

        fade.gameObject.SetActive(false);
    }

    /// <summary>Play the actual immutable report and expose the skip control after one second.</summary>
    private void Battle()
    {
        playback.Close();
        Show(Page.Team, false);
        Show(Page.Result, false);
        Show(Page.Battle);
        team.Clear();
        team.AddRange(state.team);
        stats = ArenaBattleStatistics.Calculate(state.pending, true);
        vm.BattleLayer = Format(Excel.TEXT_TOWER_LAYER, Excel.towerFloorConfig[state.currentId].Layer);
        skipButton.interactable = false;
        skipVisual.alpha = .5f;
        skipAt = Time.unscaledTime + 1;
        if (!playback.Play(state.pending, state.speedup, Round, Completed))
        {
            Show(Page.Battle, false);
            Tip(Excel.TEXT_TOWER_RETRY);
            Request(TowerCommand.Quit);
        }
    }

    /// <summary>Advance the round label on the recorded turn.</summary>
    /// <param name="remaining">Rounds before timeout.</param>
    private void Round(int remaining)
    {
        vm.Rounds = Format(Excel.TEXT_TOWER_ROUND, remaining);
    }

    /// <summary>Complete only while the same report remains displayed.</summary>
    private void Completed()
    {
        if (isActiveAndEnabled && Visible(Page.Battle))
            Finish();
    }

    /// <summary>Skip and natural completion share a single settlement operation.</summary>
    /// <returns>Whether the pending report was submitted.</returns>
    private bool Finish()
    {
        return state.pending != null && Request(TowerCommand.Finish);
    }

    /// <summary>Show the committed result over the report.</summary>
    private void Result()
    {
        playback.Close();
        var position = resultActions[0].anchoredPosition;
        position.y = resultActions[state.won ? 1 : 2].anchoredPosition.y;
        resultActions[0].anchoredPosition = position;
        foreach (var part in winParts)
            part.SetActive(state.won);
        foreach (var part in loseParts)
            part.SetActive(!state.won);
        for (int i = 0; i < resultTitles.Length; i++)
            resultTitles[i].sprite = state.won ? winArt[i] : loseArt[i];

        if (state.won)
            Rewards();

        Show(Page.Result);
    }

    /// <summary>Release the battle presentation and return through the original transition.</summary>
    /// <param name="adjust">Open party selection after a loss.</param>
    /// <returns>Whether handled.</returns>
    private bool Return(bool adjust)
    {
        StartCoroutine(Transition(() =>
        {
            Show(Page.Result, false);
            Show(Page.Battle, false);
            Map();
            if (adjust)
                SelectTeam();
            else if (state.won && state.currentId != 0)
                StartCoroutine(Ascend());
        }));

        return true;
    }

    /// <summary>Open the recorded combat statistics.</summary>
    /// <returns>Whether handled.</returns>
    private bool Inspect()
    {
        Show(Page.Stats);
        Metric(0);

        return true;
    }

    /// <summary>Compute the original percentage and per-party maxima.</summary>
    /// <param name="type">Damage, damage taken, or healing.</param>
    private void Metric(int type)
    {
        if (filling != null)
            StopCoroutine(filling);

        var values = stats.Select(row => type == 0 ? row.damage : type == 1 ? row.taken : row.healing).ToArray();
        long total = Math.Max(1, values.Sum());
        for (int i = 0; i < statsSelected.Length; i++)
            statsSelected[i].SetActive(i == type);

        for (int i = 0; i < statHeads.Length; i++)
        {
            statNames[i].transform.parent.gameObject.SetActive(i < stats.Length);
            if (i >= stats.Length)
                continue;

            var card = roster.First(hero => hero.heroId == stats[i].heroId);
            statHeads[i].sprite = heroHeads[Array.IndexOf(heroIds, card.heroId)];
            statNames[i].text = card.name;
            statBars[i].sprite = statArt[type];
            statAmounts[i].text = $"{ExploreNumberText.Format(values[i])} <color=#ffa627>"
                + $"( {(double)values[i] / total * 100:F0}% )</color>";
        }

        filling = StartCoroutine(Fill(values));
    }

    /// <summary>Animate original statistic bars over half a second.</summary>
    /// <param name="values">One selected metric per participant.</param>
    /// <returns>Presentation timeline.</returns>
    private IEnumerator Fill(long[] values)
    {
        float max = Math.Max(1, values.Max());
        float start = Time.unscaledTime;
        float progress;
        do
        {
            progress = Mathf.Clamp01((Time.unscaledTime - start) * 2);
            for (int i = 0; i < values.Length; i++)
                statBars[i].fillAmount = values[i] / max * (1 - Mathf.Pow(1 - progress, 5));

            yield return null;
        } while (progress < 1);

        filling = null;
    }

    /// <summary>Run through the old doorway, scroll four backgrounds and emerge on the current layer.</summary>
    /// <returns>Source move, unlock, in and hero_out timeline.</returns>
    private IEnumerator Ascend()
    {
        movingControls.blocksRaycasts = false;
        var start = Time.unscaledTime;
        var positions = floors.Select(floor => floor.anchoredPosition).ToArray();
        var mounts = actors.Take(team.Count).Select(actor => (RectTransform)actor.transform.parent).ToArray();
        var homes = mounts.Select(mount => mount.anchoredPosition).ToArray();
        var siblings = mounts.Select(mount => mount.GetSiblingIndex()).ToArray();
        for (int i = 0; i < mounts.Length; i++)
        {
            mounts[i].SetParent(floors[2], false);
            actors[i].AnimationState.SetAnimation(0, run, true);
        }

        cloud.gameObject.SetActive(true);
        shade.gameObject.SetActive(true);
        float elapsed;
        do
        {
            elapsed = Time.unscaledTime - start;
            float offset = 466 * 1.5f * Mathf.Pow(1 - Mathf.Clamp01((elapsed - 1.25f) * 24 / 17), 2);
            for (int i = 0; i < floors.Length; i++)
                floors[i].anchoredPosition = positions[i] + Vector2.up * offset;

            cloud.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(elapsed / .75f));
            cloud.transform.localScale = Vector3.one * (1 + .2f * Mathf.Clamp01(elapsed / .75f));
            shade.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((elapsed - .25f) * 2));
            previousShade.color = new Color(1, 1, 1, Mathf.Clamp01((elapsed - .95833f) * 2));
            movingControls.alpha = elapsed < 2 ? 1 - Mathf.Clamp01(elapsed / .375f) : Mathf.Clamp01((elapsed - 2) * 4);
            float open = Mathf.Clamp01((elapsed * 24 - 20) / 3);
            door[0].gameObject.SetActive(open == 1);
            for (int i = 1; i < door.Length; i++)
            {
                door[i].gameObject.SetActive(open < 1);
                door[i].transform.localScale = new Vector3(1 - .48f * open, 1, 1);
            }

            for (int i = 0; i < mounts.Length; i++)
            {
                var mount = mounts[i];
                if (elapsed < 2.25f)
                {
                    float enter = Mathf.Clamp01((elapsed * 24 - (i < 3 ? 23 : 24)) / 11);
                    var threshold = new Vector2(360, -332) * 1.5f;
                    var approach = Vector2.Lerp(homes[i], threshold, Mathf.Clamp01(elapsed / .8f));
                    mount.anchoredPosition = Vector2.Lerp(approach, new Vector2(360, -240) * 1.5f, enter);
                    mount.localScale = Vector3.one * (1 - .6f * enter);
                    mount.gameObject.SetActive(enter < 1);
                }
                else
                {
                    if (mount.parent != floors[1])
                    {
                        mount.SetParent(floors[1], false);
                        mount.localScale = Vector3.one;
                        mount.gameObject.SetActive(true);
                    }

                    float left = Mathf.Clamp01(1 - (elapsed - 2.25f) * 24 / (16 + i));
                    mount.anchoredPosition = homes[i] + Vector2.left * (i < 4 ? 487 : 527) * 1.5f * left * left;
                }
            }

            yield return null;
        } while (elapsed < 3.125f);

        for (int i = 0; i < mounts.Length; i++)
            actors[i].AnimationState.SetAnimation(0, idle, true);

        foreach (int index in Enumerable.Range(0, mounts.Length).OrderBy(i => siblings[i]))
            mounts[index].SetSiblingIndex(siblings[index]);

        shade.gameObject.SetActive(false);
        cloud.gameObject.SetActive(false);
        movingControls.blocksRaycasts = true;
    }
}
