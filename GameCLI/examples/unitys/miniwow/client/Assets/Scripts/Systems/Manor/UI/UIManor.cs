using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Open the local captain's campaign list.</summary>
public sealed class ReqManorCampaignOpen : UIRequestEvent
{
}

/// <summary>Request the manor Close action.</summary>
public sealed class ReqManorClose : UIRequestEvent
{
}

/// <summary>Request the manor Preview action.</summary>
public sealed class ReqManorPreview : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected index.</summary>
    public int index
    { get; set; }

    /// <summary>Selected workers.</summary>
    public List<long> workers
    { get; set; }
}

/// <summary>Request the manor Dispatch action.</summary>
public sealed class ReqManorDispatch : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected index.</summary>
    public int index
    { get; set; }

    /// <summary>Selected workers.</summary>
    public List<long> workers
    { get; set; }
}

/// <summary>Request the manor Recall action.</summary>
public sealed class ReqManorRecall : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected index.</summary>
    public int index
    { get; set; }

    /// <summary>Selected workers.</summary>
    public List<long> workers
    { get; set; }
}

/// <summary>Request the manor Refresh action.</summary>
public sealed class ReqManorRefresh : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected refresh.</summary>
    public ManorRefresh refresh
    { get; set; }
}

/// <summary>Request the manor Upgrade action.</summary>
public sealed class ReqManorUpgrade : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }
}

/// <summary>Request the manor Bless action.</summary>
public sealed class ReqManorBless : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }
}

/// <summary>Request the manor Reward action.</summary>
public sealed class ReqManorReward : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }
}

/// <summary>Request the manor Recover action.</summary>
public sealed class ReqManorRecover : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected quantity.</summary>
    public int quantity
    { get; set; }
}

/// <summary>Request the manor Train action.</summary>
public sealed class ReqManorTrain : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected worker.</summary>
    public long worker
    { get; set; }
}

/// <summary>Request the manor BuyPopulation action.</summary>
public sealed class ReqManorBuyPopulation : UIRequestEvent
{
    /// <summary>Selected revision.</summary>
    public long revision
    { get; set; }
}

/// <summary>Authored mercenary animations.</summary>
public static class ManorAnimationNames
{
    /// <summary>Carry toward the owner.</summary>
    public const string forward = "walk_f";
}

