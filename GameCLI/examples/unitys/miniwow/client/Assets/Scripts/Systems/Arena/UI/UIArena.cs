using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Actions that cross from an arena screen to the local economy.</summary>
public enum ArenaCommand
{
    /// <summary>Close intent.</summary>
    Close,

    /// <summary>Buy intent.</summary>
    Buy,

    /// <summary>Refresh intent.</summary>
    Refresh,

    /// <summary>Exchange intent.</summary>
    Exchange,

    /// <summary>Save intent.</summary>
    Save,

    /// <summary>Challenge intent.</summary>
    Challenge,

    /// <summary>Finish intent.</summary>
    Finish,

    /// <summary>Speed intent.</summary>
    Speed,

    /// <summary>Rollover intent.</summary>
    Rollover
}

/// <summary>Original page intent with the displayed identities and offer revision.</summary>
public sealed class ReqArena : UIRequestEvent
{
    /// <summary>Action on the current page.</summary>
    public ArenaCommand command { get; set; }

    /// <summary>Version of the displayed offer.</summary>
    public long revision { get; set; }

    /// <summary>Guard UID or record identity.</summary>
    public long id { get; set; }

    /// <summary>Shop configuration key.</summary>
    public int shop { get; set; }

    /// <summary>Requested quantity.</summary>
    public int quantity { get; set; }

    /// <summary>Ownership keys in formation order.</summary>
    public int[] team { get; set; }

    /// <summary>Requested speed preference.</summary>
    public bool fast { get; set; }
}

