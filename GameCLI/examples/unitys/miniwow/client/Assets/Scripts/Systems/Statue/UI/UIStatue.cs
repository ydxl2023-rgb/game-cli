using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Source StatueCommand order.</summary>
public enum StatueCommand
{
    /// <summary>Close action.</summary>
    Close,

    /// <summary>Equip action.</summary>
    Equip,

    /// <summary>Strengthen action.</summary>
    Strengthen,

    /// <summary>Promote action.</summary>
    Promote,

    /// <summary>Decompose action.</summary>
    Decompose
}

/// <summary>Identities from the displayed offer.</summary>
public sealed class ReqStatue : UIRequestEvent
{
    /// <summary>Operation to commit.</summary>
    public StatueCommand command
    { get; set; }

    /// <summary>Displayed revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Source slot, zero for quick upgrade.</summary>
    public int part
    { get; set; }

    /// <summary>Stable selection.</summary>
    public long id
    { get; set; }

    /// <summary>Recycling batch.</summary>
    public List<long> ids
    { get; set; }
}

/// <summary>Display the current village inventory in the original Lord components.</summary>
[Config("Assets/Data/Widgets/Statue/UIStatue.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIStatue : UIWidget<VMStatue>
{
    /// <summary>Source Page order.</summary>
    private enum Page
    {
        /// <summary>Mansion action.</summary>
        Mansion,

        /// <summary>Lord action.</summary>
        Lord,

        /// <summary>Change action.</summary>
        Change,

        /// <summary>Detail action.</summary>
        Detail,

        /// <summary>Overview action.</summary>
        Overview,

        /// <summary>Salvage action.</summary>
        Salvage
    }

    /// <summary>Source Tab order.</summary>
    private enum Tab
    {
        /// <summary>Inventory action.</summary>
        Inventory,

        /// <summary>Strengthen action.</summary>
        Strengthen,

        /// <summary>Promote action.</summary>
        Promote
    }

    /// <summary>Original safe area.</summary>
    [SerializeField]
    private RectTransform safeArea;

    /// <summary>Uniformly fitted content inside the physical safe area.</summary>
    [SerializeField]
    private RectTransform layout;

    /// <summary>Stretchable framing of the two growth pages.</summary>
    [SerializeField]
    private RectTransform[] growthPanels;

    /// <summary>Optional rolled attribute sections on change and detail pages.</summary>
    [SerializeField]
    private GameObject[] detailBonus;

    /// <summary>Original item tip surface borrowed by the reward popup.</summary>
    [SerializeField]
    private RectTransform detailLayer;

    /// <summary>Material item bubble from the chapter reward preview.</summary>
    [SerializeField]
    private RectTransform itemTip;

    /// <summary>Pointer aligned to the actual reward card.</summary>
    [SerializeField]
    private RectTransform itemArrow;

    /// <summary>Original quality title, outline and tier controller colors.</summary>
    [SerializeField]
    private Color[] qualityColors;

    /// <summary>Card backgrounds.</summary>
    [SerializeField]
    private RectTransform[] pairSheets;

    /// <summary>Actions below the final visible row.</summary>
    [SerializeField]
    private RectTransform[] pairActions;

    /// <summary>Attribute titles.</summary>
    [SerializeField]
    private Text[] pairNames;

    /// <summary>Base and rolled amounts.</summary>
    [SerializeField]
    private Text[] pairValues;

    /// <summary>Original improvement icons.</summary>
    [SerializeField]
    private GameObject[] pairUp;

    /// <summary>Original reduction icons.</summary>
    [SerializeField]
    private GameObject[] pairDown;

    /// <summary>Original backdrops.</summary>
    [SerializeField]
    private RectTransform[] backdrops;

    /// <summary>Static backdrops for the three modal pages.</summary>
    [SerializeField]
    private GrowthPopupBackdrop[] captures;

    /// <summary>Original headers.</summary>
    [SerializeField]
    private RectTransform[] headers;

    /// <summary>Original footer pictures extending below the inset controls.</summary>
    [SerializeField]
    private RectTransform[] footers;

    /// <summary>Original bodies.</summary>
    [SerializeField]
    private RectTransform[] bodies;

    /// <summary>Original middle.</summary>
    [SerializeField]
    private RectTransform[] middle;

    /// <summary>Original backgrounds.</summary>
    [SerializeField]
    private RectTransform[] backgrounds;

    /// <summary>Original pages.</summary>
    [SerializeField]
    private GameObject[] pages;

    /// <summary>Original tabs.</summary>
    [SerializeField]
    private GameObject[] tabs;

    /// <summary>Original tab highlights.</summary>
    [SerializeField]
    private GameObject[] tabHighlights;

    /// <summary>Original tab badges.</summary>
    [SerializeField]
    private GameObject[] tabBadges;

    /// <summary>Original equipped.</summary>
    [SerializeField]
    private GameObject[] equipped;

    /// <summary>Original chosen.</summary>
    [SerializeField]
    private GameObject[] chosen;

    /// <summary>Original ready.</summary>
    [SerializeField]
    private GameObject[] ready;

    /// <summary>Original arrows.</summary>
    [SerializeField]
    private GameObject[] arrows;

    /// <summary>Original available.</summary>
    [SerializeField]
    private GameObject[] available;

    /// <summary>Original active dots.</summary>
    [SerializeField]
    private GameObject[] activeDots;

    /// <summary>Original comparison.</summary>
    [SerializeField]
    private GameObject[] comparison;

    /// <summary>Both lock layers of the second mansion shortcut.</summary>
    [SerializeField]
    private GameObject[] relicLocks;

    /// <summary>Collection upgrades and draw availability.</summary>
    [SerializeField]
    private GameObject relicBadge;

    /// <summary>Original mansion badge.</summary>
    [SerializeField]
    private GameObject mansionBadge;

    /// <summary>Original icons.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Original borders.</summary>
    [SerializeField]
    private Image[] borders;

    /// <summary>Original costs.</summary>
    [SerializeField]
    private Image[] costs;

    /// <summary>Original tiers.</summary>
    [SerializeField]
    private Text[] tiers;

    /// <summary>Original levels.</summary>
    [SerializeField]
    private Text[] levels;

    /// <summary>Original names.</summary>
    [SerializeField]
    private Text[] names;

    /// <summary>Original current.</summary>
    [SerializeField]
    private Text[] current;

    /// <summary>Original next.</summary>
    [SerializeField]
    private Text[] next;

    /// <summary>Original ratios.</summary>
    [SerializeField]
    private Text[] ratios;

    /// <summary>Original values.</summary>
    [SerializeField]
    private Text[] values;

    /// <summary>Original extra.</summary>
    [SerializeField]
    private Text[] extra;

    /// <summary>Original summary.</summary>
    [SerializeField]
    private Text[] summary;

    /// <summary>Original parts.</summary>
    [SerializeField]
    private Button[] parts;

    /// <summary>Original choices.</summary>
    [SerializeField]
    private Button[] choices;

    /// <summary>Original lists.</summary>
    [SerializeField]
    private ScrollRect[] lists;

    /// <summary>Original filters.</summary>
    [SerializeField]
    private Dropdown[] filters;

    /// <summary>Original notice.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Original effects.</summary>
    [SerializeField]
    private BuildingUpgradeEffect[] effects;

    /// <summary>Original frames.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Original seals.</summary>
    [SerializeField]
    private Sprite[] seals;

    /// <summary>Original resources.</summary>
    [SerializeField]
    private Sprite[] resources;

    /// <summary>Original icon paths.</summary>
    [SerializeField]
    private string[] iconPaths;

    /// <summary>Original decompose.</summary>
    [SerializeField]
    private Button decompose;

    /// <summary>Original flying.</summary>
    [SerializeField]
    private Image flying;

    /// <summary>Village queried for display only.</summary>
    private HomeVillageEntity village;

    /// <summary>Detached inventory.</summary>
    private TotemInstance[] inventory;

    /// <summary>Visible slot configurations.</summary>
    private readonly Config.StatuePart[] slots = new Config.StatuePart[5];

    /// <summary>Equipped instances.</summary>
    private readonly TotemInstance[] worn = new TotemInstance[5];

    /// <summary>Selected seal identities.</summary>
    private readonly HashSet<long> selected = new HashSet<long>();

    /// <summary>Displayed revision.</summary>
    private long revision;

    /// <summary>Transient committed level changes.</summary>
    [SerializeField]
    private Text feedback;

    /// <summary>Original optional promotion preview.</summary>
    [SerializeField]
    private RectTransform additional;

    /// <summary>Expiry of the last successful response.</summary>
    private float feedbackUntil;

    /// <summary>Displayed slot index.</summary>
    private int slot;

    /// <summary>Replacement candidate.</summary>
    private long candidate;

    /// <summary>Delayed decomposition.</summary>
    private Coroutine recycling;

    /// <summary>Source optional attribute heading decoration.</summary>
    [SerializeField]
    private GameObject[] bonusLabels;

    /// <summary>Source fixed attribute heading.</summary>
    [SerializeField]
    private RectTransform growthCaption;

    /// <summary>Source blank.</summary>
    [SerializeField]
    private Text blank;

    /// <summary>Source halo.</summary>
    [SerializeField]
    private GameObject halo;

    /// <summary>Source titles.</summary>
    [SerializeField]
    private RectTransform[] titles;

    /// <summary>Source empty message.</summary>
    [SerializeField]
    private RectTransform emptyMessage;

    /// <summary>AttributeCom labels for the two growth pages.</summary>
    [SerializeField]
    private Text[] growthNames;

    /// <summary>Current values shared by the two growth pages.</summary>
    [SerializeField]
    private Text[] growthBefore;

    /// <summary>Projected values shared by the two growth pages.</summary>
    [SerializeField]
    private Text[] growthAfter;

    /// <summary>Original arrow sprites for available changes.</summary>
    [SerializeField]
    private GameObject[] growthArrows;

    /// <summary>Source quality headers.</summary>
    [SerializeField]
    private Image[] qualityHeaders;

    /// <summary>Source quality art.</summary>
    [SerializeField]
    private Sprite[] qualityArt;

    /// <summary>Source sweeps.</summary>
    [SerializeField]
    private BuildingUpgradeEffect[] sweeps;

    /// <summary>Local preview flight.</summary>
    private Coroutine flight;

    /// <summary>Active component.</summary>
    private Tab tab;

    /// <summary>Cancel outstanding presentation and delayed recycling.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        RestoreRewardDetails();
        village = null;
        foreach (var filter in filters)
            filter.onValueChanged.RemoveAllListeners();

        foreach (var button in parts.Concat(choices))
            button.onClick.RemoveAllListeners();

        base.Deactive();
    }

    /// <summary>Begin with the mansion shortcuts.</summary>
    /// <param name="profile">Owner of the current inventory.</param>
    public void Enter(HomeVillageEntity profile)
    {
        village = profile;
        Snapshot();
        RefreshRelicEntry();
        Show(Page.Mansion);
        Fit();
    }

    /// <summary>Refresh on entry and after returning from the collection.</summary>
    public void RefreshRelicEntry()
    {
        bool unlocked = village.relicOpen;
        foreach (var layer in relicLocks)
            layer.SetActive(!unlocked);

        relicBadge.SetActive(unlocked && village.HasRelicReminder());
    }

    /// <summary>Project each committed response exactly once.</summary>
    /// <param name="profile">Current profile.</param>
    /// <param name="request">Original request.</param>
    /// <param name="ok">Whether it committed.</param>
    public void Respond(HomeVillageEntity profile, ReqStatue request, bool ok)
    {
        var previous = slots.Select(row => row.Lv).ToArray();
        village = profile;
        Snapshot();
        RefreshBag();
        Show(Page.Change, false);
        if (request.command == StatueCommand.Decompose)
        {
            effects[12].gameObject.SetActive(false);
            filters[1].interactable = filters[2].interactable = true;
            ResetFilters();
            FilterSalvage();
        }
        else if (tab != Tab.Inventory)
            Choose(slot);

        if (!ok)
            notice.Show(Excel.TEXT_STATUE_FAILED);
        else if (request.command == StatueCommand.Equip)
            effects[request.part + 4].Play();
        else if (request.command == StatueCommand.Strengthen)
        {
            effects[10].Play();
            var changes = Enumerable.Range(0, slots.Length).Where(i => previous[i] < slots[i].Lv)
                .Select(i => Title(Definition(worn[i]).Name) + "  "
                    + Format(Excel.TEXT_STATUE_LEVEL_UP, previous[i], slots[i].Lv)).ToArray();
            Feedback(changes);
        }
        else if (request.command == StatueCommand.Promote)
        {
            effects[11].Play();
            var seal = Definition(worn[slot]);
            for (int i = 0; i < seal.AttributeIDs.Count; i++)
                sweeps[i].Play();

            for (int i = 0; i < seal.AddNum; i++)
                sweeps[2 + worn[slot].attrList.Count - i].Play();
        }
    }

    /// <summary>Show the returned material's information over the current reward popup.</summary>
    /// <param name="popup">Live common reward presentation.</param>
    /// <param name="itemId">Committed material.</param>
    /// <param name="button">Actual clicked item.</param>
    /// <returns>Whether the information opened.</returns>
    public bool InspectReward(Transform popup, int itemId, Button button)
    {
        if (!vm || !popup || !button || !button.isActiveAndEnabled || !pages[(int)Page.Salvage].activeSelf
            || !Excel.taskRewardDisplayConfig.TryGetValue(itemId, out var item))
            return false;

        detailLayer.SetParent(popup, false);
        detailLayer.anchorMin = safeArea.anchorMin;
        detailLayer.anchorMax = safeArea.anchorMax;
        vm.PreviewName = CommonText.Get(item.NameTextID);
        vm.PreviewDescription = CommonText.Get(item.DescriptionTextID);
        vm.PreviewOwned = Format(Excel.TEXT_EXPLORE_ITEM_OWNED, ExploreNumberText.Format(village.Count(itemId)));
        vm.PreviewIcon = item.IconPath;
        vm.PreviewFrame = item.QualityFramePath;
        vm.PreviewVisible = true;
        UIChapterTask.PlacePreview(button, itemTip, itemArrow);

        return true;
    }

    /// <summary>Return the shared input surface before closing either parent.</summary>
    public void RestoreRewardDetails()
    {
        if (!detailLayer || detailLayer.parent == safeArea)
            return;

        if (vm)
            vm.PreviewVisible = false;

        detailLayer.SetParent(safeArea, false);
        detailLayer.anchorMin = Vector2.zero;
        detailLayer.anchorMax = Vector2.one;
    }

    /// <summary>Attach the original controls after Metadata is ready.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.PreviewClose = button =>
        {
            RestoreRewardDetails();

            return true;
        };

        vm.Bags = new VList<VMStatueItem>();
        vm.SalvageItems = new VList<VMStatueItem>();
        vm.DismissClick = vm.BackClick = Send<ReqStatue>;
        vm.EnterClick = button => OpenLord();
        vm.RelicClick = button => OpenRelic();
        vm.SealsClick = button => ChangeTab(Tab.Inventory);
        vm.EnhanceClick = button => ChangeTab(Tab.Strengthen);
        vm.UpgradeClick = button => ChangeTab(Tab.Promote);
        vm.OverviewClick = button => Show(Page.Overview);
        vm.BreakdownClick = vm.RecycleClick = button => OpenSalvage();
        vm.DismissCompareClick = button => Show(Page.Change, false);
        vm.DismissDetailClick = button => Show(Page.Detail, false);
        vm.ImproveClick = vm.JumpClick = button => Jump();
        vm.CloseSummaryClick = button => Show(Page.Overview, false);
        vm.SwapClick = button => Request(StatueCommand.Equip, slot + 1, candidate);
        vm.RefineClick = button => Strengthen(false);
        vm.FastClick = button => Strengthen(true);
        vm.PromoteClick = button => Promote();
        vm.LeaveClick = button => LeaveSalvage();
        vm.AutoClick = button => SelectAll();
        vm.SalvageClick = button => Salvage();
        filters[0].onValueChanged.AddListener(value => RefreshBag());
        filters[1].onValueChanged.AddListener(value => FilterSalvage());
        filters[2].onValueChanged.AddListener(value => FilterSalvage());
        for (int i = 0; i < parts.Length; i++)
        {
            int index = i;
            parts[i].onClick.AddListener(() => Detail(index));
            choices[i].onClick.AddListener(() => Choose(index));
            choices[i + 5].onClick.AddListener(() => Choose(index));
        }

        return true;
    }

    /// <summary>Read a generated title.</summary>
    /// <param name="key">Language reference.</param>
    /// <returns>Localized name.</returns>
    internal static string Title(string key)
    {
        return int.TryParse(key, out int id) ? Excel.propLanguageById(id) : key;
    }

    /// <summary>Resolve a trade attribute.</summary>
    /// <param name="id">Attribute key.</param>
    /// <returns>Localized title.</returns>
    internal static string AttributeName(int id)
    {
        return Title(Excel.statueAttributeConfig[id].Name);
    }

    /// <summary>Apply the source attribute color to the saved quality of each roll.</summary>
    /// <param name="affix">Persisted attribute and quality.</param>
    /// <returns>Original rich value next to the trade-specific title.</returns>
    internal static string AffixValue(StatueAffix affix)
    {
        string color = affix.quality switch
        {
            1 => "#206100",
            2 => "#004a79",
            3 => "#a506bd",
            4 => "#c04800",
            _ => "#27130c"
        };

        return "<color=" + color + ">" + affix.value + "</color>";
    }

    /// <summary>Compare a candidate attribute only to the previous instance's matching definition.</summary>
    /// <param name="roll">Candidate affix.</param>
    /// <param name="previous">Equipped instance if present.</param>
    /// <returns>Rich-text direction or no symbol for an unmatched or equal value.</returns>
    internal static string AffixArrow(StatueAffix roll, TotemInstance previous)
    {
        var old = previous?.attrList?.FirstOrDefault(row => row.defId == roll.defId);
        if (old == null || old.value == roll.value)
            return "";

        return roll.value > old.value ? " <color=#206100>↑</color>" : " <color=#b00000>↓</color>";
    }

    /// <summary>Show all changed parts in one nonblocking strip above the growth rows.</summary>
    /// <param name="lines">Committed changes.</param>
    private void Feedback(params string[] lines)
    {
        feedback.text = string.Join("\n", lines);
        var strip = (RectTransform)feedback.transform.parent;
        strip.sizeDelta = new Vector2(1080, 40 + lines.Length * 62);
        strip.anchoredPosition = Vector2.down * (strip.sizeDelta.y * .5f + 36);
        strip.gameObject.SetActive(true);
        feedbackUntil = Time.unscaledTime + 2;
    }

    /// <summary>Respond to safe area changes.</summary>
    private void LateUpdate()
    {
        if (feedback.transform.parent.gameObject.activeSelf && Time.unscaledTime >= feedbackUntil)
            feedback.transform.parent.gameObject.SetActive(false);

        Fit();
    }

    /// <summary>Keep full-width art and resize the center between the fixed regions.</summary>
    private void Fit()
    {
        var area = new Rect(safeArea.anchorMin, safeArea.anchorMax - safeArea.anchorMin);
        if (area.height <= 0 || area.width <= 0 || safeArea.rect.height <= 0)
            return;

        float scale = Mathf.Min(safeArea.rect.width / 1080, safeArea.rect.height / 1760);
        if (scale <= 0)
            return;

        // Reserve a minimum usable height before the 720-wide source stage is reduced uniformly.
        float height = safeArea.rect.height / scale;
        var bounds = safeArea.rect.size / scale;
        if (layout.sizeDelta != bounds)
            layout.sizeDelta = bounds;

        layout.localScale = new Vector3(scale, scale, 1);
        float delta = height - 2340;
        float compression = Mathf.Clamp01(-delta / 580);
        float shift = -159 * compression;
        float bottom = delta + 114 * compression;
        foreach (var header in headers)
            header.anchoredPosition = Vector2.up * -shift;

        for (int i = 0; i < bodies.Length; i++)
        {
            bool lord = i > 0 && i < bodies.Length - 1;
            bodies[i].anchoredPosition = Vector2.down * (lord ? bottom : delta);
        }

        float inset = area.yMin / area.height * height;
        foreach (var footer in footers)
            footer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 322.5f + inset);

        foreach (var title in titles)
            title.anchoredPosition = Vector2.down * (69 * compression);

        float gap = bottom - shift;
        float salvageGap = delta - shift;
        emptyMessage.anchoredPosition = new Vector2(540, -1530 - gap / 2);
        ((RectTransform)lists[0].transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 714 + gap / .85f);
        var salvage = (RectTransform)lists[1].transform;
        salvage.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, (948 + salvageGap) / .6f);
        for (int i = 0; i < backgrounds.Length; i++)
        {
            float original = i switch { 0 => 690, 1 => 483, 2 => 813, _ => 652 };
            float change = i < 2 ? gap : salvageGap;
            backgrounds[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, original * 1.5f + change);
        }

        FitGrowth(compression, gap);

        for (int i = 0; i < backdrops.Length; i++)
        {
            if (i >= (int)Page.Change && i <= (int)Page.Overview)
                continue;

            var image = backdrops[i];
            image.anchorMin = new Vector2(-area.xMin / area.width, -area.yMin / area.height);
            image.anchorMax = new Vector2((1 - area.xMin) / area.width, (1 - area.yMin) / area.height);
        }
    }

    /// <summary>Reserve space for every growth row above the fixed cost and button group.</summary>
    /// <param name="compression">Fraction of the available short-screen adjustment.</param>
    /// <param name="gap">Change of height between the original top and bottom panels.</param>
    private void FitGrowth(float compression, float gap)
    {
        foreach (var center in middle)
            center.anchoredPosition = Vector2.up * (204 * compression);

        for (int i = 0; i < growthPanels.Length; i++)
        {
            float original = (i % 3) switch { 0 => 929, 1 => 639, _ => 628 };
            growthPanels[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, original * 1.5f + gap);
        }

        bool split = additional.gameObject.activeSelf && gap < 50;
        growthCaption.anchoredPosition = split ? Vector2.left * 215 : Vector2.zero;
        foreach (var decoration in bonusLabels)
            decoration.SetActive(!split);

        float rowTop = Mathf.Lerp(650, 635, compression);
        float rowHeight = Mathf.Lerp(53, 33, compression);
        values[0].rectTransform.anchoredPosition = new Vector2(540, -(rowTop + 90) * 1.5f);
        values[1].rectTransform.anchoredPosition = new Vector2(split ? 325 : 540, -1042);
        values[1].rectTransform.sizeDelta = new Vector2(split ? 510 : 915, 170);
        for (int i = 0; i < 3; i++)
        {
            var row = (RectTransform)growthNames[i].transform.parent;
            row.anchoredPosition = Vector2.down * ((i + .5f) * rowHeight * 1.5f);
            row.localScale = Vector3.one * Mathf.Lerp(1, .87f, compression);
            growthNames[3 + i].transform.parent.localScale = Vector3.one * (split ? .57f : .85f);
        }

        additional.anchoredPosition = split ? new Vector2(242, 252) : Vector2.zero;
        extra[0].rectTransform.sizeDelta = new Vector2(split ? 373 : 915, 159);
        extra[0].rectTransform.anchoredPosition = new Vector2(540, -1289);
    }

    /// <summary>Toggle a page layer.</summary>
    /// <param name="page">Target page.</param>
    /// <param name="visible">Desired state.</param>
    /// <returns>Whether the action was handled.</returns>
    private bool Show(Page page, bool visible = true)
    {
        notice.gameObject.SetActive(false);
        pages[(int)page].SetActive(visible);
        int index = (int)page - (int)Page.Change;
        if (visible && index >= 0 && index < captures.Length && !captures[index].IsReady())
            captures[index].Capture(null);

        return true;
    }

    /// <summary>Project the current revision and overview.</summary>
    private void Snapshot()
    {
        revision = village.statueRevision;
        inventory = village.ReadTotems();
        for (int i = 0; i < 5; i++)
        {
            slots[i] = Excel.statuePartConfig[village.StatuePartId(i + 1)];
            worn[i] = inventory.FirstOrDefault(item => item.inStatue && Definition(item).Part == i + 1);
            equipped[i].SetActive(worn[i] != null);
            parts[i].image.raycastTarget = worn[i] != null;
            parts[i].interactable = worn[i] != null;
            effects[i].gameObject.SetActive(worn[i] != null);
            if (worn[i] != null)
                Display(i, Definition(worn[i]), slots[i].Lv);
        }

        tabBadges[0].SetActive(inventory.Any(item => !item.inStatue && Better(Definition(item))));
        tabBadges[1].SetActive(Enumerable.Range(1, 5).Any(part => village.CanStrengthenStatue(part)));
        tabBadges[2].SetActive(worn.Any(item => item != null && village.CanPromoteTotem(item.id)));
        mansionBadge.SetActive(tabBadges.Any(dot => dot.activeSelf));
        for (int i = 0; i < summary.Length; i++)
        {
            var attributes = village.ReadStatueAttributes(i == 1);
            summary[i].text = string.Join("\n", attributes.OrderBy(row => row.Key)
                .Select(row => AttributeName(row.Key) + "  <color=#206100>" + row.Value + "</color>"));
        }
    }

    /// <summary>Keep the locked shortcut clickable for its original unlock hint.</summary>
    /// <returns>Whether the request was handled.</returns>
    private bool OpenRelic()
    {
        RefreshRelicEntry();
        if (village.relicOpen)
            return Send(new ReqRelicOpen());

        notice.Show(Excel.TEXT_RELIC_LOCKED);

        return true;
    }

    /// <summary>Enter the Lord page from the mansion.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool OpenLord()
    {
        Show(Page.Mansion, false);
        Show(Page.Lord);
        ChangeTab(Tab.Inventory);

        return true;
    }

    /// <summary>Stop outgoing effects and reset the selected tab.</summary>
    /// <param name="value">Source component.</param>
    /// <returns>Whether the action was handled.</returns>
    private bool ChangeTab(Tab value)
    {
        tab = value;
        halo.SetActive(value != Tab.Inventory);
        blank.gameObject.SetActive(false);
        notice.gameObject.SetActive(false);
        feedback.transform.parent.gameObject.SetActive(false);
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].SetActive(i == (int)value);
            tabHighlights[i].SetActive(i == (int)value);
        }

        for (int i = 5; i < 12; i++)
            effects[i].gameObject.SetActive(false);

        if (value == Tab.Inventory)
        {
            filters[0].SetValueWithoutNotify(0);
            RefreshBag();
        }
        else
            Choose(Array.FindIndex(worn, item => item != null));

        return true;
    }

    /// <summary>Resolve the displayed definition.</summary>
    /// <param name="item">Owned instance.</param>
    /// <returns>Original definition.</returns>
    private static Config.Totem Definition(TotemInstance item)
    {
        return Excel.totemConfig[item.defId];
    }

    /// <summary>Format a dynamic phrase.</summary>
    /// <param name="key">Generated alias.</param>
    /// <param name="args">Display values.</param>
    /// <returns>Display text.</returns>
    private static string Format(int key, params object[] args)
    {
        return string.Format(CommonText.Get(key), args);
    }

    /// <summary>Display an acquired attribute with the original quality tint.</summary>
    /// <param name="affix">Saved attribute roll.</param>
    /// <returns>Localized label with its colored value.</returns>
    private static string AffixLine(StatueAffix affix)
    {
        return AttributeName(affix.defId) + "  " + AffixValue(affix);
    }

    /// <summary>Populate a fixed seal card.</summary>
    /// <param name="index">Authored card ordinal.</param>
    /// <param name="seal">Definition.</param>
    /// <param name="level">Slot level or negative for inventory.</param>
    private void Display(int index, Config.Totem seal, int level)
    {
        icons[index].sprite = seals[Array.IndexOf(iconPaths, seal.IconPath)];
        if (index >= 5)
            borders[index].sprite = frames[seal.Quality / 2];
        tiers[index].text = Format(Excel.TEXT_STATUE_TIER, seal.Tier);
        levels[index].text = level >= 0 ? Format(Excel.TEXT_STATUE_LEVEL, level) : string.Empty;
    }

    /// <summary>Compare tier then quality against the worn slot.</summary>
    /// <param name="seal">Candidate.</param>
    /// <returns>Whether to show the inventory badge.</returns>
    private bool Better(Config.Totem seal)
    {
        var item = worn[seal.Part - 1];
        if (item == null)
            return true;

        var old = Definition(item);

        return seal.Tier > old.Tier || seal.Tier == old.Tier && seal.Quality > old.Quality;
    }

    /// <summary>Bind the exact filtered acquisition list with stable instance identities.</summary>
    private void RefreshBag()
    {
        var list = vm.Bags;
        list.Clear();
        lists[0].StopMovement();
        lists[0].content.anchoredPosition = Vector2.zero;
        int kind = filters[0].value;
        foreach (var item in HomeVillageEntity.StatueBag(inventory, kind))
            list.Add(Row(item, false, list.Count));

        vm.Empty = list.Count == 0;
    }

    /// <summary>Use the metadata template of the mounted inventory list.</summary>
    /// <param name="item">Stable instance.</param>
    /// <param name="salvage">Recycling selection mode.</param>
    /// <param name="index">Current filtered ordinal.</param>
    /// <returns>New row view model.</returns>
    private VMStatueItem Row(TotemInstance item, bool salvage, int index)
    {
        var seal = Definition(item);

        return new VMStatueItem
        {
            instanceId = item.id,
            target = salvage ? "" : "Lord/LordMainPage/StatueMainCom/StatueEquipAndRuneCom/Bags/" + index,
            SealIcon = seal.IconPath,
            SealBorder = "Assets/Data/Widgets/Common/Icons/" + frames[seal.Quality / 2].name + ".png",
            Tier = Format(Excel.TEXT_STATUE_TIER, seal.Tier),
            Badge = !salvage && Better(seal),
            Selected = false,
            ChooseClick = button =>
            {
                if (salvage)
                    Toggle(item, button.transform.position);
                else
                    Compare(item);

                return true;
            }
        };
    }

    /// <summary>Open comparison for a real inventory choice.</summary>
    /// <param name="item">Stable candidate instance.</param>
    private void Compare(TotemInstance item)
    {
        slot = Definition(item).Part - 1;
        candidate = item.id;
        comparison[0].SetActive(worn[slot] != null);
        comparison[1].SetActive(worn[slot] != null);
        ArrangeComparison(item);
        if (worn[slot] != null)
            Describe(0, worn[slot]);

        Describe(1, item);
        Show(Page.Change);
    }

    /// <summary>Place one or both cards with enough space for the larger set of rolled attributes.</summary>
    /// <param name="candidateItem">Current bag selection.</param>
    private void ArrangeComparison(TotemInstance candidateItem)
    {
        var previous = worn[slot];
        int rolls = Math.Max(previous?.attrList.Count ?? 0, candidateItem.attrList.Count);
        float bonusTop = previous == null ? 343 : 442;
        float height = bonusTop + (rolls == 0 ? 0 : 58 + rolls * 33) + 122;
        for (int i = 0; i < 2; i++)
        {
            float x = previous == null ? 186.5f : i == 0 ? 10 : 363;
            var panel = (RectTransform)pairSheets[i].parent;
            panel.anchoredPosition = new Vector2(x, (height - 1560) / 2) * 1.5f;
            pairSheets[i].sizeDelta = new Vector2(347, height) * 1.5f;
            pairActions[i].anchoredPosition = new Vector2(16, 110 - height) * 1.5f;
            var bonus = (RectTransform)detailBonus[i].transform;
            bonus.anchoredPosition = new Vector2(16, -bonusTop) * 1.5f;
        }
    }

    /// <summary>Supply the original small cell hierarchy with base, strengthened and rolled values.</summary>
    /// <param name="index">Zero for equipped, one for the candidate.</param>
    /// <param name="item">Actual displayed item.</param>
    private void CompareRows(int index, TotemInstance item)
    {
        var seal = Definition(item);
        var part = slots[slot];
        var other = index == 1 ? worn[slot] : null;
        var previous = other == null ? null : Definition(other);
        for (int i = 0; i < 9; i++)
        {
            int cell = index * 9 + i;
            int position = i % 3;
            bool visible = i < 3 ? position < seal.AttributeIDs.Count
                : i < 6 ? index == 0 && position < part.AttributeIDs.Count : position < item.attrList.Count;
            pairNames[cell].transform.parent.gameObject.SetActive(visible);
            if (!visible)
                continue;

            int direction = 0;
            if (i < 3)
            {
                int id = seal.AttributeIDs[i];
                int value = seal.AttributeValues[i];
                pairNames[cell].text = AttributeName(id);
                pairValues[cell].text = value.ToString();
                int pos = previous == null ? -1 : previous.AttributeIDs.IndexOf(id);
                if (pos >= 0)
                    direction = value.CompareTo(previous.AttributeValues[pos]);
            }
            else if (i < 6)
            {
                pairNames[cell].text = Format(Excel.TEXT_STATUE_STAT, AttributeName(part.AttributeIDs[position]));
                pairValues[cell].text = part.AttributeValues[position].ToString();
            }
            else
            {
                var roll = item.attrList[position];
                pairNames[cell].text = AttributeName(roll.defId);
                pairValues[cell].text = AffixValue(roll) + AffixArrow(roll, other);
            }

            pairUp[cell].SetActive(direction > 0);
            pairDown[cell].SetActive(direction < 0);
        }
    }

    /// <summary>Inspect an equipped slot.</summary>
    /// <param name="index">Equipped ordinal.</param>
    private void Detail(int index)
    {
        slot = index;
        Describe(2, worn[index]);
        Show(Page.Detail);
    }

    /// <summary>Populate fixed, strengthened and rolled attributes from the displayed data.</summary>
    /// <param name="index">Current, candidate or detail.</param>
    /// <param name="item">Selected instance.</param>
    private void Describe(int index, TotemInstance item)
    {
        var seal = Definition(item);
        var part = slots[slot];
        Display(17 + index, seal, index == 1 ? -1 : part.Lv);
        names[2 + index].text = Title(seal.Name);
        int quality = seal.Quality / 2;
        qualityHeaders[index].sprite = qualityArt[quality];
        names[2 + index].color = qualityColors[quality * 3];
        names[2 + index].GetComponent<Outline>().effectColor = qualityColors[quality * 3 + 1];
        detailBonus[index].SetActive(item.attrList.Count > 0);
        if (index < 2)
        {
            tiers[17 + index].color = qualityColors[quality * 3 + 2];
            CompareRows(index, item);

            return;
        }

        var lines = new List<string>();
        for (int i = 0; i < seal.AttributeIDs.Count; i++)
            lines.Add(AttributeName(seal.AttributeIDs[i]) + "  " + seal.AttributeValues[i]);

        for (int i = 0; i < part.AttributeIDs.Count; i++)
        {
            string text = Format(Excel.TEXT_STATUE_STAT, AttributeName(part.AttributeIDs[i]));
            lines.Add("<color=#206100>" + text + "  " + part.AttributeValues[i] + "</color>");
        }

        values[2].text = string.Join("\n", lines);
        extra[1].text = string.Join("\n", item.attrList.Select(AffixLine));
    }

    /// <summary>Preserve the inspected part when switching to strengthening.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool Jump()
    {
        int original = slot;
        Show(Page.Change, false);
        Show(Page.Detail, false);
        ChangeTab(Tab.Strengthen);
        Choose(original);

        return true;
    }

    /// <summary>Display an equipped slot in one of the original growth tabs.</summary>
    /// <param name="index">Equipped index or negative for empty.</param>
    private void Choose(int index)
    {
        foreach (var sweep in sweeps)
            sweep.gameObject.SetActive(false);

        slot = index;
        bool promote = tab == Tab.Promote;
        int page = promote ? 1 : 0;
        int count = worn.Count(item => item != null);
        int ordinal = 0;
        for (int i = 0; i < 5; i++)
        {
            int key = page * 5 + i;
            choices[key].gameObject.SetActive(worn[i] != null);
            if (worn[i] == null)
                continue;

            float x = 517 + (ordinal++ - (count - 1) * .5f) * 173;
            ((RectTransform)choices[key].transform).anchoredPosition = new Vector2(x, -78.5f) * 1.5f;
            Display(5 + key, Definition(worn[i]), slots[i].Lv);
            chosen[key].SetActive(i == index);
            ready[key].SetActive(promote ? village.CanPromoteTotem(worn[i].id) : village.CanStrengthenStatue(i + 1));
        }

        bool hasSeal = index >= 0 && worn[index] != null;
        available[page].SetActive(hasSeal);
        if (!hasSeal)
        {
            blank.text = CommonText.Get(Excel.TEXT_STATUE_BLANK);
            blank.gameObject.SetActive(true);

            return;
        }

        var part = slots[index];
        var seal = Definition(worn[index]);
        Display(15 + page, seal, part.Lv);
        names[page].text = Title(seal.Name);
        Excel.totemConfig.TryGetValue(seal.NextID, out var upgraded);
        Excel.statuePartConfig.TryGetValue(part.NextID, out var enhanced);
        bool max = promote ? upgraded == null || seal.Quality >= seal.MaxQuality : enhanced == null;
        arrows[page].SetActive(!max);
        current[page].text = promote ? Title(seal.Name) : Format(Excel.TEXT_STATUE_CURRENT, part.Lv);
        next[page].text = max ? CommonText.Get(promote ? Excel.TEXT_STATUE_UPPER : Excel.TEXT_STATUE_FULL)
            : promote ? Title(upgraded.Name) : Format(Excel.TEXT_STATUE_NEXT, enhanced.Lv);
        if (promote)
        {
            current[page].color = qualityColors[seal.Quality / 2 * 3 + 2];
            next[page].color = qualityColors[max ? 0 : upgraded.Quality / 2 * 3 + 2];
        }

        int material = promote ? seal.PromotionItemID : part.CostItemID;
        int quantity = promote ? seal.PromotionAmount : part.CostAmount;
        costs[page].gameObject.SetActive(!max);
        activeDots[page].SetActive(ready[page * 5 + index].activeSelf);
        if (!max)
        {
            costs[page].sprite = resources[page];
            long owned = village.Count(material);
            ratios[page].text = Format(Excel.TEXT_STATUE_PROGRESS, ExploreNumberText.Format(owned), quantity);
            ratios[page].color = owned >= quantity ? new Color32(32, 97, 0, 255) : new Color32(176, 0, 0, 255);
        }
        else
            ratios[page].text = "";

        var ids = promote ? seal.AttributeIDs : part.AttributeIDs;
        var before = promote ? seal.AttributeValues : part.AttributeValues;
        var after = promote ? upgraded?.AttributeValues : enhanced?.AttributeValues;
        var nextIds = promote ? upgraded?.AttributeIDs : enhanced?.AttributeIDs;
        for (int i = 0; i < 3; i++)
        {
            int row = page * 3 + i;
            growthNames[row].transform.parent.gameObject.SetActive(i < ids.Count);
            if (i >= ids.Count)
                continue;

            int pos = max ? -1 : nextIds.IndexOf(ids[i]);
            growthNames[row].text = AttributeName(ids[i]);
            growthBefore[row].text = before[i].ToString();
            growthArrows[row].SetActive(pos >= 0);
            growthAfter[row].text = pos >= 0 ? after[pos].ToString() : "";
        }

        if (promote)
        {
            var rolls = worn[index].attrList.Select(AffixLine).ToList();
            if (!max)
                rolls.AddRange(Enumerable.Repeat("???", upgraded.AddNum));

            extra[0].text = string.Join("\n", rolls);
            additional.gameObject.SetActive(rolls.Count > 0);
        }
    }

    /// <summary>Submit one slot or the complete quick allocation.</summary>
    /// <param name="quick">Use the quick command.</param>
    /// <returns>Whether the action was handled.</returns>
    private bool Strengthen(bool quick)
    {
        if (quick && !tabBadges[1].activeSelf)
            notice.Show(Excel.TEXT_STATUE_EMPTY);
        else if (!quick && !village.CanStrengthenStatue(slot + 1))
            notice.Show(slots[slot].NextID == 0 ? Excel.TEXT_STATUE_FULL : Excel.TEXT_STATUE_LACK);
        else
            Request(StatueCommand.Strengthen, quick ? 0 : slot + 1);

        return true;
    }

    /// <summary>Promote only the currently selected equipped instance.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool Promote()
    {
        var item = worn[slot];
        var seal = Definition(item);
        if (!village.CanPromoteTotem(item.id))
            notice.Show(seal.Quality >= seal.MaxQuality ? Excel.TEXT_STATUE_UPPER : Excel.TEXT_STATUE_LACK);
        else
            Request(StatueCommand.Promote, slot + 1, item.id);

        return true;
    }

    /// <summary>Send the displayed revision without mutating the inventory.</summary>
    /// <param name="operation">User intent.</param>
    /// <param name="part">One-based slot.</param>
    /// <param name="id">Stable instance.</param>
    /// <returns>Whether the action was handled.</returns>
    private bool Request(StatueCommand operation, int part, long id = 0)
    {
        return Send(new ReqStatue { command = operation, revision = revision, part = part, id = id });
    }

    /// <summary>Start a fresh recycling selection.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool OpenSalvage()
    {
        Show(Page.Change, false);
        Show(Page.Salvage);
        ResetFilters();
        FilterSalvage();

        return true;
    }

    /// <summary>Cancel an uncommitted batch before returning to the inventory.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool LeaveSalvage()
    {
        if (recycling != null)
            StopCoroutine(recycling);

        recycling = null;
        filters[1].interactable = filters[2].interactable = true;
        effects[12].gameObject.SetActive(false);
        StopFlight();
        Show(Page.Salvage, false);

        return true;
    }

    /// <summary>Return both selectors to all tiers and qualities.</summary>
    private void ResetFilters()
    {
        filters[1].SetValueWithoutNotify(0);
        filters[2].SetValueWithoutNotify(0);
    }

    /// <summary>Preserve acquisition order while applying the original two filters.</summary>
    private void FilterSalvage()
    {
        StopFlight();
        selected.Clear();
        var rows = vm.SalvageItems;
        rows.Clear();
        lists[1].StopMovement();
        lists[1].content.anchoredPosition = Vector2.zero;
        int tier = filters[1].value;
        int quality = filters[2].value;
        foreach (var item in inventory)
        {
            var seal = Definition(item);
            if (!item.inStatue && (tier == 0 || tier == seal.Tier) && (quality == 0 || quality == seal.Quality / 2 + 1))
                rows.Add(Row(item, true, rows.Count));
        }

        Preview();
    }

    /// <summary>Toggle the clicked instance independently of duplicate definitions.</summary>
    /// <param name="item">Unworn seal.</param>
    /// <param name="origin">Actual clicked position.</param>
    private void Toggle(TotemInstance item, Vector3 origin)
    {
        if (recycling != null)
            return;

        if (!selected.Remove(item.id))
        {
            if (selected.Count >= 100)
            {
                notice.Show(Excel.TEXT_STATUE_LIMIT);

                return;
            }

            selected.Add(item.id);
            StopFlight();
            flying.sprite = seals[Array.IndexOf(iconPaths, Definition(item).IconPath)];
            flying.transform.position = origin;
            flight = StartCoroutine(Fly());
        }

        Preview();
    }

    /// <summary>Clear the transient selection preview.</summary>
    private void StopFlight()
    {
        if (flight != null)
            StopCoroutine(flight);

        flight = null;
        flying.gameObject.SetActive(false);
    }

    /// <summary>Animate the original quadratic arc and shrinking icon.</summary>
    /// <returns>Unscaled presentation steps.</returns>
    private IEnumerator Fly()
    {
        flying.gameObject.SetActive(true);
        Vector3 start = flying.transform.localPosition;
        var end = flying.transform.parent.InverseTransformPoint(effects[12].transform.position);
        var middlePoint = (start + end) / 2 + Vector3.right * UnityEngine.Random.Range(-450f, 450f);
        for (float t = 0; t < .75f; t += Time.unscaledDeltaTime)
        {
            float u = 1 - Mathf.Pow(1 - t / .75f, 2);
            flying.transform.localPosition = Vector3.Lerp(Vector3.Lerp(start, middlePoint, u),
                Vector3.Lerp(middlePoint, end, u), u);
            flying.transform.localScale = Vector3.one * Mathf.Lerp(.6f, .36f, t / .7f);
            yield return null;
        }

        flying.gameObject.SetActive(false);
        flight = null;
    }

    /// <summary>Select the first hundred matching inventory entries.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool SelectAll()
    {
        if (recycling != null)
            return false;

        selected.Clear();
        var rows = vm.SalvageItems;
        for (int i = 0; i < rows.Count && i < 100; i++)
            selected.Add(rows[i].instanceId);

        Preview();

        return true;
    }

    /// <summary>Update the current return and selection marks without touching inventory.</summary>
    private void Preview()
    {
        var rows = vm.SalvageItems;
        for (int i = 0; i < rows.Count; i++)
            rows[i].Selected = selected.Contains(rows[i].instanceId);

        vm.SelectedAmount = Format(Excel.TEXT_STATUE_CHOSEN, selected.Count);
        vm.ReturnAmount = inventory.Where(item => selected.Contains(item.id))
            .Sum(item => (long)Definition(item).DisassemblyAmount).ToString();
        decompose.targetGraphic.color = selected.Count == 0 ? Color.gray : Color.white;
    }

    /// <summary>Reserve the selection for the original decomposition effect.</summary>
    /// <returns>Whether the action was handled.</returns>
    private bool Salvage()
    {
        if (selected.Count == 0)
            notice.Show(Excel.TEXT_STATUE_SELECT);
        else if (recycling == null)
            recycling = StartCoroutine(CommitAfterEffect());

        return true;
    }

    /// <summary>Delay the actual request until the original animation completes.</summary>
    /// <returns>One presentation delay.</returns>
    private IEnumerator CommitAfterEffect()
    {
        filters[1].interactable = filters[2].interactable = false;
        effects[12].Play();
        yield return new WaitForSecondsRealtime(1.6f);
        recycling = null;
        Send(new ReqStatue { command = StatueCommand.Decompose, revision = revision, ids = selected.ToList() });
    }
}