/// <summary>Project the manor snapshot without advancing the economy from a render callback.</summary>
[Config("Assets/Data/Widgets/Manor/UIManor.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed partial class UIManor : UIWidget<VMManor>
{
    /// <summary>Resource completion notice owned by this page.</summary>
    [SerializeField]
    private ManorDeliveryNotice deliveryNotice;

    /// <summary>Order of the original interactive screens.</summary>
    private enum Page
    {
        /// <summary>Main page.</summary>
        Main,
        /// <summary>Detail page.</summary>
        Detail,
        /// <summary>Workers page.</summary>
        Workers,
        /// <summary>Queue page.</summary>
        Queue,
        /// <summary>Recall page.</summary>
        Recall,
        /// <summary>Refresh page.</summary>
        Refresh,
        /// <summary>Upgrade page.</summary>
        Upgrade,
        /// <summary>Info page.</summary>
        Info,
        /// <summary>Aura page.</summary>
        Aura,
        /// <summary>Fatigue page.</summary>
        Fatigue,
        /// <summary>Bag page.</summary>
        Bag,
        /// <summary>Worker page.</summary>
        Worker,
        /// <summary>Reward page.</summary>
        Reward,
        /// <summary>Confirm a population purchase.</summary>
        Purchase
    }

    /// <summary>Full width return bar below the blessing panel.</summary>
    [SerializeField]
    private RectTransform auraFooter;

    /// <summary>Visible only when the selected team has a travel estimate.</summary>
    [SerializeField]
    private GameObject previewBacking;

    /// <summary>Safe content root.</summary>
    [SerializeField]
    private RectTransform safeArea;

    /// <summary>Physical page shields independent of safe-area margins.</summary>
    [SerializeField]
    private RectTransform[] shades;

    /// <summary>Page activation roots.</summary>
    [SerializeField]
    private GameObject[] pages;

    /// <summary>Source component bounds.</summary>
    [SerializeField]
    private RectTransform[] panels;

    /// <summary>Buttons that return from individual pages.</summary>
    [SerializeField]
    private Button[] dismiss;

    /// <summary>Secondary actions in source order.</summary>
    [SerializeField]
    private Button[] actions;

    /// <summary>Hunt entry at the original right-hand function list position.</summary>
    [SerializeField]
    private Button mysticButton;

    /// <summary>Stage entry projected from WarPoint.</summary>
    [SerializeField]
    private Button campaignButton;

    /// <summary>Current stage on the territory scene.</summary>
    [SerializeField]
    private Text campaignTitle;

    /// <summary>Unclaimed stage rewards.</summary>
    [SerializeField]
    private GameObject campaignBadge;

    /// <summary>Stable source positions.</summary>
    [SerializeField]
    private Button[] locations;

    /// <summary>Source path endpoints and scales.</summary>
    [SerializeField]
    private RectTransform[] paths;

    /// <summary>Real animated defenders.</summary>
    [SerializeField]
    private SkeletonGraphic[] carriers;

    /// <summary>Original worker skeletons.</summary>
    [SerializeField]
    private SkeletonDataAsset[] models;

    /// <summary>Source image assignments.</summary>
    [SerializeField]
    private Sprite[] artwork;

    /// <summary>Worker quality variants.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Carried resource images.</summary>
    [SerializeField]
    private Image[] resources;

    /// <summary>Point labels.</summary>
    [SerializeField]
    private Text[] levels;

    /// <summary>Live arrival labels.</summary>
    [SerializeField]
    private Text[] times;

    /// <summary>Committed worker power at each map point.</summary>
    [SerializeField]
    private Text[] defenderPower;

    /// <summary>Level indicated by the original queue badge.</summary>
    [SerializeField]
    private Text[] queueLevels;

    /// <summary>Fraction of the last configured fatigue threshold.</summary>
    [SerializeField]
    private Image fatigueBar;

    /// <summary>Highlight for the currently active speed.</summary>
    [SerializeField]
    private GameObject[] fatigueMarkers;

    /// <summary>Original speed information buttons.</summary>
    [SerializeField]
    private Button[] fatigueButtons;

    /// <summary>Reward list centered at its original pivot.</summary>
    [SerializeField]
    private ScrollRect rewardList;

    /// <summary>Drag target for overflowing reward rows.</summary>
    [SerializeField]
    private Image rewardViewport;

    /// <summary>Source reward cell size and column count.</summary>
    [SerializeField]
    private GridLayoutGroup rewardGrid;

    /// <summary>Queue row controls.</summary>
    [SerializeField]
    private Button[] recalls;

    /// <summary>Committed queue row labels.</summary>
    [SerializeField]
    private Text[] queueNames;

    /// <summary>Queue arrival labels.</summary>
    [SerializeField]
    private Text[] queueTimes;

    /// <summary>Queue row images.</summary>
    [SerializeField]
    private Image[] queueIcons;

    /// <summary>Reusable content labels.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Selection and detail images.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Current party portraits.</summary>
    [SerializeField]
    private Image[] party;

    /// <summary>Original blessing counters.</summary>
    [SerializeField]
    private Text[] counters;

    /// <summary>Six progress stars.</summary>
    [SerializeField]
    private Image[] stars;

    /// <summary>Attribute gains.</summary>
    [SerializeField]
    private Text[] attributes;

    /// <summary>Upgrade requirement labels.</summary>
    [SerializeField]
    private Text[] costs;

    /// <summary>Upgrade material icons.</summary>
    [SerializeField]
    private Image[] costIcons;

    /// <summary>Received item quantities.</summary>
    [SerializeField]
    private Text[] grants;

    /// <summary>Received item images.</summary>
    [SerializeField]
    private Image[] grantIcons;

    /// <summary>Available resource quantities.</summary>
    [SerializeField]
    private Text[] balances;

    /// <summary>Available resource images.</summary>
    [SerializeField]
    private Image[] currencies;

    /// <summary>Manor level changes.</summary>
    [SerializeField]
    private Text[] changes;

    /// <summary>Requirement feedback.</summary>
    [SerializeField]
    private Text notice;

    /// <summary>Upgrade notification.</summary>
    [SerializeField]
    private GameObject badge;

    /// <summary>Dismissible material detail.</summary>
    [SerializeField]
    private GameObject resourceBubble;

    /// <summary>Filtered material rows in the original source order.</summary>
    [SerializeField]
    private Text[] resourceNames;

    /// <summary>Balances for the visible rows.</summary>
    [SerializeField]
    private Text[] resourceAmounts;

    /// <summary>Material thumbnails.</summary>
    [SerializeField]
    private Image[] resourceImages;

    /// <summary>Measured background height of the resource bubble.</summary>
    [SerializeField]
    private RectTransform bubbleBackground;

    /// <summary>Controls associated with the selected generation mode.</summary>
    [SerializeField]
    private Image[] refreshTabs;

    /// <summary>Worker that may be recalled from another point.</summary>
    private long recallWorker;

    /// <summary>Queue targeted by the open confirmation.</summary>
    private long recallPoint;

    /// <summary>Proposed potion count.</summary>
    private int potionCount;

    /// <summary>Whether the source wood card tab is selected.</summary>
    private bool superRefresh;

    /// <summary>Most recent detached response.</summary>
    private ManorView state;

    /// <summary>Local edit buffer.</summary>
    private readonly List<long> selection = new List<long>();

    /// <summary>Point instance selected by the player.</summary>
    private long pointId;

    /// <summary>Worker inspected in the roster.</summary>
    private long inspected;

    /// <summary>Quoted travel milliseconds per remaining position unit.</summary>
    private double previewRate;

    /// <summary>Only the latest refusal may clear the current notice.</summary>
    private int noticeGeneration;

    /// <summary>Frame time of the last projection.</summary>
    private double received;

    /// <summary>Clear local animation and transient state.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        UnbindLevelInfo();
        ResetManorEffects();
        state = null;
        selection.Clear();
        campaignButton.onClick.RemoveListener(OnCampaignClick);
        mysticButton.onClick.RemoveListener(OnMysticClick);
        foreach (var button in dismiss.Concat(actions).Concat(locations).Concat(recalls).Concat(fatigueButtons))
            button.onClick.RemoveAllListeners();

        base.Deactive();
    }

    /// <summary>Present a committed delivery without altering the reward queue.</summary>
    /// <param name="defId">Original resource definition.</param>
    public void ShowDelivery(int defId)
    {
        deliveryNotice.Show(defId);
    }

    /// <summary>Display a committed snapshot.</summary>
    /// <param name="view">Current snapshot.</param>
    public void Invalidate(ManorView view)
    {
        bool changed = state == null || view.revision != state.revision;
        PrepareManorEffects(view);
        state = view;
        campaignTitle.text = UIManorCampaignStage.Localize(Excel.manorCampaignConfig[view.campaignId].Name);
        campaignBadge.SetActive(view.campaignReward);
        received = Time.unscaledTimeAsDouble;
        if (changed)
        {
            if (Point() == null)
            {
                Hide(Page.Detail);
                Hide(Page.Workers);
                Hide(Page.Recall);
            }

            Refresh();
            if (view.rewards.Count > 0)
                Show(Page.Reward);
        }

        Tick();
        if (changed)
            PlayManorEffects();
    }

    /// <summary>Handle a single synchronous operation response.</summary>
    /// <param name="view">Current snapshot.</param>
    /// <param name="request">Source command.</param>
    /// <param name="ok">Whether the transaction succeeded.</param>
    public void Respond(ManorView view, ReqManor request, bool ok)
    {
        Invalidate(view);
        if (!ok)
        {
            if (request.command != ManorCommand.Preview)
                StartCoroutine(Feedback(Rejection(request)));

            return;
        }

        switch (request.command)
        {
            case ManorCommand.Preview:
                double position = Point()?.position ?? 0;
                previewRate = position > 0 ? (view.previewEnd - view.now) / position : 0;
                previewBacking.SetActive(previewRate > 0);
                labels[6].text = Duration(view.previewEnd - view.now);
                break;
            case ManorCommand.Dispatch:
                Hide(Page.Workers);
                Hide(Page.Detail);
                break;
            case ManorCommand.Recall:
                Hide(Page.Recall);
                if (request.workers.Count == 1 && pages[(int)Page.Workers].activeSelf)
                {
                    int limit = Excel.manorResourceConfig[Point().defId].MaxWorkerCount;
                    if (selection.Count < limit && !selection.Contains(request.workers[0]))
                        selection.Add(request.workers[0]);

                    Preview();
                }
                break;
            case ManorCommand.Refresh:
                Hide(Page.Refresh);
                break;
            case ManorCommand.Reward:
                Hide(Page.Reward);
                break;
            case ManorCommand.Recover:
                Hide(Page.Fatigue);
                break;
            case ManorCommand.BuyPopulation:
                Hide(Page.Purchase);
                break;
        }
    }

    /// <summary>Connect actual source control instances once.</summary>
    /// <returns>Whether the widget was bound.</returns>
    protected override bool Bind()
    {
        BindLevelInfo();
        for (int i = 0; i < fatigueButtons.Length; ++i)
        {
            int index = i;
            fatigueButtons[i].onClick.AddListener(() =>
                StartCoroutine(Feedback(Format(Excel.TEXT_MANOR_SPEED,
                    Excel.manorGlobalConfig[1].FatigueRates[index]))));
        }

        vm.Workers = new VList<VMManorWorker>();
        vm.Roster = new VList<VMManorWorker>();
        vm.LeaveClick = button => Submit(ManorCommand.Close);
        vm.AuraClick = button => Show(Page.Aura);
        vm.DefendClick = button => Choose();
        vm.QuickClick = button => Quick();
        vm.DispatchClick = button => Submit(ManorCommand.Dispatch);
        vm.BlessClick = button => Submit(ManorCommand.Bless);
        for (int i = 0; i < dismiss.Length; ++i)
        {
            Page page = (Page)(i + 1);
            dismiss[i].onClick.AddListener(() => Hide(page));
        }

        for (int i = 0; i < locations.Length; ++i)
        {
            int index = i;
            locations[i].onClick.AddListener(() => OpenPoint(index, Page.Detail));
            recalls[i].onClick.AddListener(() => OpenPoint(index, Page.Recall));
        }

        actions[0].onClick.AddListener(() => Show(Page.Queue));
        actions[1].onClick.AddListener(() => Show(Page.Refresh));
        actions[2].onClick.AddListener(() => Show(Page.Upgrade));
        actions[3].onClick.AddListener(() => Show(Page.Bag));
        actions[4].onClick.AddListener(() => Submit(ManorCommand.Recall));
        actions[5].onClick.AddListener(() => Submit(ManorCommand.Refresh));
        actions[6].onClick.AddListener(() => Submit(ManorCommand.Refresh, refresh: ManorRefresh.Ticket));
        actions[7].onClick.AddListener(() => Submit(ManorCommand.Refresh, refresh: ManorRefresh.Timber));
        actions[8].onClick.AddListener(() => Submit(ManorCommand.Upgrade));
        actions[9].onClick.AddListener(() => Show(Page.Info));
        actions[10].onClick.AddListener(() => Show(Page.Fatigue));
        actions[11].onClick.AddListener(() => UsePotions());
        actions[12].onClick.AddListener(ConfirmPopulation);
        actions[13].onClick.AddListener(() => Submit(ManorCommand.Train));
        actions[14].onClick.AddListener(() => Submit(ManorCommand.Reward));
        actions[15].onClick.AddListener(() => Hide(Page.Recall));
        actions[16].onClick.AddListener(() => ChangePotions(-1));
        actions[17].onClick.AddListener(() => ChangePotions(1));
        actions[18].onClick.AddListener(() => resourceBubble.SetActive(true));
        actions[19].onClick.AddListener(() => resourceBubble.SetActive(false));
        actions[20].onClick.AddListener(() => Hide(Page.Purchase));
        actions[21].onClick.AddListener(() => Submit(ManorCommand.BuyPopulation));
        actions[22].onClick.AddListener(() => RefreshMode(false));
        actions[23].onClick.AddListener(() => RefreshMode(true));
        campaignButton.onClick.AddListener(OnCampaignClick);
        mysticButton.onClick.AddListener(OnMysticClick);
        notice.gameObject.SetActive(false);

        return Show(Page.Main);
    }

    /// <summary>Pass the territory button through the shared request sender.</summary>
    private void OnCampaignClick()
    {
        Send(new ReqManorCampaignOpen());
    }

    /// <summary>Open the realm entrance without starting or charging for a run.</summary>
    private void OnMysticClick()
    {
        Send(new ReqManorExplore { page = MysticPage.Manor, control = MysticControl.Hunt });
    }

    /// <summary>Update presentation only.</summary>
    private void Update()
    {
        if (state != null)
            Tick();
    }

    /// <summary>Resolve the saved identity in the latest revision.</summary>
    /// <returns>Current point or null when retired.</returns>
    private ManorPoint Point()
    {
        return state.points.FirstOrDefault(p => p.id == pointId);
    }

    /// <summary>Pass a detached offer to the business owner.</summary>
    /// <returns>Whether the request was delivered.</returns>
    /// <param name="command">Requested operation.</param>
    /// <param name="quantity">Recovery amount.</param>
    /// <param name="refresh">Refresh offer.</param>
    private bool Submit(ManorCommand command, int quantity = 0, ManorRefresh refresh = ManorRefresh.Free)
    {
        switch (command)
        {
            case ManorCommand.Close:
                return Send(new ReqManorClose());
            case ManorCommand.Preview:
                return Send(new ReqManorPreview
                {
                    revision = state.revision,
                    index = Point()?.index ?? -1,
                    workers = selection.ToList()
                });
            case ManorCommand.Dispatch:
                return Send(new ReqManorDispatch
                {
                    revision = state.revision,
                    index = Point()?.index ?? -1,
                    workers = selection.ToList()
                });
            case ManorCommand.Recall:
                var target = state.points.FirstOrDefault(p => p.id == recallPoint);
                if (target == null || target.endTime == 0)
                    return false;

                var recalled = new List<long>();
                if (recallWorker != 0)
                    recalled.Add(recallWorker);

                return Send(new ReqManorRecall
                {
                    revision = state.revision,
                    index = target.index,
                    workers = recalled
                });
            case ManorCommand.Refresh:
                return Send(new ReqManorRefresh
                {
                    revision = state.revision,
                    refresh = refresh
                });
            case ManorCommand.Upgrade:
                return Send(new ReqManorUpgrade
                {
                    revision = state.revision
                });
            case ManorCommand.Bless:
                return Send(new ReqManorBless
                {
                    revision = state.revision
                });
            case ManorCommand.Reward:
                return Send(new ReqManorReward
                {
                    revision = state.revision
                });
            case ManorCommand.Recover:
                return Send(new ReqManorRecover
                {
                    revision = state.revision,
                    quantity = quantity
                });
            case ManorCommand.Train:
                return Send(new ReqManorTrain
                {
                    revision = state.revision,
                    worker = inspected
                });
            case ManorCommand.BuyPopulation:
                return Send(new ReqManorBuyPopulation
                {
                    revision = state.revision
                });
            default:
                return false;
        }
    }

    /// <summary>Show an original layer.</summary>
    /// <returns>True when mounted.</returns>
    /// <param name="page">Original screen.</param>
    private bool Show(Page page)
    {
        if (page == Page.Fatigue)
        {
            potionCount = 0;
            ChangePotions(0);
        }

        if (page == Page.Refresh)
            RefreshMode(false);

        pages[(int)page].SetActive(true);

        return true;
    }

    /// <summary>Dismiss one layer without committing edits.</summary>
    /// <param name="page">Original screen.</param>
    private void Hide(Page page)
    {
        if (page == Page.Info)
            CloseLevelHint();

        if (page == Page.Aura)
        {
            foreach (var effect in blessingEffects)
                effect.gameObject.SetActive(false);
        }

        if (page == Page.Upgrade)
        {
            foreach (var effect in growthEffects)
                effect.gameObject.SetActive(false);
        }

        pages[(int)page].SetActive(false);
        if (page == Page.Aura)
            resourceBubble.SetActive(false);
        if (page == Page.Recall)
        {
            recallWorker = 0;
            recallPoint = 0;
        }

        if (page == Page.Workers)
            selection.Clear();
    }

    /// <summary>Present a stable instance from the clicked scene slot.</summary>
    /// <param name="index">Source slot.</param>
    /// <param name="page">Original screen.</param>
    private void OpenPoint(int index, Page page)
    {
        var point = state.points.FirstOrDefault(p => p.index == index);
        if (point != null)
        {
            pointId = point.id;
            if (page == Page.Recall)
            {
                recallPoint = point.id;
                recallWorker = 0;
                labels[13].text = CommonText.Get(Excel.TEXT_MANOR_RECALL);
            }

            var row = Excel.manorResourceConfig[point.defId];
            icons[0].sprite = icons[1].sprite = Art(row.Icon);
            labels[1].text = Local(row.Name);
            labels[2].text = Local(row.Desc);
            labels[3].text = CommonText.Get(point.workers.Count > 0 ? Excel.TEXT_MANOR_ADJUST
                : Excel.TEXT_MANOR_COLLECT);
            labels[7].text = Format(Excel.TEXT_MANOR_LEVEL, row.Level);
            Show(page);
        }
    }

    /// <summary>Begin an uncommitted roster edit.</summary>
    /// <returns>Whether the target still exists.</returns>
    private bool Choose()
    {
        var point = Point();
        if (point == null)
            return false;

        selection.Clear();
        selection.AddRange(point.workers);
        if (selection.Count == 0)
        {
            var first = Sorted().FirstOrDefault(w => !Busy(w.id));
            if (first != null)
                selection.Add(first.id);
        }

        Hide(Page.Detail);
        Show(Page.Workers);
        Preview();

        return true;
    }

    /// <summary>Include only available workers in source sort order.</summary>
    /// <returns>Whether the target still exists.</returns>
    private bool Quick()
    {
        var point = Point();
        if (point == null)
            return false;

        int limit = Excel.manorResourceConfig[point.defId].MaxWorkerCount;
        var picked = Sorted().Where(w => !Busy(w.id)).Take(limit).Select(w => w.id).ToList();
        selection.Clear();
        selection.AddRange(picked);
        Preview();

        return true;
    }

    /// <summary>Reserve no inventory during selection.</summary>
    private void Preview()
    {
        var row = Excel.manorResourceConfig[Point().defId];
        labels[4].text = Format(Excel.TEXT_MANOR_LIMIT, selection.Count, row.MaxWorkerCount);
        labels[5].text = Format(Excel.TEXT_MANOR_FREE,
            state.workers.Count(w => !Busy(w.id) && !selection.Contains(w.id)));
        previewBacking.SetActive(false);
        previewRate = 0;
        labels[6].text = "";
        labels[8].text = Format(Excel.TEXT_MANOR_TOTAL, state.workers.Count);
        labels[9].text = state.workers.Where(w => selection.Contains(w.id)).Sum(w => w.power).ToString();
        for (int i = 0; i < party.Length; ++i)
        {
            party[i].enabled = i < selection.Count;
            if (party[i].enabled)
            {
                int worker = state.workers.First(w => w.id == selection[i]).defId;
                party[i].sprite = Art(Excel.manorWorkerConfig[worker].Head);
            }
        }

        Populate(false);
        if (selection.Count > 0)
            Submit(ManorCommand.Preview);
    }

    /// <summary>Check the other active queues.</summary>
    /// <returns>True for workers attached to another point.</returns>
    /// <param name="id">Stable identifier.</param>
    private bool Busy(long id)
    {
        return state.points.Any(p => p.id != pointId && p.workers.Contains(id));
    }

    /// <summary>Order selected, free and engaged workers by original power.</summary>
    /// <returns>Rows projected in presentation order.</returns>
    private IEnumerable<ManorWorkerState> Sorted()
    {
        return state.workers.OrderBy(w => selection.Contains(w.id) ? 0 : Busy(w.id) ? 2 : 1)
            .ThenByDescending(w => w.power);
    }

    /// <summary>Rebind the current roster to stable worker identities.</summary>
    /// <param name="bag">Whether to inspect the worker.</param>
    private void Populate(bool bag)
    {
        var list = bag ? vm.Roster : vm.Workers;
        list.Clear();
        foreach (var worker in Sorted())
        {
            var cfg = Excel.manorWorkerConfig[worker.defId];

            list.Add(new VMManorWorker
            {
                identity = worker.id,
                Portrait = "Assets/Data/Widgets/Common/Icons/" + Art(cfg.Head).name + ".png",
                FrameArt = "Assets/Data/Widgets/Common/Icons/" + frames[cfg.Quality].name + ".png",
                Power = worker.power.ToString(),
                Selected = !bag && selection.Contains(worker.id),
                Busy = state.points.Any(p => (bag || p.id != pointId) && p.workers.Contains(worker.id)),
                ChooseClick = button => Pick(worker.id, bag)
            });
        }
    }

    /// <summary>Inspect or toggle a worker.</summary>
    /// <returns>Whether the choice was accepted.</returns>
    /// <param name="id">Stable identifier.</param>
    /// <param name="bag">Whether to inspect the worker.</param>
    private bool Pick(long id, bool bag)
    {
        if (bag)
        {
            inspected = id;
            Inspect();

            return Show(Page.Worker);
        }

        var point = Point();
        if (point == null)
            return false;

        if (Busy(id))
        {
            var job = state.points.First(p => p.workers.Contains(id));
            recallPoint = job.id;
            recallWorker = id;
            labels[13].text = Format(Excel.TEXT_MANOR_SINGLE, Local(Excel.manorResourceConfig[job.defId].Name));

            return Show(Page.Recall);
        }

        if (!selection.Remove(id))
        {
            if (selection.Count >= Excel.manorResourceConfig[point.defId].MaxWorkerCount)
            {
                StartCoroutine(Feedback(CommonText.Get(Excel.TEXT_MANOR_WORKER_MAX)));

                return false;
            }

            selection.Add(id);
        }

        Preview();

        return true;
    }

    /// <summary>Inspect the selected owned worker.</summary>
    private void Inspect()
    {
        var worker = state.workers.First(w => w.id == inspected);
        var cfg = Excel.manorWorkerConfig[worker.defId];
        icons[2].sprite = Art(cfg.Head);
        labels[16].text = Local(cfg.Name);
        labels[17].text = Format(Excel.TEXT_MANOR_LV, worker.level);
        labels[18].text = Format(Excel.TEXT_MANOR_DEPLOY, worker.power);
        labels[19].text = Format(Excel.TEXT_MANOR_GROW, worker.talent);
        labels[20].text = Format(Excel.TEXT_MANOR_PERSON, cfg.PersonNum);
        labels[30].text = cfg.PersonNum.ToString();
        labels[31].text = Local(Excel.manorWorkerQualityConfig[cfg.Quality].Name);
        bool canTrain = worker.level < Excel.manorLevelConfig[state.level].WorkerMaxLv
            && state.trainCosts.TryGetValue(inspected, out _);
        labels[32].text = canTrain ? state.trainCosts[inspected].ToString() : CommonText.Get(Excel.TEXT_MANOR_FULL);
        labels[32].color = canTrain && Count(Excel.manorGlobalConfig[1].WokerExpItem) < state.trainCosts[inspected]
            ? Color.red : Color.white;
        labels[33].text = state.nextPowers.TryGetValue(inspected, out int power) && canTrain ? power.ToString() : "-";
        actions[13].interactable = canTrain && !state.points.Any(p => p.workers.Contains(inspected));
    }

    /// <summary>Apply the original presentation to the refreshed inventory.</summary>
    private void Refresh()
    {
        var global = Excel.manorGlobalConfig[1];
        labels[0].text = Format(Excel.TEXT_MANOR_LEVEL, state.level);
        labels[10].text = Format(Excel.TEXT_MANOR_FREE, state.workers.Count(w =>
            !state.points.Any(p => p.workers.Contains(w.id))));
        labels[11].text = Format(Excel.TEXT_MANOR_TOTAL, state.workers.Count);
        int maximum = global.FatigueThresholds.Last();
        labels[12].text = Format(Excel.TEXT_MANOR_TIRED, state.fatigue, maximum);
        fatigueBar.fillAmount = (float)state.fatigue / maximum;
        int current = global.FatigueThresholds.Count(threshold => threshold <= state.fatigue) - 1;
        for (int i = 0; i < fatigueMarkers.Length; ++i)
            fatigueMarkers[i].SetActive(current == i);

        if (recallPoint != 0 && !state.points.Any(p => p.id == recallPoint && p.endTime > 0))
            Hide(Page.Recall);

        RefreshMode(superRefresh);
        labels[15].text = labels[0].text;
        labels[21].text = state.workers.Sum(w => Excel.manorWorkerConfig[w.defId].PersonNum) + "/" + state.population;
        labels[22].text = Format(Excel.TEXT_MANOR_RECOVER_NOW, state.fatigue);
        icons[6].sprite = Art(Excel.manorItemConfig[global.FatigueItemID].SmallIcon);
        ChangePotions(0);
        icons[3].sprite = Item(global.FatigueItemID);
        icons[4].sprite = Item(global.RefreshItem);
        labels[24].text = state.refreshCost.ToString();
        icons[5].sprite = Item(Excel.manorLevelConfig[state.level].SuperCard);
        labels[25].text = "1";
        Populate(true);
        if (pages[(int)Page.Worker].activeSelf)
            Inspect();

        for (int i = 0; i < locations.Length; ++i)
        {
            var p = state.points.FirstOrDefault(point => point.index == i);
            locations[i].gameObject.SetActive(p != null);
            bool active = p != null && p.workers.Count > 0;
            recalls[i].transform.parent.gameObject.SetActive(active);
            defenderPower[i].transform.parent.gameObject.SetActive(active);
            carriers[i].gameObject.SetActive(active);
            times[i].transform.parent.gameObject.SetActive(active);
            if (p == null)
                continue;

            var def = Excel.manorResourceConfig[p.defId];
            resources[i].sprite = queueIcons[i].sprite = Art(def.Icon);
            levels[i].text = Format(Excel.TEXT_MANOR_LEVEL, def.Level);
            queueNames[i].text = CommonText.Get(Excel.TEXT_MANOR_YOURS);
            queueLevels[i].text = levels[i].text;
            if (active)
            {
                defenderPower[i].text = state.workers.Where(w => p.workers.Contains(w.id)).Sum(w => w.power).ToString();
                int worker = state.workers.First(w => w.id == p.workers[0]).defId;
                string model = Excel.manorWorkerConfig[worker].Model.Split('/')[0];
                var skeleton = models.FirstOrDefault(value => value.skeletonJSON.name == model + ".skel");
                carriers[i].gameObject.SetActive(skeleton != null);
                if (skeleton && carriers[i].skeletonDataAsset != skeleton)
                {
                    carriers[i].skeletonDataAsset = skeleton;
                    carriers[i].Initialize(true);
                    carriers[i].AnimationState.SetAnimation(0, ManorAnimationNames.forward, true);
                }
            }
        }

        int index = 0;
        foreach (var pair in state.rewards)
        {
            if (index == grants.Length)
                break;

            grants[index].transform.parent.gameObject.SetActive(true);
            grants[index].text = pair.Value.ToString();
            grantIcons[index++].sprite = Item(pair.Key);
        }

        ResizeRewards(index);
        while (index < grants.Length)
            grants[index++].transform.parent.gameObject.SetActive(false);

        Growth();
        Blessing();
    }

    /// <summary>Apply the original four-column reward list bounds with a centered pivot.</summary>
    /// <param name="count">Visible item stacks.</param>
    private void ResizeRewards(int count)
    {
        int rows = (count + 3) / 4;
        rewardGrid.constraintCount = Mathf.Clamp(count, 1, 4);
        float width = count >= 4 ? 666 : count * 148;
        float height = rows > 4 ? 650 : rows * 148;
        ((RectTransform)rewardList.transform).sizeDelta = new Vector2(width, height) * 1.5f;
        rewardViewport.raycastTarget = rows > 4;
        rewardList.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>Display the costs and changed level caps of the current offer.</summary>
    private void Growth()
    {
        var current = Excel.manorLevelConfig[state.level];
        bool available = Excel.manorLevelConfig.TryGetValue(state.level + 1, out var next);
        actions[8].interactable = available;
        for (int i = 0; i < 4; ++i)
        {
            bool coin = i == 3;
            bool visible = available && (coin || i < current.NeedItemIDs.Count);
            costs[i].transform.parent.gameObject.SetActive(visible);
            if (visible)
                Cost(i, coin ? current.NeedItem2ID : current.NeedItemIDs[i],
                    coin ? current.NeedAmount2 : current.NeedAmounts[i]);
        }

        for (int i = 0; i < 11; ++i)
        {
            bool present = i < current.ResourceTypes.Count;
            changes[i * 3].transform.parent.gameObject.SetActive(present);
            if (!present)
                continue;

            int type = current.ResourceTypes[i];
            var def = Excel.manorResourceConfig.Values.First(r => r.Type == type);
            changes[i * 3].text = Local(Excel.manorItemConfig[def.DropItemIDs[0]].Name);
            changes[i * 3 + 1].text = current.MaxLevels[i].ToString();
            int target = next?.ResourceTypes.IndexOf(type) ?? -1;
            changes[i * 3 + 2].text = target < 0 ? "-" : next.MaxLevels[target].ToString();
        }

        changes[33].text = CommonText.Get(Excel.TEXT_MANOR_POP);
        changes[34].text = current.BuyWokerLimit.ToString();
        changes[35].text = next?.BuyWokerLimit.ToString() ?? "-";
        changes[36].text = CommonText.Get(Excel.TEXT_MANOR_CAP);
        changes[37].text = current.WorkerMaxLv.ToString();
        changes[38].text = next?.WorkerMaxLv.ToString() ?? "-";
        RefreshLevelInfo();
    }

    /// <summary>Use cumulative totals and the next source row for preview only.</summary>
    private void Blessing()
    {
        int level = state.auraLevel;
        var cfg = Excel.manorAuraConfig[level];
        Excel.manorAuraConfig.TryGetValue(level + 1, out var next);
        int stage = next ? level / 31 : Mathf.Max(0, (level - 1) / 31);
        int progress = level - stage * 31;
        for (int i = 0; i < counters.Length; ++i)
        {
            counters[i].text = (stage * 5 + Mathf.Clamp(progress - i * 5, 0, 5)) + "/" + (stage * 5 + 5);
            stars[i].color = progress >= (i + 1) * 5 ? Color.white : Color.gray;
            counters[i].color = progress >= i * 5 ? Color.white : Color.gray;
        }

        var keys = Excel.manorGlobalConfig[1].AuraAttrs;
        for (int i = 0; i < keys.Count; ++i)
        {
            int key = keys[i];
            int slot = next?.AttributeIDs.IndexOf(key) ?? -1;
            int add = slot >= 0 ? next.AttributeValues[slot] : 0;
            string value = Value(key, cfg.Totals[i]);
            if (add > 0)
                value += " <color=#4fec18>(+" + Value(key, add) + ")</color>";

            attributes[i].text = value;
        }

        bool ready = next && state.level >= next.UnlockLevel;
        labels[26].text = next ? ready ? "" : Format(Excel.TEXT_MANOR_LOCK, next.UnlockLevel)
            : CommonText.Get(Excel.TEXT_MANOR_FULL);
        for (int i = 0; i < 4; ++i)
        {
            bool visible = next && i < next.NeedItemIDs.Count;
            costs[i + 4].transform.parent.gameObject.SetActive(visible);
            if (visible)
                ready &= Cost(i + 4, next.NeedItemIDs[i], next.NeedAmounts[i]);
        }

        badge.SetActive(ready);
        Bubble();
        var ids = Excel.manorGlobalConfig[1].Resources;
        for (int i = 0; i < balances.Length; ++i)
        {
            int key = i < ids.Count ? ids[i] : i == ids.Count ? 70001
                : Excel.manorGlobalConfig[1].AuraTotalResources[0];
            balances[i].transform.parent.gameObject.SetActive(key > 0);
            if (key > 0)
            {
                balances[i].text = Count(key).ToString();
                currencies[i].sprite = Item(key);
            }
        }
    }

    /// <summary>Read the committed wallet.</summary>
    /// <returns>Owned quantity.</returns>
    /// <param name="id">Stable identifier.</param>
    private long Count(int id)
    {
        return state.items.TryGetValue(id, out long value) ? value : 0;
    }

    /// <summary>Format an original absolute or percentage modifier.</summary>
    /// <returns>Source units.</returns>
    /// <param name="id">Stable identifier.</param>
    /// <param name="value">Raw display input.</param>
    private static string Value(int id, int value)
    {
        return id == 4111 || id == 4124 || id == 4120 ? (value / 100d).ToString("F2") + "%" : value.ToString();
    }

    /// <summary>Show the actual ingredient and availability.</summary>
    /// <returns>True when the stack covers this cost.</returns>
    /// <param name="slot">Display slot.</param>
    /// <param name="id">Stable identifier.</param>
    /// <param name="amount">Required stack size.</param>
    private bool Cost(int slot, int id, int amount)
    {
        long owned = Count(id);
        costs[slot].text = owned + "/" + amount;
        costs[slot].color = owned >= amount ? Color.white : Color.red;
        costIcons[slot].sprite = Item(id);

        return owned >= amount;
    }

    /// <summary>Apply source typography.</summary>
    /// <returns>Formatted translated text.</returns>
    /// <param name="id">Stable identifier.</param>
    /// <param name="values">Display arguments.</param>
    private static string Format(int id, params object[] values)
    {
        return string.Format(CommonText.Get(id), values);
    }

    /// <summary>Resolve language rows at display time.</summary>
    /// <returns>Localized value.</returns>
    /// <param name="value">Raw display input.</param>
    private static string Local(string value)
    {
        return int.TryParse(value, out int id) ? Excel.propLanguageById(id) : value;
    }

    /// <summary>Resolve a sprite imported from the source package.</summary>
    /// <returns>Original sprite.</returns>
    /// <param name="url">Source image URL.</param>
    private Sprite Art(string url)
    {
        string key = url.Substring(url.LastIndexOf('/') + 1);

        return Array.Find(artwork, sprite => sprite.name == key);
    }

    /// <summary>Use the material's actual icon.</summary>
    /// <returns>Original item image.</returns>
    /// <param name="id">Stable identifier.</param>
    private Sprite Item(int id)
    {
        return Art(Excel.manorItemConfig[id].Icon);
    }

    /// <summary>Use the remaining duration from the last observation.</summary>
    /// <returns>Readable countdown.</returns>
    /// <param name="remaining">Milliseconds to arrival.</param>
    private static string Duration(long remaining)
    {
        return TimeSpan.FromSeconds(Math.Max(0, (remaining + 999) / 1000)).ToString(@"hh\:mm\:ss");
    }

    /// <summary>Project continuous motion and button availability with no ledger mutations.</summary>
    private void Tick()
    {
        float widthScale = safeArea.rect.width / 1080;
        float scale = Mathf.Min(safeArea.rect.height / 2340, widthScale);
        if (scale > 0)
        {
            var screen = (RectTransform)transform;
            var lower = Vector2.Scale(screen.rect.size, safeArea.anchorMin);
            var upper = Vector2.Scale(screen.rect.size, Vector2.one - safeArea.anchorMax);
            for (int i = 0; i < panels.Length; ++i)
            {
                if (!pages[i].activeSelf)
                    continue;

                var panel = panels[i];
                float fit = i == (int)Page.Main ? widthScale : scale;
                panel.localScale = new Vector3(fit, fit, 1);
                if (i == (int)Page.Main)
                    panel.sizeDelta = new Vector2(1080, safeArea.rect.height / fit);

                if (i == (int)Page.Aura)
                {
                    float extra = (safeArea.rect.height / fit - panel.rect.height) * .5f;
                    float bottom = panel.rect.height + auraFooter.anchoredPosition.y + extra + lower.y / fit;
                    auraFooter.sizeDelta = new Vector2(screen.rect.width / fit, bottom);
                    auraFooter.anchoredPosition = new Vector2((upper.x - lower.x) / (2 * fit),
                        auraFooter.anchoredPosition.y);
                }

                var shade = shades[i];
                if (shade.offsetMin != -lower || shade.offsetMax != upper)
                {
                    shade.offsetMin = -lower;
                    shade.offsetMax = upper;
                }
            }
        }

        double elapsed = Time.unscaledTimeAsDouble - received;
        long now = state.now + (long)(elapsed * 1000);
        bool free = now >= state.freeAt;
        actions[5].gameObject.SetActive(!superRefresh && free);
        actions[6].gameObject.SetActive(!superRefresh && !free);
        actions[7].gameObject.SetActive(superRefresh);
        icons[4].transform.parent.gameObject.SetActive(!superRefresh && !free);
        icons[5].transform.parent.gameObject.SetActive(superRefresh);
        foreach (var point in state.points)
        {
            int i = point.index;
            if (point.id == recallPoint)
                labels[29].text = Format(Excel.TEXT_MANOR_REMAIN, Duration(point.endTime - now));

            double remaining = Math.Max(0, point.position - point.speed * elapsed);
            if (point.id == pointId && pages[(int)Page.Workers].activeSelf && previewRate > 0)
                labels[6].text = Duration((long)Math.Round(remaining * previewRate));

            float t = Mathf.Clamp01((float)(remaining / 10000));
            var a = paths[2 * i];
            var b = paths[2 * i + 1];
            var node = (RectTransform)locations[i].transform;
            node.anchoredPosition = Vector2.Lerp(a.anchoredPosition, b.anchoredPosition, t);
            node.localScale = Vector3.Lerp(a.localScale, b.localScale, t);
            if (point.workers.Count > 0)
                times[i].text = queueTimes[i].text = Duration(point.endTime - now);
        }
    }

    /// <summary>Keep transient information outside the tap target.</summary>
    /// <param name="message">Feedback to present.</param>
    /// <returns>Lifetime of the visible message.</returns>
    private IEnumerator Feedback(string message)
    {
        int generation = ++noticeGeneration;
        notice.text = message;
        notice.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(1.5f);
        if (generation == noticeGeneration)
            notice.gameObject.SetActive(false);
    }

    /// <summary>Quote a bounded selection of original fatigue potions.</summary>
    /// <param name="delta">Requested quantity adjustment.</param>
    private void ChangePotions(int delta)
    {
        var cfg = Excel.manorGlobalConfig[1];
        long count = Count(cfg.FatigueItemID);
        int max = (int)Math.Min((state.fatigue + cfg.FatigueAdd - 1) / cfg.FatigueAdd, count / cfg.FatigueCost);
        potionCount = Mathf.Clamp(potionCount + delta, 0, max);
        labels[23].text = (count - (long)potionCount * cfg.FatigueCost).ToString();
        labels[27].text = potionCount.ToString();
        labels[28].text = Format(Excel.TEXT_MANOR_RECOVER_NUM, potionCount * cfg.FatigueAdd);
        actions[16].interactable = potionCount > 0;
        actions[17].interactable = potionCount < max;
    }

    /// <summary>Send only a nonempty fatigue selection.</summary>
    private void UsePotions()
    {
        if (potionCount > 0)
            Submit(ManorCommand.Recover, potionCount);
        else
            StartCoroutine(Feedback(CommonText.Get(Excel.TEXT_MANOR_RECOVER_LACK)));
    }

    /// <summary>Require the original two-line purchase confirmation before spending.</summary>
    private void ConfirmPopulation()
    {
        var config = Excel.manorGlobalConfig[1];
        int index = state.purchased;
        if (index >= Excel.manorLevelConfig[state.level].BuyWokerLimit || index >= config.BuyCosts.Count)
            StartCoroutine(Feedback(CommonText.Get(Excel.TEXT_MANOR_BUY_WOKER_LIMIT)));
        else
        {
            string name = Local(Excel.manorItemConfig[config.BuyItemIDs[index]].Name);
            labels[34].text = Format(Excel.TEXT_MANOR_BUY, name, config.BuyCosts[index]);
            labels[35].text = Format(Excel.TEXT_MANOR_BOUGHT, index);
            Show(Page.Purchase);
        }
    }

    /// <summary>Project only the original always-visible or currently owned materials.</summary>
    private void Bubble()
    {
        var config = Excel.manorGlobalConfig[1];
        int index = 0;
        foreach (int id in config.AuraTotalResources)
        {
            long value = Count(id);
            if (value <= 0 && !config.AuraShowResources.Contains(id))
                continue;

            var item = Excel.manorItemConfig[id];
            resourceNames[index].transform.parent.gameObject.SetActive(true);
            resourceImages[index].sprite = Art(item.SmallIcon);
            resourceNames[index].text = Local(item.Name);
            resourceAmounts[index].text = value.ToString();
            index++;
        }

        bubbleBackground.sizeDelta = new Vector2(323, index * 51 + 12) * 1.5f;
        while (index < resourceNames.Length)
            resourceNames[index++].transform.parent.gameObject.SetActive(false);
    }

    /// <summary>Apply the source paid or normal tab to the refresh offer.</summary>
    /// <param name="wood">Use the wood card tab.</param>
    private void RefreshMode(bool wood)
    {
        superRefresh = wood;
        labels[14].text = CommonText.Get(wood ? Excel.TEXT_MANOR_MANOR_SUPERREFRESH
            : Excel.TEXT_MANOR_MANOR_NORMALREFRESH);
        refreshTabs[0].enabled = !wood;
        refreshTabs[1].enabled = wood;
        int id = wood ? Excel.manorLevelConfig[state.level].SuperCard : Excel.manorGlobalConfig[1].RefreshItem;
        labels[36].text = Count(id).ToString();
        icons[7].sprite = Item(id);
    }
}

/// <summary>Destination of a realm interaction.</summary>
public enum MysticPage
{
    /// <summary>Backpack.</summary>
    Backpack = 0,

    /// <summary>Battle.</summary>
    Battle = 1,

    /// <summary>BattleEnd.</summary>
    BattleEnd = 2,

    /// <summary>ConfirmSave.</summary>
    ConfirmSave = 3,

    /// <summary>Decision.</summary>
    Decision = 4,

    /// <summary>Deploy.</summary>
    Deploy = 5,

    /// <summary>Detail.</summary>
    Detail = 6,

    /// <summary>Dismiss.</summary>
    Dismiss = 7,

    /// <summary>Exhausted.</summary>
    Exhausted = 8,

    /// <summary>Exit.</summary>
    Exit = 9,

    /// <summary>Fire.</summary>
    Fire = 10,

    /// <summary>FireList.</summary>
    FireList = 11,

    /// <summary>GameplayTips.</summary>
    GameplayTips = 12,

    /// <summary>Info.</summary>
    Info = 13,

    /// <summary>Inspect.</summary>
    Inspect = 14,

    /// <summary>Main.</summary>
    Main = 15,

    /// <summary>Manor.</summary>
    Manor = 16,

    /// <summary>NextLevel.</summary>
    NextLevel = 17,

    /// <summary>Overview.</summary>
    Overview = 18,

    /// <summary>Recall.</summary>
    Recall = 19,

    /// <summary>RecordInfo.</summary>
    RecordInfo = 20,

    /// <summary>Recruit.</summary>
    Recruit = 21,

    /// <summary>SelectStage.</summary>
    SelectStage = 22,

    /// <summary>Start.</summary>
    Start = 23,

    /// <summary>Sweep.</summary>
    Sweep = 24,

    /// <summary>SweepEmptyRecord.</summary>
    SweepEmptyRecord = 25,

    /// <summary>SweepRecord.</summary>
    SweepRecord = 26,

    /// <summary>SweepResult.</summary>
    SweepResult = 27,

    /// <summary>SweepWorker.</summary>
    SweepWorker = 28,

    /// <summary>TriggerEvent.</summary>
    TriggerEvent = 29,

    /// <summary>WorkerEvent.</summary>
    WorkerEvent = 30,

    /// <summary>WorkerPreview.</summary>
    WorkerPreview = 31
}

/// <summary>Operations exposed by the authored buttons.</summary>
public enum MysticControl
{
    /// <summary>Arrived.</summary>
    Arrived = 0,

    /// <summary>BackBtn.</summary>
    BackBtn = 1,

    /// <summary>BattleBtn.</summary>
    BattleBtn = 2,

    /// <summary>Bg.</summary>
    Bg = 3,

    /// <summary>BlockBtn.</summary>
    BlockBtn = 4,

    /// <summary>CancelBtn.</summary>
    CancelBtn = 5,

    /// <summary>CheckResBtn.</summary>
    CheckResBtn = 6,

    /// <summary>ChoiceBtn.</summary>
    ChoiceBtn = 7,

    /// <summary>CloseBtn.</summary>
    CloseBtn = 8,

    /// <summary>ConfirmBtn.</summary>
    ConfirmBtn = 9,

    /// <summary>ContinueBtn.</summary>
    ContinueBtn = 10,

    /// <summary>CoverBtn.</summary>
    CoverBtn = 11,

    /// <summary>DeployBtn.</summary>
    DeployBtn = 12,

    /// <summary>DetailBtn.</summary>
    DetailBtn = 13,

    /// <summary>EndBtn.</summary>
    EndBtn = 14,

    /// <summary>EnterBtn.</summary>
    EnterBtn = 15,

    /// <summary>ExitBtn.</summary>
    ExitBtn = 16,

    /// <summary>FightBtn.</summary>
    FightBtn = 17,

    /// <summary>Finished.</summary>
    Finished = 18,

    /// <summary>FireBtn.</summary>
    FireBtn = 19,

    /// <summary>FreeBtn.</summary>
    FreeBtn = 20,

    /// <summary>Grids.</summary>
    Grids = 21,

    /// <summary>Hunt.</summary>
    Hunt = 22,

    /// <summary>JumpBtn.</summary>
    JumpBtn = 23,

    /// <summary>KnowBtn.</summary>
    KnowBtn = 24,

    /// <summary>RecordBtn.</summary>
    RecordBtn = 25,

    /// <summary>RecruitBtn.</summary>
    RecruitBtn = 26,

    /// <summary>SaveBtn.</summary>
    SaveBtn = 27,

    /// <summary>SpeedBtn.</summary>
    SpeedBtn = 28,

    /// <summary>SweepBtn.</summary>
    SweepBtn = 29,

    /// <summary>TipsBtn.</summary>
    TipsBtn = 30,

    /// <summary>WorkerTipsBtn.</summary>
    WorkerTipsBtn = 31
}

/// <summary>A widget action bound to its displayed revision.</summary>
public sealed class ReqManorExplore : UIRequestEvent
{
    /// <summary>Confirmed permanent worker identity.</summary>
    public long workerId
    { get; set; }

    /// <summary>Observed assignment revision for a confirmed recall.</summary>
    public long manorRevision
    { get; set; }

    /// <summary>Confirmed ordered team slots.</summary>
    public int[][] teams
    { get; set; }

    /// <summary>Source page.</summary>
    public MysticPage page
    { get; set; }

    /// <summary>Original component name.</summary>
    public MysticControl control
    { get; set; }

    /// <summary>Zero based selection.</summary>
    public int index
    { get; set; }

    /// <summary>Observed realm revision.</summary>
    public long revision
    { get; set; }
}