/// <summary>Original PlayMode and PvPArena screens sharing the same noncached session.</summary>
[Config("Assets/Data/Widgets/Arena/UIArena.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIArena : UIWidget<VMArena>
{
    /// <summary>Original screen hierarchy order, from background to foreground.</summary>
    private enum Screen
    {
        /// <summary>Trial screen.</summary>
        Trial,

        /// <summary>Rank screen.</summary>
        Rank,

        /// <summary>Bubble screen.</summary>
        Bubble,

        /// <summary>Rewards screen.</summary>
        Rewards,

        /// <summary>Shop screen.</summary>
        Shop,

        /// <summary>Exchange screen.</summary>
        Exchange,

        /// <summary>Records screen.</summary>
        Records,

        /// <summary>Challenge screen.</summary>
        Challenge,

        /// <summary>Buy screen.</summary>
        Buy,

        /// <summary>Adjust screen.</summary>
        Adjust,

        /// <summary>Prepare screen.</summary>
        Prepare,

        /// <summary>Battle screen.</summary>
        Battle,

        /// <summary>Result screen.</summary>
        Result,

        /// <summary>History screen.</summary>
        History,

        /// <summary>Stats screen.</summary>
        Stats
    }

    /// <summary>Source formation pose.</summary>
    private const string pose = "battle_idle";

    /// <summary>Guide target namespace in the source tutorial.</summary>
    private const string path = "PvPArena/PvPArenaPreparePage/heroList/";

    /// <summary>Authored more buttons.</summary>
    [SerializeField]
    private Button[] moreButtons;

    /// <summary>Authored podium buttons.</summary>
    [SerializeField]
    private Button[] podiumButtons;

    /// <summary>Authored offer buttons.</summary>
    [SerializeField]
    private Button[] offerButtons;

    /// <summary>Authored info buttons.</summary>
    [SerializeField]
    private Button[] infoButtons;

    /// <summary>Authored filter buttons.</summary>
    [SerializeField]
    private Button[] filterButtons;

    /// <summary>Authored remove buttons.</summary>
    [SerializeField]
    private Button[] removeButtons;

    /// <summary>Authored reward tabs.</summary>
    [SerializeField]
    private Button[] rewardTabs;

    /// <summary>Authored stat tabs.</summary>
    [SerializeField]
    private Button[] statTabs;

    /// <summary>Authored metric buttons.</summary>
    [SerializeField]
    private Button[] metricButtons;

    /// <summary>Authored side buttons.</summary>
    [SerializeField]
    private Button[] sideButtons;

    /// <summary>Authored goods buttons.</summary>
    [SerializeField]
    private Button[] goodsButtons;

    /// <summary>Authored resources.</summary>
    [SerializeField]
    private Text[] resources;

    /// <summary>Authored podium names.</summary>
    [SerializeField]
    private Text[] podiumNames;

    /// <summary>Authored podium power.</summary>
    [SerializeField]
    private Text[] podiumPower;

    /// <summary>Authored podium points.</summary>
    [SerializeField]
    private Text[] podiumPoints;

    /// <summary>Authored offer names.</summary>
    [SerializeField]
    private Text[] offerNames;

    /// <summary>Authored offer power.</summary>
    [SerializeField]
    private Text[] offerPower;

    /// <summary>Authored offer points.</summary>
    [SerializeField]
    private Text[] offerPoints;

    /// <summary>Authored offer bonus.</summary>
    [SerializeField]
    private Text[] offerBonus;

    /// <summary>Authored award titles.</summary>
    [SerializeField]
    private Text[] awardTitles;

    /// <summary>Authored goods names.</summary>
    [SerializeField]
    private Text[] goodsNames;

    /// <summary>Authored goods costs.</summary>
    [SerializeField]
    private Text[] goodsCosts;

    /// <summary>Authored goods limits.</summary>
    [SerializeField]
    private Text[] goodsLimits;

    /// <summary>Authored stat names.</summary>
    [SerializeField]
    private Text[] statNames;

    /// <summary>Authored stat numbers.</summary>
    [SerializeField]
    private Text[] statNumbers;

    /// <summary>Authored stat totals.</summary>
    [SerializeField]
    private Text[] statTotals;

    /// <summary>Authored stat players.</summary>
    [SerializeField]
    private Text[] statPlayers;

    /// <summary>Authored defense levels.</summary>
    [SerializeField]
    private Text[] defenseLevels;

    /// <summary>Authored bubble levels.</summary>
    [SerializeField]
    private Text[] bubbleLevels;

    /// <summary>Authored award amounts.</summary>
    [SerializeField]
    private Text[] awardAmounts;

    /// <summary>Authored result amounts.</summary>
    [SerializeField]
    private Text[] resultAmounts;

    /// <summary>Authored history amounts.</summary>
    [SerializeField]
    private Text[] historyAmounts;

    /// <summary>Authored podium icons.</summary>
    [SerializeField]
    private Image[] podiumIcons;

    /// <summary>Authored podium frames.</summary>
    [SerializeField]
    private Image[] podiumFrames;

    /// <summary>Authored offer icons.</summary>
    [SerializeField]
    private Image[] offerIcons;

    /// <summary>Authored offer frames.</summary>
    [SerializeField]
    private Image[] offerFrames;

    /// <summary>Authored award icons.</summary>
    [SerializeField]
    private Image[] awardIcons;

    /// <summary>Authored award borders.</summary>
    [SerializeField]
    private Image[] awardBorders;

    /// <summary>Authored result icons.</summary>
    [SerializeField]
    private Image[] resultIcons;

    /// <summary>Authored history icons.</summary>
    [SerializeField]
    private Image[] historyIcons;

    /// <summary>Authored shop icons.</summary>
    [SerializeField]
    private Image[] shopIcons;

    /// <summary>Authored stat icons.</summary>
    [SerializeField]
    private Image[] statIcons;

    /// <summary>Authored stat bars.</summary>
    [SerializeField]
    private Image[] statBars;

    /// <summary>Authored total bars.</summary>
    [SerializeField]
    private Image[] totalBars;

    /// <summary>Mirrored overview backgrounds in original win controller order.</summary>
    [SerializeField]
    private GameObject[] statBackgrounds;

    /// <summary>Self and opponent outcome images.</summary>
    [SerializeField]
    private Image[] statBadges;

    /// <summary>Victory and defeat sprites from the original badge gear.</summary>
    [SerializeField]
    private Sprite[] statBadgeArt;

    /// <summary>Winning and losing progress bar fills.</summary>
    [SerializeField]
    private Sprite[] statFillArt;

    /// <summary>Authored health.</summary>
    [SerializeField]
    private Image[] health;

    /// <summary>Authored heads.</summary>
    [SerializeField]
    private Image[] heads;

    /// <summary>Authored frames.</summary>
    [SerializeField]
    private Image[] frames;

    /// <summary>Authored defense icons.</summary>
    [SerializeField]
    private Image[] defenseIcons;

    /// <summary>Authored bubble icons.</summary>
    [SerializeField]
    private Image[] bubbleIcons;

    /// <summary>Authored medal icons.</summary>
    [SerializeField]
    private Image[] medalIcons;

    /// <summary>Authored goods frames.</summary>
    [SerializeField]
    private Image[] goodsFrames;

    /// <summary>Authored result titles.</summary>
    [SerializeField]
    private Image[] resultTitles;

    /// <summary>Authored preview icons.</summary>
    [SerializeField]
    private Image[] previewIcons;

    /// <summary>Authored avatars.</summary>
    [SerializeField]
    private Sprite[] avatars;

    /// <summary>Authored borders.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Authored hero heads.</summary>
    [SerializeField]
    private Sprite[] heroHeads;

    /// <summary>Authored medals.</summary>
    [SerializeField]
    private Sprite[] medals;

    /// <summary>Authored win art.</summary>
    [SerializeField]
    private Sprite[] winArt;

    /// <summary>Authored lose art.</summary>
    [SerializeField]
    private Sprite[] loseArt;

    /// <summary>Authored item icons.</summary>
    [SerializeField]
    private Sprite[] itemIcons;

    /// <summary>Authored item borders.</summary>
    [SerializeField]
    private Sprite[] itemBorders;

    /// <summary>Authored avatar ids.</summary>
    [SerializeField]
    private int[] avatarIds;

    /// <summary>Authored border ids.</summary>
    [SerializeField]
    private int[] borderIds;

    /// <summary>Authored hero ids.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Authored model ids.</summary>
    [SerializeField]
    private int[] modelIds;

    /// <summary>Authored item ids.</summary>
    [SerializeField]
    private int[] itemIds;

    /// <summary>Authored cards.</summary>
    [SerializeField]
    private string[] cards;

    /// <summary>Authored ribbons.</summary>
    [SerializeField]
    private string[] ribbons;

    /// <summary>Authored trades.</summary>
    [SerializeField]
    private string[] trades;

    /// <summary>Authored stars.</summary>
    [SerializeField]
    private string[] stars;

    /// <summary>Authored avatar paths.</summary>
    [SerializeField]
    private string[] avatarPaths;

    /// <summary>Authored border paths.</summary>
    [SerializeField]
    private string[] borderPaths;

    /// <summary>Single original UI effect projection shared by the portrait surfaces.</summary>
    [SerializeField]
    private RawImage projection;

    /// <summary>Podium particle frames.</summary>
    [SerializeField]
    private GameObject[] podiumFramesCrests;

    /// <summary>Opponent selection particle frames.</summary>
    [SerializeField]
    private GameObject[] offerFramesCrests;

    /// <summary>Battle, settlement and statistics particle frames.</summary>
    [SerializeField]
    private GameObject[] framesCrests;

    /// <summary>Victory-only lettering from the fail controller.</summary>
    [SerializeField]
    private GameObject victoryTitle;

    /// <summary>Authored models.</summary>
    [SerializeField]
    private SkeletonDataAsset[] models;

    /// <summary>Authored fighters.</summary>
    [SerializeField]
    private SkeletonGraphic[] fighters;

    /// <summary>Authored playback.</summary>
    [SerializeField]
    private ArenaBattlePlayback playback;

    /// <summary>Authored quantity.</summary>
    [SerializeField]
    private Slider quantity;

    /// <summary>Authored notice.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Authored preview item.</summary>
    [SerializeField]
    private Image previewItem;

    /// <summary>Authored flight.</summary>
    [SerializeField]
    private Image flight;

    /// <summary>Authored bag.</summary>
    [SerializeField]
    private CanvasGroup bag;

    /// <summary>Icon inside the moving quality frame.</summary>
    [SerializeField]
    private Image movingItem;

    /// <summary>Original shop particle at the destination.</summary>
    [SerializeField]
    private BuildingUpgradeEffect arrival;

    /// <summary>Items in one pack, by display position.</summary>
    [SerializeField]
    private Text[] packAmounts;

    /// <summary>Actual quality frame of the selected pack.</summary>
    [SerializeField]
    private Image previewFrame;

    /// <summary>Per-pack amount independent of the slider.</summary>
    [SerializeField]
    private Text previewAmount;

    /// <summary>Original quantity button strip.</summary>
    [SerializeField]
    private Button[] shortcuts;

    /// <summary>Reset and configured step labels.</summary>
    [SerializeField]
    private Text[] shortcutLabels;

    /// <summary>Contiguous unlocked area quantity steps.</summary>
    private List<int> steps;

    /// <summary>Current token balance for the confirmation price.</summary>
    private long tokens;

    /// <summary>Submitted display position.</summary>
    private int selectedSlot;

    /// <summary>Accepted purchases awaiting their receipt animation.</summary>
    private readonly Queue<int> receipts = new Queue<int>();

    /// <summary>Authored rosters.</summary>
    [SerializeField]
    private ScrollRect[] rosters;

    /// <summary>Authored award scroll.</summary>
    [SerializeField]
    private ScrollRect awardScroll;

    /// <summary>Foreground rectangle managed by ViewportSafeArea.</summary>
    [SerializeField]
    private RectTransform safeArea;

    /// <summary>Modal curtains and battle scenery with viewport-sized parents.</summary>
    [SerializeField]
    private RectTransform[] backdrops;

    /// <summary>Fixed-height artwork attached to the upper edge.</summary>
    [SerializeField]
    private RectTransform[] headers;

    /// <summary>Lower artwork including the stretchable formation panels.</summary>
    [SerializeField]
    private RectTransform[] footers;

    /// <summary>Last normalized foreground bounds.</summary>
    private Rect foreground;

    /// <summary>Last safe height in canvas units.</summary>
    private float safeHeight;

    /// <summary>Authored dialogs.</summary>
    [SerializeField]
    private RectTransform[] dialogs;

    /// <summary>Authored pages.</summary>
    [SerializeField]
    private GameObject[] pages;

    /// <summary>Authored replay hidden.</summary>
    [SerializeField]
    private GameObject[] replayHidden;

    /// <summary>Authored details.</summary>
    [SerializeField]
    private GameObject[] details;

    /// <summary>Authored totals.</summary>
    [SerializeField]
    private GameObject[] totals;

    /// <summary>Authored podium rows.</summary>
    [SerializeField]
    private GameObject[] podiumRows;

    /// <summary>Authored offer rows.</summary>
    [SerializeField]
    private GameObject[] offerRows;

    /// <summary>Authored award rows.</summary>
    [SerializeField]
    private GameObject[] awardRows;

    /// <summary>Authored stat rows.</summary>
    [SerializeField]
    private GameObject[] statRows;

    /// <summary>Authored filters active.</summary>
    [SerializeField]
    private GameObject[] filtersActive;

    /// <summary>Authored speed states.</summary>
    [SerializeField]
    private GameObject[] speedStates;

    /// <summary>Authored shop rows.</summary>
    [SerializeField]
    private GameObject[] shopRows;

    /// <summary>Detached, currently displayed offer and records.</summary>
    private ArenaSave state;

    /// <summary>Actual eligible heroes ordered by power.</summary>
    private HeroCard[] roster;

    /// <summary>Currently edited formation.</summary>
    private readonly List<int> team = new List<int>();

    /// <summary>Stable opponent identity for preparation.</summary>
    private long target;

    /// <summary>Current offer in the confirmation popup.</summary>
    private Config.ArenaShop selected;

    /// <summary>Report displayed by live combat or a read-only replay.</summary>
    private ArenaRecord current;

    /// <summary>Report being inspected in statistics.</summary>
    private ArenaRecord statistics;

    /// <summary>Distinguishes the read-only report path.</summary>
    private bool replay;

    /// <summary>Most recent displayed ticket balance.</summary>
    private long tickets;

    /// <summary>Current reward period.</summary>
    private int period;

    /// <summary>Selected statistic.</summary>
    private int metric;

    /// <summary>Selected statistics side.</summary>
    private int side;

    /// <summary>Previous calendar sample.</summary>
    private long second;

    /// <summary>Current exchange motion.</summary>
    private Coroutine flying;

    /// <summary>Original locked and available layouts of banner one.</summary>
    [SerializeField]
    private GameObject[] towerBanners;

    /// <summary>Icon and count hidden after the final victory.</summary>
    [SerializeField]
    private GameObject towerBalance;

    /// <summary>Stop outstanding animations and release the battle renderer.</summary>
    public override void Deactive()
    {
        ClearReceipts();
        notice.gameObject.SetActive(false);
        playback.healthChanged -= Health;
        playback.Close();
        StopAllCoroutines();

        base.Deactive();
    }

    /// <summary>Populate the UI sprite cache before binding recyclable rows.</summary>
    /// <param name="village">Current player roster.</param>
    /// <param name="complete">Completion guarded by the active owner.</param>
    public void Prepare(HomeVillageEntity village, Action<bool> complete)
    {
        var paths = avatarPaths.Concat(borderPaths).Concat(cards).Concat(ribbons).Concat(trades).Concat(stars)
            .Concat(HeroCard.Capture(village).Where(card => card.star > 0 && HeroResources.BattleReady(card.heroId))
                .Select(card => card.portrait));
        WidgetSpritePath.Prepare(paths.Where(path => !string.IsNullOrEmpty(path)), complete);
    }

    /// <summary>Open trials, or recover an interrupted committed report.</summary>
    /// <param name="village">Current economy.</param>
    /// <returns>Whether the original unlock gate remains valid.</returns>
    public bool Enter(HomeVillageEntity village)
    {
        state = village.ReadArena();
        if (state == null)
            return false;

        roster = HeroCard.Capture(village).Where(card => card.star > 0 && HeroResources.BattleReady(card.heroId))
            .OrderByDescending(card => card.power).ToArray();
        foreach (var page in pages)
            page.SetActive(false);

        LayoutBackgrounds();

        Balances(village);
        vm.TrialSummary = state.rank < 0 ? CommonText.Get(Excel.TEXT_ARENA_UNRANKED)
            : Format(Excel.TEXT_ARENA_SUMMARY, state.rank, state.points);
        if (state.pending == 0)
        {
            TrialTower(village);

            return Show(Screen.Trial);
        }

        current = state.records.First(r => r.id == state.pending);
        Ranking();

        return Play(current, false);
    }

    /// <summary>Apply only committed state and keep the current input context on rejection.</summary>
    /// <param name="village">Current inventory.</param>
    /// <param name="latest">Response snapshot.</param>
    /// <param name="command">Operation that returned.</param>
    /// <param name="ok">Whether accepted.</param>
    /// <param name="report">Newly committed battle when present.</param>
    public void Respond(HomeVillageEntity village, ArenaSave latest, ArenaCommand command, bool ok, ArenaRecord report)
    {
        bool changed = state.revision != latest.revision;
        state = latest;
        Balances(village);
        if (!ok || command == ArenaCommand.Rollover)
        {
            if (Visible(Screen.Challenge))
                Offers();
            if (Visible(Screen.Shop))
                Shop();

            Show(Screen.Buy, false);
            Show(Screen.Exchange, false);
            if (Visible(Screen.Prepare) && !state.opponents.Contains(target))
                ClearFormation();

            if (!ok)
                Tip(Rejection(village, command, changed));

            return;
        }

        switch (command)
        {
            case ArenaCommand.Buy:
                Show(Screen.Buy, false);
                break;
            case ArenaCommand.Refresh:
                Offers();
                break;
            case ArenaCommand.Exchange:
                Show(Screen.Exchange, false);
                Shop();
                receipts.Enqueue(selectedSlot);
                if (flying == null)
                    flying = StartCoroutine(Fly());

                break;
            case ArenaCommand.Save:
                ClearFormation();
                Ranking();
                break;
            case ArenaCommand.Challenge:
                ClearFormation();
                if (!Play(report, false))
                    Request(ArenaCommand.Close);

                break;
            case ArenaCommand.Finish:
                current = null;
                Show(Screen.Result, false);
                Show(Screen.History, false);
                Ranking();
                break;
            case ArenaCommand.Speed:
                playback.SetSpeed(state.speedup);
                Speed();
                break;
        }
    }

    /// <summary>Play the native effect once and reuse its transparent target across all visible rows.</summary>
    /// <returns>The current screen's live render target.</returns>
    public Texture CrestTexture()
    {
        projection.gameObject.SetActive(true);

        return projection.texture;
    }

    /// <summary>Connect metadata actions and fixed source slots once per noncached page.</summary>
    /// <returns>Whether the screen is ready.</returns>
    protected override bool Bind()
    {
        vm.TrialExitClick = button => Request(ArenaCommand.Close);
        vm.EnterClick = button => Ranking();
        vm.TowerEnterClick = button => Send(new ReqTowerOpen());
        vm.RankExitClick = button => Request(ArenaCommand.Close);
        vm.ChallengeClick = button => Offers();
        vm.DefenseClick = button => Formation(0);
        vm.RewardClick = button => Rewards(1);
        vm.HistoryClick = button => Records();
        vm.ShopClick = button => Shop();
        vm.ChallengeExitClick = button => Show(Screen.Challenge, false);
        vm.BuyOpenClick = button => Purchase();
        vm.RefreshClick = button => Request(ArenaCommand.Refresh);
        vm.BuyExitClick = button => Show(Screen.Buy, false);
        vm.BuyConfirmClick = button => state.purchased >= Excel.arenaSettingConfig[1].DayBuyLimit
            ? Tip(Excel.TEXT_ARENA_LIMIT) : Request(ArenaCommand.Buy);
        vm.AttackExitClick = button => ClearFormation();
        vm.DefendExitClick = button => ClearFormation();
        vm.AttackConfirmClick = button => Confirm(false);
        vm.DefendConfirmClick = button => Confirm(true);
        vm.AttackClearClick = button => Toggle(0);
        vm.DefendClearClick = button => Toggle(0);
        vm.SkipClick = button => Result();
        vm.SpeedClick = button => Request(ArenaCommand.Speed);
        vm.ResultExitClick = button => Dismiss();
        vm.StatisticClick = button => Statistics(current);
        vm.HistoryExitClick = button => Request(ArenaCommand.Finish);
        vm.RecordsExitClick = button => Show(Screen.Records, false);
        vm.StatsExitClick = button => Show(Screen.Stats, false);
        vm.RewardsExitClick = button => Show(Screen.Rewards, false);
        vm.ShopExitClick = button => Show(Screen.Shop, false);
        vm.ExchangeExitClick = button => Show(Screen.Exchange, false);
        vm.PlusClick = button => Change(1);
        vm.MinusClick = button => Change(-1);
        vm.ExchangeConfirmClick = button => Request(ArenaCommand.Exchange);
        vm.BubbleExitClick = button => Show(Screen.Bubble, false);
        vm.Records = new VList<VMArenaRecord>();
        vm.AttackRoster = new VList<VMArenaHero>();
        vm.DefenseRoster = new VList<VMArenaHero>();
        Connect(moreButtons, i => Tip(Excel.TEXT_ARENA_MORE));
        Connect(podiumButtons, i => Inspect(state.Ranking().ElementAt(i)));
        Connect(offerButtons, i => Formation(state.opponents[i]));
        Connect(infoButtons, i => Tip(Excel.TEXT_ARENA_ROBOT));
        Connect(filterButtons, i => Filter(i % 6));
        Connect(removeButtons, i => Toggle(team[i % 5]));
        Connect(rewardTabs, i => Rewards(i + 1));
        Connect(statTabs, i => Tab(i));

        Connect(metricButtons, i =>
        {
            metric = i;
            Detail();
        });

        Connect(sideButtons, i =>
        {
            side = i;
            Detail();
        });

        Connect(goodsButtons, i => Exchange(i));
        Connect(shortcuts, index => Change(index == 0 ? 1 - (int)quantity.value : steps[index - 1]));
        quantity.onValueChanged.AddListener(Price);
        playback.healthChanged += Health;

        return true;
    }

    /// <summary>Show the live tower banner in the original second position.</summary>
    /// <param name="village">Owner of feature access and regenerated keys.</param>
    private void TrialTower(HomeVillageEntity village)
    {
        var tower = village.towerUnlocked ? village.ReadTower() : null;
        towerBanners[0].SetActive(tower == null);
        towerBanners[1].SetActive(tower != null);
        if (tower == null)
            return;

        var rule = Excel.towerSettingConfig[1];
        towerBalance.SetActive(tower.currentId != 0);
        vm.TowerSummary = tower.currentId == 0 ? CommonText.Get(Excel.TEXT_TOWER_MAX)
            : Format(Excel.TEXT_TOWER_CURRENT, Excel.towerFloorConfig[tower.currentId].Layer);
        vm.TowerKeys = $"{village.Count(rule.KeyItemID)}/{rule.Limit}";
    }

    /// <summary>Listen on the stable fixed positions, reading their current data at click time.</summary>
    /// <param name="buttons">Serialized controls.</param>
    /// <param name="click">Action with current position.</param>
    private static void Connect(Button[] buttons, Action<int> click)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int slot = i;
            buttons[i].onClick.AddListener(() => click(slot));
        }
    }

    /// <summary>Project the screen edges into safe coordinates without moving controls or inner seams.</summary>
    private void LayoutBackgrounds()
    {
        var area = new Rect(safeArea.anchorMin, safeArea.anchorMax - safeArea.anchorMin);
        float height = safeArea.rect.height;
        if (area.width <= 0 || area.height <= 0 || height <= 0 || (foreground == area && safeHeight == height))
            return;

        foreground = area;
        safeHeight = height;
        var lower = new Vector2(-area.xMin / area.width, -area.yMin / area.height);
        var upper = new Vector2((1 - area.xMin) / area.width, (1 - area.yMin) / area.height);
        foreach (var background in backdrops)
        {
            background.anchorMin = lower;
            background.anchorMax = upper;
        }

        foreach (var header in headers)
            header.anchorMax = new Vector2(0, upper.y);

        foreach (var footer in footers)
            footer.anchorMin = new Vector2(0, lower.y);

        foreach (var panel in dialogs)
            Fit(panel);

        if (Visible(Screen.Rank))
            RefreshStandings();
    }

    /// <summary>Keep popup controls inside the actual safe area at both height limits.</summary>
    /// <param name="panel">Centered content bounds.</param>
    private static void Fit(RectTransform panel)
    {
        float available = ((RectTransform)panel.parent).rect.height;
        if (available > 0)
            panel.localScale = Vector3.one * Mathf.Min(1, available / panel.sizeDelta.y);
    }

    /// <summary>Send the actual displayed identity and revision to the authoritative consumer.</summary>
    /// <param name="command">Requested operation.</param>
    /// <returns>Whether dispatched.</returns>
    private bool Request(ArenaCommand command)
    {
        return Send(new ReqArena {
            command = command,
            revision = state.revision,
            id = command == ArenaCommand.Finish ? current.id : target,
            team = team.ToArray(),
            shop = selected?.ID ?? 0,
            quantity = (int)quantity.value,
            fast = !state.speedup
        });
    }

    /// <summary>Expose only the requested source layer.</summary>
    /// <param name="screen">Authored page.</param>
    /// <param name="active">Whether to show it.</param>
    /// <returns>Whether handled.</returns>
    private bool Show(Screen screen, bool active = true)
    {
        if (!active && screen == Screen.Shop)
            ClearReceipts();

        pages[(int)screen].SetActive(active);

        return true;
    }

    /// <summary>Query the actual layer instead of a duplicate navigation flag.</summary>
    /// <param name="screen">Authored page.</param>
    /// <returns>Whether displayed.</returns>
    private bool Visible(Screen screen)
    {
        return pages[(int)screen].activeSelf;
    }

    /// <summary>Present a localized refusal without mutating the request.</summary>
    /// <param name="key">Generated language alias.</param>
    /// <returns>Whether handled.</returns>
    private bool Tip(int key)
    {
        notice.Show(key);

        return true;
    }

    /// <summary>Format a complete CommonText sentence.</summary>
    /// <param name="key">Generated alias.</param>
    /// <param name="args">Runtime values.</param>
    /// <returns>Localized label.</returns>
    private static string Format(int key, params object[] args)
    {
        return string.Format(CommonText.Get(key), args);
    }

    /// <summary>Resolve language references generated for original table names.</summary>
    /// <param name="key">Exported value.</param>
    /// <returns>Localized name.</returns>
    private static string NameOf(string key)
    {
        return int.TryParse(key, out int value) ? Excel.propLanguageById(value) : key;
    }

    /// <summary>Use the same current balances for trial, rank and purchase views.</summary>
    /// <param name="village">Economy view.</param>
    private void Balances(HomeVillageEntity village)
    {
        var rule = Excel.arenaSettingConfig[1];
        resources[0].text = village.Count(village.configuration.GoldID).ToString();
        resources[1].text = village.Count(rule.CostItemID).ToString();
        tickets = village.Count(rule.TicketItemID);
        vm.TicketCount = $"{tickets}/{rule.Limit}";
        tokens = village.Count(rule.TokenItemID);
        vm.ShopBalance = tokens.ToString();
        steps = Excel.shopAreaConfig.Values.OrderBy(area => area.ID)
            .TakeWhile(area => village.IsShopAreaUnlocked(area.ID)).LastOrDefault()?.QuickBuyNum ?? new List<int>();
        vm.RefreshCost = rule.RefreshItemNum.ToString();
        for (int i = 0; i < rule.PreviewItemIDs.Count; i++)
            previewIcons[i].sprite = Item(rule.PreviewItemIDs[i]);
    }

    /// <summary>Resolve a preloaded award in the authored item catalog.</summary>
    /// <param name="id">Item key.</param>
    /// <returns>Original icon.</returns>
    private Sprite Item(int id)
    {
        return itemIcons[Array.IndexOf(itemIds, id)];
    }

    /// <summary>Resolve a portrait by stable hero identity.</summary>
    /// <param name="id">Hero key.</param>
    /// <returns>Original portrait.</returns>
    private Sprite Hero(int id)
    {
        return heroHeads[Array.IndexOf(heroIds, id)];
    }

    /// <summary>Resolve a guard definition from the long identity.</summary>
    /// <param name="uid">Guard identity.</param>
    /// <returns>Static formation.</returns>
    private static Config.ArenaRobot Robot(long uid)
    {
        return Excel.arenaRobotConfig[ArenaSave.RobotId(uid)];
    }

    /// <summary>Use the deployed guard's configured power exactly once.</summary>
    /// <param name="uid">Guard identity.</param>
    /// <returns>Team power.</returns>
    private static long Power(long uid)
    {
        return Robot(uid).Heros.Sum(key => (long)Excel.arenaRobotHeroConfig[key].Power);
    }

    /// <summary>Resolve the original player portrait.</summary>
    /// <param name="uid">Standing identity.</param>
    /// <returns>Portrait index.</returns>
    private int Avatar(long uid)
    {
        return uid == 0 ? 0 : Array.IndexOf(avatarIds, Robot(uid).Head);
    }

    /// <summary>Resolve the original border.</summary>
    /// <param name="uid">Standing identity.</param>
    /// <returns>Configured border index.</returns>
    private int Border(long uid)
    {
        return uid == 0 ? 0 : Array.IndexOf(borderIds, Robot(uid).Border);
    }

    /// <summary>Apply the configured static or animated border to a fixed portrait.</summary>
    /// <param name="image">Static frame.</param>
    /// <param name="crest">Animated frame.</param>
    /// <param name="uid">Standing identity.</param>
    private void SetBorder(Image image, GameObject crest, long uid)
    {
        int index = Border(uid);
        image.gameObject.SetActive(index >= 0);
        if (index >= 0)
            image.sprite = borders[index];

        crest.SetActive(index < 0 && Robot(uid).Border == 1003);
    }

    /// <summary>Populate the podium and recycled rows from the same ordered list.</summary>
    /// <returns>Whether handled.</returns>
    private bool Ranking()
    {
        Show(Screen.Trial, false);
        Show(Screen.Rank);
        RefreshStandings();

        return true;
    }

    /// <summary>Rebind the ordered rows so FancyView measures the current viewport after a resize.</summary>
    private void RefreshStandings()
    {
        long power = roster.Where(hero => state.defense.Contains(hero.heroId)).Sum(hero => hero.power);
        vm.PersonalRank = Format(Excel.TEXT_ARENA_RANK, state.rank < 0
            ? CommonText.Get(Excel.TEXT_ARENA_UNRANKED) : state.rank.ToString());
        vm.PersonalPower = power.ToString();
        vm.PersonalPoints = state.points.ToString();
        Defense(defenseIcons, defenseLevels);

        var rows = new List<VMArenaRank>();
        int place = 0;
        foreach (var uid in state.Ranking())
        {
            string label = uid == 0 ? CommonText.Get(Excel.TEXT_ARENA_ME) : NameOf(Robot(uid).Name);
            string rating = (uid == 0 ? power : Power(uid)).ToString();
            string points = (uid == 0 ? state.points : Robot(uid).Scope).ToString();
            if (place < podiumRows.Length)
            {
                podiumRows[place].SetActive(true);
                podiumNames[place].text = label;
                podiumPower[place].text = rating;
                podiumPoints[place].text = points;
                podiumIcons[place].sprite = avatars[Avatar(uid)];
                SetBorder(podiumFrames[place], podiumFramesCrests[place], uid);
            }
            else
            {
                rows.Add(new VMArenaRank {
                    InspectClick = button => Inspect(uid),
                    Position = (place + 1).ToString(),
                    Player = label,
                    Rating = rating,
                    Points = points,
                    Avatar = avatarPaths[Avatar(uid)],
                    FrameVisible = Border(uid) >= 0,
                    CrestVisible = uid != 0 && Robot(uid).Border == 1003,
                    Frame = Border(uid) >= 0 ? borderPaths[Border(uid)] : string.Empty
                });
            }

            place++;
        }

        for (int i = place; i < podiumRows.Length; i++)
            podiumRows[i].SetActive(false);

        vm.Standings = new VList<VMArenaRank>(rows);
    }

    /// <summary>Show only populated defending heroes in their saved order.</summary>
    /// <param name="icons">Ordered hero portraits.</param>
    /// <param name="levels">Level and star text.</param>
    private void Defense(Image[] icons, Text[] levels)
    {
        for (int i = 0; i < icons.Length; i++)
        {
            icons[i].transform.parent.gameObject.SetActive(i < state.defense.Length);
            if (i >= state.defense.Length)
                continue;

            var card = roster.First(hero => hero.heroId == state.defense[i]);
            icons[i].sprite = Hero(card.heroId);
            levels[i].text = $"{card.level}  ★{card.star}";
        }
    }

    /// <summary>Show the standing owner formation, independently of the restricted challenge info action.</summary>
    /// <param name="uid">Stable entry identity.</param>
    /// <returns>Whether handled.</returns>
    private bool Inspect(long uid)
    {
        if (uid == 0)
            Defense(bubbleIcons, bubbleLevels);
        else
        {
            var members = Robot(uid).Heros.Select(key => Excel.arenaRobotHeroConfig[key]).ToArray();
            for (int i = 0; i < bubbleIcons.Length; i++)
            {
                bubbleIcons[i].transform.parent.gameObject.SetActive(i < members.Length);
                if (i >= members.Length)
                    continue;

                var member = members[i];
                bubbleIcons[i].sprite = Hero(member.Hero);
                bubbleLevels[i].text = $"{member.Lv}  ★{member.Star}";
            }
        }

        return Show(Screen.Bubble);
    }

    /// <summary>Update the five actual offers without retaining listeners from earlier lists.</summary>
    /// <returns>Whether handled.</returns>
    private bool Offers()
    {
        for (int i = 0; i < offerRows.Length; i++)
        {
            offerRows[i].SetActive(i < state.opponents.Length);
            if (i >= state.opponents.Length)
                continue;

            long uid = state.opponents[i];
            offerNames[i].text = NameOf(Robot(uid).Name);
            offerPower[i].text = Power(uid).ToString();
            offerPoints[i].text = Robot(uid).Scope.ToString();
            offerBonus[i].text = Format(Excel.TEXT_ARENA_WIN, Excel.arenaSettingConfig[1].VictoryBasePoints);
            offerIcons[i].sprite = avatars[Avatar(uid)];
            SetBorder(offerFrames[i], offerFramesCrests[i], uid);
        }

        return Show(Screen.Challenge);
    }

    /// <summary>Opening the popup queries remaining purchases only.</summary>
    /// <returns>Whether handled.</returns>
    private bool Purchase()
    {
        var rule = Excel.arenaSettingConfig[1];
        if (tickets > rule.Limit - rule.OnceBuyNum)
            return Tip(Excel.TEXT_ARENA_FULL);

        vm.PurchasePrompt = Format(Excel.TEXT_ARENA_BUY, rule.CostItemNum,
            NameOf(Excel.arenaItemConfig[rule.CostItemID].Name));
        vm.PurchaseLeft = Format(Excel.TEXT_ARENA_LEFT, rule.DayBuyLimit - state.purchased);
        vm.PurchaseCost = rule.CostItemNum.ToString();

        notice.gameObject.SetActive(false);

        return Show(Screen.Buy);
    }

    /// <summary>Reject combat during the final configured settlement window.</summary>
    /// <returns>Whether the clock is inside the lock window.</returns>
    private static bool Locked()
    {
        var now = DateTime.Now;

        return (now.Date.AddDays(1) - now).TotalSeconds <= Excel.arenaSettingConfig[1].LockSeconds;
    }

    /// <summary>Prepare independent attack and defense drafts without issuing a request.</summary>
    /// <param name="uid">Zero for defense or a guard UID.</param>
    /// <returns>Whether handled.</returns>
    private bool Formation(long uid)
    {
        if (uid != 0 && tickets <= 0)
            return Tip(Excel.TEXT_ARENA_TICKET);
        if (uid != 0 && Locked())
            return Tip(Excel.TEXT_ARENA_LOCKED);

        target = uid;
        team.Clear();
        team.AddRange((uid == 0 ? state.defense : state.attack).Where(id => roster.Any(hero => hero.heroId == id)));
        Show(Screen.Challenge, false);
        Show(uid == 0 ? Screen.Adjust : Screen.Prepare);
        if (uid != 0)
        {
            vm.OpponentName = NameOf(Robot(uid).Name);
            vm.OpponentPower = Power(uid).ToString();
            var ids = Robot(uid).Heros.Select(key => Excel.arenaRobotHeroConfig[key].Hero)
                .OrderBy(id => Excel.fightModelConfig[id].Column).ToArray();
            for (int i = 0; i < 5; i++)
                Actor(10 + i, i < ids.Length ? ids[i] : 0);
        }

        Filter(0);
        RefreshFormation();

        return true;
    }

    /// <summary>Restore the original live, filtered list and guide ordinals.</summary>
    /// <param name="filter">Zero for all or one-based profession.</param>
    private void Filter(int filter)
    {
        var list = target == 0 ? vm.DefenseRoster : vm.AttackRoster;
        list.Clear();
        var scroll = rosters[target == 0 ? 0 : 1];
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
        for (int i = 0; i < filtersActive.Length; i++)
            filtersActive[i].SetActive(i % 6 == filter);

        foreach (var card in roster)
        {
            if (filter != 0 && filter != card.profession + 1)
                continue;

            list.Add(new VMArenaHero {
                heroId = card.heroId,
                target = target == 0 ? string.Empty : path + list.Count,
                ChooseClick = button => Toggle(card.heroId),
                CardName = card.name,
                CardPower = card.power.ToString(),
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

    /// <summary>Reuse HeroMainCom's three-slot star groups.</summary>
    /// <param name="total">Actual star level.</param>
    /// <param name="slot">Visible slot.</param>
    /// <returns>Shared hero artwork.</returns>
    private string Star(int total, int slot)
    {
        return stars[slot <= (total - 1) % 3 ? (total - 1) / 3 + 1 : 0];
    }

    /// <summary>Toggle a stable owner or clear all occupied positions.</summary>
    /// <param name="hero">Owner key or zero for the down button.</param>
    /// <returns>Whether handled.</returns>
    private bool Toggle(int hero)
    {
        if (hero == 0)
            team.Clear();
        else if (!team.Remove(hero) && team.Count < Excel.arenaSettingConfig[1].TeamSize)
            team.Add(hero);

        RefreshFormation();

        return true;
    }

    /// <summary>Keep column order and actual equipment power in both team editors.</summary>
    private void RefreshFormation()
    {
        team.Sort((a, b) => Excel.fightModelConfig[a].Column.CompareTo(Excel.fightModelConfig[b].Column));
        var list = target == 0 ? vm.DefenseRoster : vm.AttackRoster;
        for (int i = 0; i < list.Count; i++)
            list[i].Selected = team.Contains(list[i].heroId);

        for (int i = 0; i < 5; i++)
            Actor((target == 0 ? 0 : 5) + i, i < team.Count ? team[i] : 0);

        string power = roster.Where(card => team.Contains(card.heroId)).Sum(card => card.power).ToString();
        if (target == 0)
            vm.DefendPower = power;
        else
            vm.AttackPower = power;
    }

    /// <summary>Reuse the formal Fight skeletons, clearing empty positions and reversing defenders.</summary>
    /// <param name="index">Authored formation position.</param>
    /// <param name="hero">Hero key or zero to clear.</param>
    private void Actor(int index, int hero)
    {
        var graphic = fighters[index];
        var slot = graphic.transform.parent.gameObject;
        slot.SetActive(hero != 0);
        if (hero == 0)
        {
            graphic.Clear();
            graphic.skeletonDataAsset = null;

            return;
        }

        var model = models[Array.IndexOf(modelIds, hero)];
        if (graphic.skeletonDataAsset == model && graphic.IsValid)
            return;

        graphic.skeletonDataAsset = model;
        graphic.Initialize(true);
        graphic.AnimationState.SetAnimation(0, pose, true);
        graphic.Skeleton.SetToSetupPose();
        graphic.Skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
        float[] vertices = null;
        graphic.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
        float scale = 210f / Mathf.Max(1, height * 100f);
        graphic.transform.localScale = new Vector3(index < 10 ? scale : -scale, scale, 1);
    }

    /// <summary>Discard the draft and release pose data.</summary>
    /// <returns>Whether handled.</returns>
    private bool ClearFormation()
    {
        for (int i = 0; i < fighters.Length; i++)
            Actor(i, 0);

        team.Clear();
        Show(Screen.Adjust, false);

        return Show(Screen.Prepare, false);
    }

    /// <summary>Only a nonempty draft may request a real operation.</summary>
    /// <param name="defense">Whether this is the defending team.</param>
    /// <returns>Whether handled.</returns>
    private bool Confirm(bool defense)
    {
        if (team.Count == 0)
            return Tip(Excel.TEXT_ARENA_EMPTY);

        return Request(defense ? ArenaCommand.Save : ArenaCommand.Challenge);
    }

    /// <summary>Start the original report for a challenge or replay without entering results on failure.</summary>
    /// <param name="record">Frozen settlement.</param>
    /// <param name="video">Whether this is read-only.</param>
    /// <returns>Whether handled.</returns>
    private bool Play(ArenaRecord record, bool video)
    {
        current = record;
        replay = video;
        Show(Screen.Battle);
        vm.BattleOpponent = NameOf(Robot(current.uid).Name);
        Heads(0, current.uid);
        Speed();
        if (playback.Play(record.report, state.speedup, Round, Completed))
        {
            if (video)
                Show(Screen.Records, false);

            return true;
        }

        Show(Screen.Battle, false);

        return video && Tip(Excel.TEXT_ARENA_RETRY);
    }

    /// <summary>Bind the two portrait frames for the current report.</summary>
    /// <param name="first">View pair offset.</param>
    /// <param name="uid">Opponent identity.</param>
    private void Heads(int first, long uid)
    {
        heads[first].sprite = avatars[0];
        heads[first + 1].sprite = avatars[Avatar(uid)];
        SetBorder(frames[first], framesCrests[first], 0);
        SetBorder(frames[first + 1], framesCrests[first + 1], uid);
    }

    /// <summary>Refresh the active speed face.</summary>
    private void Speed()
    {
        speedStates[0].SetActive(!state.speedup);
        speedStates[1].SetActive(state.speedup);
    }

    /// <summary>Advance the visible countdown only with recorded rounds.</summary>
    /// <param name="remaining">Rounds left.</param>
    private void Round(int remaining)
    {
        vm.RoundText = Format(Excel.TEXT_ARENA_ROUND, remaining);
    }

    /// <summary>Update aggregate bars on actual impacts.</summary>
    /// <param name="self">Attacker health fraction.</param>
    /// <param name="enemy">Guard health fraction.</param>
    private void Health(float self, float enemy)
    {
        health[0].fillAmount = self;
        health[1].fillAmount = enemy;
    }

    /// <summary>Only complete an attached live report.</summary>
    private void Completed()
    {
        if (isActiveAndEnabled && Visible(Screen.Battle))
            Result();
    }

    /// <summary>Display only frozen numbers, hiding rewards on replays.</summary>
    /// <returns>Whether handled.</returns>
    private bool Result()
    {
        playback.Close();
        Show(Screen.Battle, false);
        Heads(2, current.uid);
        var robot = Robot(current.uid);
        vm.ResultOpponent = NameOf(robot.Name);
        long delta = current.pointsAfter - current.pointsBefore;
        vm.ResultPoints = $"{current.pointsBefore} ({delta:+0;-0;0})";
        vm.EnemyPoints = robot.Scope.ToString();
        int before = current.rankBefore > 0 ? current.rankBefore : Excel.arenaRobotConfig.Count + 1;
        vm.ResultRank = Format(Excel.TEXT_ARENA_RANK, $"{current.rankAfter} ({before - current.rankAfter:+0;-0;0})");
        victoryTitle.SetActive(current.won);
        for (int i = 0; i < resultTitles.Length; i++)
            resultTitles[i].sprite = current.won ? winArt[i] : loseArt[i];

        foreach (var part in replayHidden)
            part.SetActive(!replay);

        if (!replay)
            Drops(current.rewards, resultIcons, resultAmounts);

        return Show(Screen.Result);
    }

    /// <summary>Populate a settlement batch using the actual receipt.</summary>
    /// <param name="items">Committed grants.</param>
    /// <param name="icons">Item displays.</param>
    /// <param name="amounts">Amounts in matching order.</param>
    private void Drops(Dictionary<int, long> items, Image[] icons, Text[] amounts)
    {
        for (int i = 0; i < icons.Length; i++)
        {
            icons[i].transform.parent.gameObject.SetActive(i < items.Count);
            if (i >= items.Count)
                continue;

            var row = items.ElementAt(i);
            icons[i].sprite = Item(row.Key);
            amounts[i].text = row.Value.ToString();
        }
    }

    /// <summary>Preserve historical rewards until the second dismissal.</summary>
    /// <returns>Whether handled.</returns>
    private bool Dismiss()
    {
        if (replay)
        {
            current = null;

            return Show(Screen.Result, false);
        }

        if (current.history.Count == 0)
            return Request(ArenaCommand.Finish);

        int previous = state.records.Skip(1).Select(record => record.rankAfter)
            .DefaultIfEmpty(Excel.arenaRobotConfig.Count + 1).Min();
        vm.HistoryRank = Format(Excel.TEXT_ARENA_BEST, current.rankAfter, previous - current.rankAfter);
        Drops(current.history, historyIcons, historyAmounts);
        Show(Screen.Result, false);

        return Show(Screen.History);
    }

    /// <summary>Use the original report identity for both replay and direct statistics.</summary>
    /// <returns>Whether handled.</returns>
    private bool Records()
    {
        vm.Records.Clear();
        foreach (var record in state.records)
        {
            long uid = record.uid;
            vm.Records.Add(new VMArenaRecord {
                PlayClick = button => Play(record, true),
                InspectClick = button => Statistics(record),
                Opponent = NameOf(Robot(uid).Name),
                Outcome = CommonText.Get(record.won ? Excel.TEXT_ARENA_SUCCESS : Excel.TEXT_ARENA_DEFEAT),
                Rating = Power(uid).ToString(),
                Points = (record.pointsAfter - record.pointsBefore).ToString("+0;-0;0"),
                Date = DateTimeOffset.FromUnixTimeSeconds(record.time).LocalDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                Avatar = avatarPaths[Avatar(uid)],
                FrameVisible = Border(uid) >= 0,
                CrestVisible = uid != 0 && Robot(uid).Border == 1003,
                Frame = Border(uid) >= 0 ? borderPaths[Border(uid)] : string.Empty
            });
        }

        return Show(Screen.Records);
    }

    /// <summary>Show totals and both teams from the selected frozen report.</summary>
    /// <param name="record">Selected receipt.</param>
    /// <returns>Whether handled.</returns>
    private bool Statistics(ArenaRecord record)
    {
        statistics = record;
        side = 0;
        metric = 0;
        Heads(4, record.uid);
        for (int i = 0; i < statBadges.Length; i++)
        {
            int outcome = (i == 0) == record.won ? 0 : 1;
            statBadges[i].sprite = statBadgeArt[outcome];
            for (int j = i; j < totalBars.Length; j += statBadges.Length)
                totalBars[j].sprite = statFillArt[outcome];
        }

        var pathData = record.report.formation[0];
        statPlayers[0].text = pathData.GetMembers().Sum(member => (long)member.power).ToString();
        statPlayers[1].text = NameOf(Robot(record.uid).Name);
        statPlayers[2].text = Power(record.uid).ToString();
        statPlayers[3].text = (record.pointsAfter - record.pointsBefore).ToString("+0;-0;0");
        statPlayers[4].text = "0";
        var self = ArenaBattleStatistics.Calculate(record.report, true);
        var enemy = ArenaBattleStatistics.Calculate(record.report, false);
        for (int i = 0; i < 3; i++)
        {
            long left = self.Sum(row => Value(row, i));
            long right = enemy.Sum(row => Value(row, i));
            float scale = Math.Max(1, Math.Max(left, right));
            statTotals[i * 2].text = left.ToString();
            statTotals[i * 2 + 1].text = right.ToString();
            totalBars[i * 2].fillAmount = left / scale;
            totalBars[i * 2 + 1].fillAmount = right / scale;
        }

        Tab(0);

        return Show(Screen.Stats);
    }

    /// <summary>Switch the source overview and detail groups.</summary>
    /// <param name="tab">Overview or detail.</param>
    private void Tab(int tab)
    {
        statBackgrounds[0].SetActive(tab == 0 && statistics.won);
        statBackgrounds[1].SetActive(tab == 0 && !statistics.won);
        foreach (var node in totals)
            node.SetActive(tab == 0);
        foreach (var node in details)
            node.SetActive(tab != 0);

        if (tab != 0)
            Detail();
    }

    /// <summary>Read one original chart dimension.</summary>
    /// <param name="row">Frozen combatant.</param>
    /// <param name="type">Damage, damage received or healing.</param>
    /// <returns>Actual measured amount.</returns>
    private static long Value(ArenaBattleStatistics row, int type)
    {
        return type == 0 ? row.damage : type == 1 ? row.taken : row.healing;
    }

    /// <summary>Refresh percentages relative to the selected team and bars relative to its top member.</summary>
    private void Detail()
    {
        var rows = ArenaBattleStatistics.Calculate(statistics.report, side == 0);
        float maximum = Math.Max(1, rows.Max(row => Value(row, metric)));
        double total = Math.Max(1, rows.Sum(row => Value(row, metric)));
        for (int i = 0; i < statRows.Length; i++)
        {
            statRows[i].SetActive(i < rows.Length);
            if (i >= rows.Length)
                continue;

            var hero = rows[i];
            long value = Value(hero, metric);
            statIcons[i].sprite = Hero(hero.heroId);
            statNames[i].text = CommonText.Get(Excel.blacksmithHeroConfig[hero.heroId].NameTextID);
            statNumbers[i].text = $"{value} ({value * 100 / total:F0}%)";
            statBars[i].fillAmount = value / maximum;
        }
    }

    /// <summary>Show the source daily or weekly award schedule.</summary>
    /// <param name="repeat">Original repeat type.</param>
    /// <returns>Whether handled.</returns>
    private bool Rewards(int repeat)
    {
        period = repeat;

        var rows = Excel.arenaRankRewardConfig.Values.Where(row => row.RepeatType == repeat)
            .OrderBy(row => row.Min).ToArray();
        for (int i = 0; i < awardRows.Length; i++)
        {
            awardRows[i].SetActive(i < rows.Length);
            if (i >= rows.Length)
                continue;

            var row = rows[i];
            awardTitles[i].gameObject.SetActive(i >= medals.Length);
            awardTitles[i].text = Format(Excel.TEXT_ARENA_RANGE, row.Min, row.Max);
            medalIcons[i].gameObject.SetActive(i < medals.Length);
            if (i < medals.Length)
                medalIcons[i].sprite = medals[i];

            int count = awardIcons.Length / awardRows.Length;
            for (int j = 0; j < count; j++)
            {
                int slot = i * count + j;
                awardIcons[slot].transform.parent.gameObject.SetActive(j < row.ItemIDs.Count);
                if (j >= row.ItemIDs.Count)
                    continue;

                int id = row.ItemIDs[j];
                awardIcons[slot].sprite = Item(id);
                awardBorders[slot].sprite = itemBorders[Array.IndexOf(itemIds, id)];
                awardAmounts[slot].text = row.Amounts[j].ToString();
            }
        }

        awardScroll.StopMovement();
        awardScroll.content.anchoredPosition = Vector2.zero;
        Countdown(DateTime.Now);

        return Show(Screen.Rewards);
    }

    /// <summary>Check local period boundaries while an arena page is open.</summary>
    private void Update()
    {
        if (state == null || !vm)
            return;

        LayoutBackgrounds();
        var now = DateTime.Now;
        long sample = now.Ticks / TimeSpan.TicksPerSecond;
        if (sample == second)
            return;

        second = sample;
        if (now.Ticks / TimeSpan.TicksPerDay > state.day)
            Request(ArenaCommand.Rollover);
        if (Visible(Screen.Rewards))
            Countdown(now);
    }

    /// <summary>Use the exact local midnight and Monday settlement.</summary>
    /// <param name="now">Current local time.</param>
    private void Countdown(DateTime now)
    {
        int days = period == 1 ? 1 : 7 - ((int)now.DayOfWeek + 6) % 7;
        var remaining = now.Date.AddDays(days) - now;
        string label = $"{(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
        vm.RewardTime = Format(period == 1 ? Excel.TEXT_ARENA_DAY : Excel.TEXT_ARENA_WEEK, label);
    }

    /// <summary>Explain the failed commit using the same guard order as the arena ledger.</summary>
    /// <param name="village">Current authoritative inventory.</param>
    /// <param name="command">Rejected operation.</param>
    /// <param name="changed">Whether the displayed offer revision expired.</param>
    /// <returns>Localized feedback key.</returns>
    private int Rejection(HomeVillageEntity village, ArenaCommand command, bool changed)
    {
        if (state.pending != 0 && command != ArenaCommand.Finish && command != ArenaCommand.Speed)
            return Excel.TEXT_ARENA_PENDING;
        if (changed)
            return Excel.TEXT_ARENA_STALE;

        var rule = Excel.arenaSettingConfig[1];
        switch (command)
        {
            case ArenaCommand.Buy:
                if (state.purchased >= rule.DayBuyLimit)
                    return Excel.TEXT_ARENA_LIMIT;
                if (tickets > rule.Limit - rule.OnceBuyNum)
                    return Excel.TEXT_ARENA_FULL;
                if (village.Count(rule.CostItemID) < rule.CostItemNum)
                    return Excel.TEXT_ARENA_SHORT;
                break;
            case ArenaCommand.Refresh:
                if (village.Count(rule.RefreshItemID) < rule.RefreshItemNum)
                    return Excel.TEXT_ARENA_SHORT;
                break;
            case ArenaCommand.Exchange:
                if (selected == null)
                    return Excel.TEXT_ARENA_STALE;
                if (Left(selected) <= 0)
                    return Excel.TEXT_ARENA_SOLD;
                if ((int)quantity.value > Left(selected))
                    return Excel.TEXT_ARENA_STALE;
                if (village.Count(selected.PriceItemID) < (long)selected.PriceAmount * (int)quantity.value)
                    return Excel.TEXT_MARKET_SHORT;
                break;
            case ArenaCommand.Challenge:
                if (Locked())
                    return Excel.TEXT_ARENA_LOCKED;
                if (tickets <= 0)
                    return Excel.TEXT_ARENA_TICKET;
                break;
        }

        return Excel.TEXT_ARENA_FAIL;
    }

    /// <summary>Show only the source PvP inventory in its three-column grid.</summary>
    /// <returns>Whether handled.</returns>
    private bool Shop()
    {
        int index = 0;
        foreach (var offer in Excel.arenaShopConfig.Values.OrderBy(item => item.Sort))
        {
            shopRows[index].SetActive(true);
            shopIcons[index].sprite = Item(offer.ItemID);
            goodsFrames[index].sprite = itemBorders[Array.IndexOf(itemIds, offer.ItemID)];
            goodsNames[index].text = NameOf(Excel.arenaItemConfig[offer.ItemID].Name);
            packAmounts[index].text = offer.Amount.ToString();
            goodsCosts[index].text = offer.PriceAmount.ToString();
            goodsLimits[index].text = Format(Excel.TEXT_ARENA_SHOP, Left(offer));
            index++;
        }

        for (; index < shopRows.Length; index++)
            shopRows[index].SetActive(false);

        return Show(Screen.Shop);
    }

    /// <summary>Read remaining period stock without changing it.</summary>
    /// <param name="offer">Shop row.</param>
    /// <returns>Remaining bundles.</returns>
    private int Left(Config.ArenaShop offer)
    {
        state.exchanged.TryGetValue(offer.ID, out int sold);

        return offer.Limit - sold;
    }

    /// <summary>Show the shop purchase dialog without committing.</summary>
    /// <param name="index">Current display position.</param>
    private void Exchange(int index)
    {
        selected = Excel.arenaShopConfig.Values.OrderBy(item => item.Sort).ElementAt(index);
        int remaining = Left(selected);
        if (remaining <= 0)
        {
            Tip(Excel.TEXT_ARENA_SOLD);

            return;
        }

        selectedSlot = index;
        previewItem.sprite = Item(selected.ItemID);
        previewFrame.sprite = goodsFrames[index].sprite;
        previewAmount.text = selected.Amount.ToString();
        for (int i = 0; i < shortcuts.Length; i++)
        {
            bool shown = i <= steps.Count;
            shortcuts[i].gameObject.SetActive(shown);
            if (shown)
                shortcutLabels[i].text = i == 0 ? CommonText.Get(Excel.TEXT_MARKET_RESET) : "+" + steps[i - 1];
        }

        vm.GoodsName = NameOf(Excel.arenaItemConfig[selected.ItemID].Name);
        vm.GoodsDesc = CommonText.Get(Excel.taskRewardDisplayConfig[selected.ItemID].DescriptionTextID);
        quantity.maxValue = remaining;
        quantity.SetValueWithoutNotify(1);
        Price(1);
        Show(Screen.Exchange);
    }

    /// <summary>Adjust the purchase count using the original slider constraints.</summary>
    /// <param name="step">Signed count change.</param>
    /// <returns>Whether handled.</returns>
    private bool Change(int step)
    {
        quantity.value += step;

        return true;
    }

    /// <summary>Display the current amount and total cost.</summary>
    /// <param name="value">Selected bundles.</param>
    private void Price(float value)
    {
        vm.GoodsAmount = ((int)value).ToString();
        long price = (long)value * selected.PriceAmount;
        vm.GoodsPrice = price > tokens ? $"<color=#ff4646>{price}</color>" : price.ToString();
    }

    /// <summary>Cancel outstanding receipts and release the effect on any shop exit.</summary>
    private void ClearReceipts()
    {
        if (flying != null)
            StopCoroutine(flying);

        flying = null;
        receipts.Clear();
        flight.gameObject.SetActive(false);
        arrival.gameObject.SetActive(false);
        bag.transform.localScale = Vector3.one;
        bag.alpha = 0;
    }

    /// <summary>Deliver every accepted receipt with the original flight, bag pulse and particle.</summary>
    /// <returns>Unscaled presentation sequence.</returns>
    private IEnumerator Fly()
    {
        while (receipts.Count > 0)
        {
            int index = receipts.Dequeue();
            flight.sprite = goodsFrames[index].sprite;
            movingItem.sprite = shopIcons[index].sprite;
            flight.gameObject.SetActive(true);
            var start = shopIcons[index].transform.position;
            for (float time = 0; time < .6f; time += Time.unscaledDeltaTime)
            {
                float value = Mathf.Pow(time / .6f, 4);
                flight.transform.position = Vector3.Lerp(start, bag.transform.position, value);
                flight.transform.localScale = Vector3.one * (.8f * (1 - value));
                bag.alpha = Mathf.Clamp01(time / .2f);

                yield return null;
            }

            flight.gameObject.SetActive(false);
            arrival.transform.position = bag.transform.position;
            arrival.Play();
            for (float time = 0; time < .5f; time += Time.unscaledDeltaTime)
            {
                float pulse = Mathf.PingPong(Mathf.Min(3, time * 10), 1);
                bag.transform.localScale = Vector3.one * (1 + .1f * pulse);
                bag.alpha = Mathf.Clamp01((.5f - time) / .2f);

                yield return null;
            }

            bag.transform.localScale = Vector3.one;
            bag.alpha = 0;
        }

        flying = null;
    }
}
