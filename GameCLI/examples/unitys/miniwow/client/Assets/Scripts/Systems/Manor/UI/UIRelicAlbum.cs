using System;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Catalog filters, grouping, set membership and overlay navigation.</summary>
[Config("Assets/Data/Widgets/Relic/UIRelicAlbum.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed partial class UIRelicAlbum : UIWidget<VMRelicAlbum>
{
    /// <summary>Tab titles.</summary>
    [SerializeField]
    private Text[] tabNames;

    /// <summary>Filter captions.</summary>
    [SerializeField]
    private Text[] filterNames;

    /// <summary>Fold indicators.</summary>
    [SerializeField]
    private RectTransform[] arrows;

    /// <summary>Source promotion panel elements.</summary>
    [SerializeField]
    private Image[] rewards;

    /// <summary>Actual viewport.</summary>
    [SerializeField]
    private RectTransform safeArea;

    /// <summary>Modal panels in presentation order.</summary>
    [SerializeField]
    private RectTransform[] overlays;

    /// <summary>Input shields and pages.</summary>
    [SerializeField]
    private GameObject[] layers;

    /// <summary>Quality backplates.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Quality inserts.</summary>
    [SerializeField]
    private Sprite[] insets;

    /// <summary>Quality auras.</summary>
    [SerializeField]
    private Sprite[] halos;

    /// <summary>Detail backplates.</summary>
    [SerializeField]
    private Sprite[] headers;

    /// <summary>Catalog art.</summary>
    [SerializeField]
    private Sprite[] icons;

    /// <summary>Item identifiers.</summary>
    [SerializeField]
    private int[] keys;

    /// <summary>Bottom navigation.</summary>
    [SerializeField]
    private Button[] tabs;

    /// <summary>Current tab marks.</summary>
    [SerializeField]
    private GameObject[] activeTabs;

    /// <summary>Exploration and collection dots.</summary>
    [SerializeField]
    private GameObject[] badges;

    /// <summary>Collection filters.</summary>
    [SerializeField]
    private Button[] filters;

    /// <summary>Filter visuals.</summary>
    [SerializeField]
    private GameObject[] highlights;

    /// <summary>Filter notifications.</summary>
    [SerializeField]
    private GameObject[] dots;

    /// <summary>Unlocked banners.</summary>
    [SerializeField]
    private Button[] packs;

    /// <summary>Ownership counts.</summary>
    [SerializeField]
    private Text[] totals;

    /// <summary>Active banners.</summary>
    [SerializeField]
    private GameObject[] selections;

    /// <summary>Quality headers.</summary>
    [SerializeField]
    private Button[] folds;

    /// <summary>Tier totals.</summary>
    [SerializeField]
    private Text[] headings;

    /// <summary>Quality grids.</summary>
    [SerializeField]
    private RectTransform[] lists;

    /// <summary>Scroll content.</summary>
    [SerializeField]
    private RectTransform content;

    /// <summary>Collection viewport.</summary>
    [SerializeField]
    private ScrollRect scroll;

    /// <summary>Collection controls.</summary>
    [SerializeField]
    private GameObject[] catalog;

    /// <summary>Set collection.</summary>
    [SerializeField]
    private GameObject setPage;

    /// <summary>Batch promotion.</summary>
    [SerializeField]
    private Button promoteAll;

    /// <summary>Return to manor.</summary>
    [SerializeField]
    private Button close;

    /// <summary>Original catalog instructions.</summary>
    [SerializeField]
    private Button help;

    /// <summary>Close current dialog.</summary>
    [SerializeField]
    private Button[] dismiss;

    /// <summary>Original tips strip.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Installed icon lookup for this loaded prefab.</summary>
    private readonly Dictionary<int, Sprite> art = new Dictionary<int, Sprite>();

    /// <summary>Current group lengths.</summary>
    private readonly int[] counts = new int[3];

    /// <summary>Eligible batch members in source order.</summary>
    private readonly List<int> batch = new List<int>();

    /// <summary>Detail navigation in the selected pack.</summary>
    private readonly List<int> order = new List<int>();

    /// <summary>Last displayed revision.</summary>
    private long revision;

    /// <summary>Current banner, with the original first two both targeting pool one.</summary>
    private int pack;

    /// <summary>Owned, all or eligible.</summary>
    private int filter;

    /// <summary>Whether the set tab owns the visible list.</summary>
    private bool showingSets;

    /// <summary>Exploration tab selection for the lifetime of this non-cached catalog.</summary>
    internal int explorationPool
    { get; set; }

    /// <summary>Detach page inputs and stop all overlay timers.</summary>
    /// <param name="model">Departing catalog model.</param>
    public override void Unref(VM model)
    {
        if (!vm || !ReferenceEquals(vm, model))
            return;

        StopAllCoroutines();
        foreach (var capture in captures)
            capture.Release();

        explorationPool = 0;
        close.onClick.RemoveAllListeners();
        help.onClick.RemoveAllListeners();
        promoteAll.onClick.RemoveAllListeners();
        foreach (var group in new[] { tabs, filters, packs, folds, dismiss, detailActions, costs,
            routes, crafting })
        {
            foreach (var button in group)
                button.onClick.RemoveAllListeners();
        }

        quantity.onValueChanged.RemoveListener(QuantityChanged);
        materialIndex.Clear();
        art.Clear();
        base.Unref(model);
    }

    /// <summary>Bind input once for this non-cached page.</summary>
    /// <returns>Whether all controls are installed.</returns>
    protected override bool Bind()
    {
        for (int i = 0; i < keys.Length; i++)
            art.Add(keys[i], icons[i]);

        close.onClick.AddListener(() => Request(RelicAlbumAction.Close));
        help.onClick.AddListener(() => Reveal(0));
        tabs[0].onClick.AddListener(() => Request(RelicAlbumAction.Explore));
        tabs[1].onClick.AddListener(() => SelectTab(false));
        tabs[2].onClick.AddListener(() => SelectTab(true));
        promoteAll.onClick.AddListener(SubmitBatch);
        foreach (var button in dismiss)
            button.onClick.AddListener(Dismiss);

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            filters[i].onClick.AddListener(() => Request(RelicAlbumAction.Filter, index));
            packs[i].onClick.AddListener(() => Request(RelicAlbumAction.Select, index));
            folds[i].onClick.AddListener(() => Fold(index));
        }

        BindDetails();
        BindMaterials();

        return true;
    }

    /// <summary>Refresh only the visible tab after returning from exploration.</summary>
    /// <param name="village">Current collection owner.</param>
    /// <param name="sets">Selected tab.</param>
    internal void ShowTab(HomeVillageEntity village, bool sets)
    {
        if (revision != village.relicProgressRevision)
            Invalidate(village);

        SelectTab(sets);
    }

    /// <summary>Project availability and all visible set memberships after a commit.</summary>
    /// <param name="village">Committed collection.</param>
    internal void Invalidate(HomeVillageEntity village)
    {
        revision = village.relicProgressRevision;
        bool second = village.CanDrawRelic(2);
        packs[2].gameObject.SetActive(second);
        for (int i = 0; i < packs.Length; i++)
        {
            var rect = (RectTransform)packs[i].transform;
            rect.anchoredPosition = new Vector2(341 + (i - (second ? 1 : .5f)) * 160, -58) * 1.5f;
        }

        badges[0].SetActive(village.relicDrawRedDot);
        var sets = new VList<VMRelicAlbumSet>();
        foreach (var row in Excel.relicSetConfig.Values)
        {
            if (row.RequiredDay > 1 && !second)
                continue;

            var members = new VMRelicAlbumCard[row.Members.Count];
            for (int i = 0; i < members.Length; i++)
                members[i] = Card(village, row.Members[i]);

            sets.Add(new VMRelicAlbumSet
            {
                SetName = CommonText.Get(row.NameTextID),
                id = row.ID,
                revision = revision,
                members = members,
                tier = village.ReadRelicSet(row.ID, out _)
            });
        }

        vm.AlbumSets = sets;
        RefreshGroups(village);
        SelectTab(showingSets);
        if (layers[2].activeSelf)
            Detail(village);
    }

    /// <summary>Scale fixed popups inside the current safe viewport.</summary>
    private void LateUpdate()
    {
        float scale = Mathf.Min(safeArea.rect.width / 1080, safeArea.rect.height / 2340);
        foreach (var panel in overlays)
        {
            if (panel.gameObject.activeInHierarchy && !Mathf.Approximately(panel.localScale.x, scale))
                panel.localScale = Vector3.one * scale;
        }
    }

    /// <summary>Send a UI intent with the displayed revision.</summary>
    /// <param name="action">Selected command.</param>
    /// <param name="id">Command argument.</param>
    private void Request(RelicAlbumAction action, int id = 0)
    {
        Post(new ReqRelicAlbum { action = action, id = id, revision = revision });
    }

    /// <summary>Switch between the collection and set views.</summary>
    /// <param name="sets">Whether the set list is active.</param>
    private void SelectTab(bool sets)
    {
        showingSets = sets;
        foreach (var control in catalog)
            control.SetActive(!sets);

        activeTabs[1].SetActive(!sets);
        activeTabs[2].SetActive(sets);
        Color idle = new Color32(211, 194, 156, 255);
        tabNames[1].color = sets ? idle : Color.white;
        tabNames[2].color = sets ? Color.white : idle;
        setPage.SetActive(sets);
        promoteAll.gameObject.SetActive(!sets && filter == 2);
    }

    /// <summary>Read a single entry from the committed projection.</summary>
    /// <param name="village">Current collection.</param>
    /// <param name="id">Definition identity.</param>
    /// <param name="result">Batch view.</param>
    /// <returns>Card in the selected context.</returns>
    private VMRelicAlbumCard Card(HomeVillageEntity village, int id, bool result = false)
    {
        var row = Excel.relicDefinitionConfig[id];
        bool owned = village.TryGetRelic(id, out int level, out int star);
        var flags = village.RelicRedDots(id);

        return new VMRelicAlbumCard
        {
            id = id,
            revision = revision,
            result = result,
            Caption = CommonText.Get(row.NameTextID),
            owned = owned,
            level = level,
            stars = star,
            pieces = village.Count(row.FragmentID),
            art = art[id],
            frame = frames[row.Quality],
            inset = insets[row.Quality],
            halo = halos[row.Quality],
            fresh = village.IsNewRelic(id),
            progress = flags.progress,
            promote = flags.star
        };
    }

    /// <summary>Update ownership, counts and folded sections against the selected pack.</summary>
    /// <param name="village">Committed collection.</param>
    private void RefreshGroups(HomeVillageEntity village)
    {
        var rows = new[] {
            new VList<VMRelicAlbumCard>(),
            new VList<VMRelicAlbumCard>(),
            new VList<VMRelicAlbumCard>()
        };

        int pool = pack == 2 ? 2 : 1;
        bool available = false;
        bool combine = false;
        bool star = false;
        bool marked = false;
        batch.Clear();
        order.Clear();

        for (int p = 1; p <= 2; p++)
        {
            int owned = 0;
            int total = 0;
            foreach (int q in Excel.relicPoolConfig[p].Qualities)
            {
                var group = village.RelicGroup(p, q);
                int index = 2 - q;
                total += group.Count;
                foreach (int id in group)
                {
                    if (village.TryGetRelic(id, out _, out _))
                        owned++;

                    if (pool != p)
                    {
                        var flags = village.RelicRedDots(id);
                        marked |= flags.progress || flags.star || village.IsNewRelic(id);
                        continue;
                    }

                    var entry = Card(village, id);
                    available |= entry.owned && entry.progress;
                    combine |= !entry.owned && entry.progress;
                    star |= entry.promote;
                    marked |= entry.fresh;
                    if (entry.promote)
                        batch.Add(id);

                    if (filter == 0 && !entry.owned
                        || filter == 2 && !entry.promote && (entry.owned || !entry.progress))
                        continue;

                    rows[index].Add(entry);
                    if (filter != 2 || entry.promote)
                        order.Add(id);
                }

                if (pool == p)
                {
                    counts[index] = rows[index].Count;
                    int key = q == 2 ? Excel.TEXT_RELIC_ALBUM_LEGEND
                        : q == 1 ? Excel.TEXT_RELIC_ALBUM_EPIC : Excel.TEXT_RELIC_ALBUM_RARE;
                    headings[index].text = $"{CommonText.Get(key)} ({counts[index]}/{group.Count})";
                    lists[index].gameObject.SetActive(true);
                }
            }

            totals[p].text = $"{owned}/{total}";
        }

        totals[0].text = totals[1].text;
        badges[1].SetActive(available || combine || star || marked);
        dots[0].SetActive(available || star);
        dots[1].SetActive(combine);
        dots[2].SetActive(combine || star);
        for (int i = 0; i < filters.Length; i++)
        {
            selections[i].SetActive(pack == i);
            filterNames[i].color = filter == i ? new Color32(253, 241, 208, 255) : new Color32(202, 176, 148, 255);
            highlights[i * 3].SetActive(filter != i);
            highlights[i * 3 + 1].SetActive(filter == i);
            highlights[i * 3 + 2].SetActive(filter == i);
        }

        vm.Legendary = rows[0];
        vm.Epic = rows[1];
        vm.Rare = rows[2];
        promoteAll.gameObject.SetActive(filter == 2 && !showingSets);
        LayoutGroups();
    }

    /// <summary>Toggle one tier without rebuilding its models.</summary>
    /// <param name="index">Quality index.</param>
    private void Fold(int index)
    {
        var row = lists[index].gameObject;
        row.SetActive(!row.activeSelf);
        LayoutGroups();
    }

    /// <summary>Fit three columns and retain the original quality order.</summary>
    private void LayoutGroups()
    {
        float y = 0;
        for (int i = 0; i < lists.Length; i++)
        {
            arrows[i].localRotation = Quaternion.Euler(0, 0, lists[i].gameObject.activeSelf ? 0 : 180);
            var title = (RectTransform)folds[i].transform;
            title.anchoredPosition = new Vector2(359.5f, -y - 42.5f) * 1.5f;
            float height = lists[i].gameObject.activeSelf ? (counts[i] + 2) / 3 * 230 : 0;
            lists[i].sizeDelta = new Vector2(672, height) * 1.5f;
            lists[i].anchoredPosition = new Vector2(361, -y - 85 - height / 2) * 1.5f;
            y += 86 + height;
        }

        var area = (RectTransform)scroll.transform;
        area.offsetMin = new Vector2(area.offsetMin.x, (filter == 2 ? 439 : 274) * 1.5f);
        content.sizeDelta = Vector2.up * y * 1.5f;
    }

    /// <summary>Submit only the individually eligible members of the selected page.</summary>
    private void SubmitBatch()
    {
        if (batch.Count == 0)
            notice.Show(Excel.TEXT_RELIC_ALBUM_EMPTY);
        else
            Post(new ReqRelicAlbum { action = RelicAlbumAction.Batch, revision = revision, ids = batch.ToArray() });
    }
}
