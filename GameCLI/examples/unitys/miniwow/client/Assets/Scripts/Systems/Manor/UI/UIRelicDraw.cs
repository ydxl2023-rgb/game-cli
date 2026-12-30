using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Excel = Config.Excel;

/// <summary>Operations accepted by the manor exploration page.</summary>
public enum RelicDrawAction
{
    /// <summary>Back operation.</summary>
    Back,
    /// <summary>Album operation.</summary>
    Album,
    /// <summary>Sets operation.</summary>
    Sets,
    /// <summary>Skip operation.</summary>
    Skip,
    /// <summary>Select operation.</summary>
    Select,
    /// <summary>Preview operation.</summary>
    Preview,
    /// <summary>Dismiss operation.</summary>
    Dismiss,
    /// <summary>Repeat operation.</summary>
    Repeat,
    /// <summary>Explore operation.</summary>
    Explore,
    /// <summary>MovieEnd operation.</summary>
    MovieEnd,
}

/// <summary>Exploration intention tied to a displayed cost and transaction revision.</summary>
public sealed class ReqManorRelicDraw : UIRequestEvent
{
    /// <summary>Requested transition.</summary>
    public RelicDrawAction action
    { get; set; }

    /// <summary>Exploration area.</summary>
    public int pool
    { get; set; }

    /// <summary>Requested attempts.</summary>
    public int count
    { get; set; }

    /// <summary>Displayed balance debit.</summary>
    public long price
    { get; set; }

    /// <summary>Displayed result sequence.</summary>
    public long revision
    { get; set; }
}

/// <summary>Exploration skeleton clips.</summary>
public static class RelicDrawAnimation
{
    /// <summary>Opening transition.</summary>
    public const string enter = "in";

    /// <summary>Loop after entrance.</summary>
    public const string idle = "idle";
}

/// <summary>Exploration controls, legacy guide targets and receipt-driven reveal queue.</summary>
[Config("Assets/Data/Widgets/Relic/UIRelicDraw.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIRelicDraw : UIWidget<VMRelicDraw>
{
    /// <summary>Map choice shown for the original guide.</summary>
    [SerializeField]
    private GameObject mapPage;

    /// <summary>Guided pool details.</summary>
    [SerializeField]
    private GrowthPopupBackdrop explorePage;

    /// <summary>Catalogue exploration tab.</summary>
    [SerializeField]
    private GameObject drawPage;

    /// <summary>Probability popup.</summary>
    [SerializeField]
    private GrowthPopupBackdrop previewPage;

    /// <summary>Result backdrop.</summary>
    [SerializeField]
    private GrowthPopupBackdrop rewards;

    /// <summary>First acquisition card.</summary>
    [SerializeField]
    private GrowthPopupBackdrop acquired;

    /// <summary>Skip indicator.</summary>
    [SerializeField]
    private GameObject check;

    /// <summary>Paid batch indicator.</summary>
    [SerializeField]
    private GameObject drawBadge;

    /// <summary>Acquisition or progression reminder on the adjacent catalogue tab.</summary>
    [SerializeField]
    private GameObject albumBadge;

    /// <summary>Locked area labels.</summary>
    [SerializeField]
    private GameObject[] locks;

    /// <summary>Open area highlights.</summary>
    [SerializeField]
    private GameObject[] unlocked;

    /// <summary>MapCom icon, trim, caption plate and name for each guided area.</summary>
    [SerializeField]
    private Graphic[] mapArtwork;

    /// <summary>Shared grayscale shader used by the closed area illustrations.</summary>
    [SerializeField]
    private Material lockedMapMaterial;

    /// <summary>Selected map glows.</summary>
    [SerializeField]
    private GameObject[] highlights;

    /// <summary>Open map markers.</summary>
    [SerializeField]
    private GameObject[] areas;

    /// <summary>Open map titles on both strips.</summary>
    [SerializeField]
    private GameObject[] banners;

    /// <summary>Price icons with numeric labels.</summary>
    [SerializeField]
    private GameObject[] charges;

    /// <summary>Price labels.</summary>
    [SerializeField]
    private Text[] prices;

    /// <summary>Action titles.</summary>
    [SerializeField]
    private Text[] titles;

    /// <summary>Current inventory on all visible surfaces.</summary>
    [SerializeField]
    private Text[] wallets;

    /// <summary>Guided area heading.</summary>
    [SerializeField]
    private Text poolName;

    /// <summary>Selected guided background.</summary>
    [SerializeField]
    private Image poolArt;

    /// <summary>Region backgrounds.</summary>
    [SerializeField]
    private Sprite[] maps;

    /// <summary>Area selection targets.</summary>
    [SerializeField]
    private Button[] choices;

    /// <summary>Real purchase buttons on all three surfaces.</summary>
    [SerializeField]
    private Button[] draws;

    /// <summary>Secondary navigation and overlay actions.</summary>
    [SerializeField]
    private Button[] actions;

    /// <summary>Complete remaining reveals without delay.</summary>
    [SerializeField]
    private Button hurry;

    /// <summary>Close a presented batch.</summary>
    [SerializeField]
    private Button dismiss;

    /// <summary>Resume the queue after the first acquisition.</summary>
    [SerializeField]
    private Button next;

    /// <summary>Single reward followed by the ten original slots.</summary>
    [SerializeField]
    private GameObject[] cells;

    /// <summary>Reward quality frames.</summary>
    [SerializeField]
    private Image[] frames;

    /// <summary>Main reward icons.</summary>
    [SerializeField]
    private Image[] drops;

    /// <summary>Quantities excluding new relics.</summary>
    [SerializeField]
    private Text[] counts;

    /// <summary>Duplicate and fragment badges.</summary>
    [SerializeField]
    private Text[] tags;

    /// <summary>Native inventory quality frames.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Definition icons in configured row order.</summary>
    [SerializeField]
    private Sprite[] icons;

    /// <summary>Resonance materials followed by star material.</summary>
    [SerializeField]
    private Sprite[] stones;

    /// <summary>Frame of the acquired tier.</summary>
    [SerializeField]
    private Image newFrame;

    /// <summary>Frames in rarity order.</summary>
    [SerializeField]
    private Sprite[] newFrames;

    /// <summary>Acquired art.</summary>
    [SerializeField]
    private Image newIcon;

    /// <summary>Localized relic title.</summary>
    [SerializeField]
    private Text newName;

    /// <summary>Initial passive attributes.</summary>
    [SerializeField]
    private Text newBonus;

    /// <summary>Items in authored tier order.</summary>
    [SerializeField]
    private UIRelicAlbumSlot[] previews;

    /// <summary>Original tier backgrounds in ascending quality.</summary>
    [SerializeField]
    private Sprite[] previewFrames;

    /// <summary>Original tier inserts in ascending quality.</summary>
    [SerializeField]
    private Sprite[] previewInsets;

    /// <summary>Common reward panel tracks for the batch and the new relic.</summary>
    [SerializeField]
    private Image[] rewardTracks;

    /// <summary>Localized relic names.</summary>
    [SerializeField]
    private Text[] names;

    /// <summary>Individual whole and fragment probabilities.</summary>
    [SerializeField]
    private Text[] chances;

    /// <summary>Aggregated probabilities.</summary>
    [SerializeField]
    private Text[] rates;

    /// <summary>Material chances.</summary>
    [SerializeField]
    private Text[] materialRates;

    /// <summary>Account map and probability explanation share the original info page.</summary>
    [SerializeField]
    private GrowthPopupBackdrop helpPage;

    /// <summary>Original header label.</summary>
    [SerializeField]
    private Text helpTitle;

    /// <summary>Original scrolling instructions.</summary>
    [SerializeField]
    private ScrollRect helpScroll;

    /// <summary>Weight explanation.</summary>
    [SerializeField]
    private Text rule;

    /// <summary>Original preview viewport.</summary>
    [SerializeField]
    private ScrollRect scroll;

    /// <summary>Rejection feedback.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Full-screen decoder.</summary>
    [SerializeField]
    private VideoPlayer player;

    /// <summary>Movie surface.</summary>
    [SerializeField]
    private RawImage screen;

    /// <summary>Exploration entrance and idle skeleton.</summary>
    [SerializeField]
    private SkeletonGraphic backdrop;

    /// <summary>Controls fading over the skeleton.</summary>
    [SerializeField]
    private CanvasGroup entrance;

    /// <summary>Resource, skip, info and payment tracks followed by the map strip and title.</summary>
    [SerializeField]
    private CanvasGroup[] drawTracks;

    /// <summary>Map illustrations, names and active glows in stage order.</summary>
    [SerializeField]
    private CanvasGroup[] mapTracks;

    /// <summary>Tab strip, base panel and back control.</summary>
    [SerializeField]
    private RectTransform[] footerTracks;

    /// <summary>Original weighted Bezier keys of the map landing.</summary>
    [SerializeField]
    private AnimationCurve landing;

    /// <summary>Foreground safe bounds.</summary>
    [SerializeField]
    private RectTransform safe;

    /// <summary>Authored portrait stages.</summary>
    [SerializeField]
    private RectTransform[] panels;

    /// <summary>One isolated glow per quality and result slot.</summary>
    [SerializeField]
    private BuildingUpgradeEffect[] glows;

    /// <summary>Selected exploration pool.</summary>
    private int pool;

    /// <summary>Displayed receipt revision.</summary>
    private long revision;

    /// <summary>Single and ten draw prices.</summary>
    private readonly long[] quotes = new long[2];

    /// <summary>Movie completion uses the original confirmed request.</summary>
    private ReqManorRelicDraw movieRequest;

    /// <summary>Whether the current queue was accelerated.</summary>
    private bool fast;

    /// <summary>Selected pool explanation for the preview info button.</summary>
    private string probabilityRule;

    /// <summary>Last safe stage dimensions applied.</summary>
    private Vector2 bounds;

    /// <summary>Artwork indexed when the collection is opened.</summary>
    private readonly Dictionary<int, Sprite> art = new Dictionary<int, Sprite>();

    /// <summary>Fragment badge quality by item identity.</summary>
    private readonly Dictionary<int, int> fragments = new Dictionary<int, int>();

    /// <summary>Remove native listeners if the framework rebinds the same page.</summary>
    /// <param name="model">Attached view model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model))
        {
            StopPresentation();
            foreach (var group in new[] { choices, draws, actions })
            {
                foreach (var button in group)
                    button.onClick.RemoveAllListeners();
            }

            hurry.onClick.RemoveAllListeners();
            dismiss.onClick.RemoveAllListeners();
            next.onClick.RemoveAllListeners();
            art.Clear();
            fragments.Clear();
        }

        base.Unref(model);
    }

    /// <summary>Cancel presentation without consuming the outstanding receipt.</summary>
    public override void Deactive()
    {
        StopPresentation();
        base.Deactive();
    }

    /// <summary>Locate the actual guided purchase control.</summary>
    /// <param name="target">Interactable single button.</param>
    /// <returns>Whether this button is available.</returns>
    public bool TryGetSingle(out RectTransform target)
    {
        var button = draws[mapPage.activeSelf ? 2 : 0];
        target = (RectTransform)button.transform;

        return button.isActiveAndEnabled && button.IsInteractable() && !rewards.gameObject.activeSelf
            && !previewPage.gameObject.activeSelf && !helpPage.gameObject.activeSelf && movieRequest == null
            && (!mapPage.activeSelf || explorePage.IsReady());
    }

    /// <summary>Bind the fixed, heterogeneous controls once.</summary>
    /// <returns>Whether the widget has been wired.</returns>
    protected override bool Bind()
    {
        vm.ExitClick = button => Request(RelicDrawAction.Back);
        vm.PreviewClick = button => Request(RelicDrawAction.Preview);
        vm.SkipClick = button => Request(RelicDrawAction.Skip);
        for (int i = 0; i < choices.Length; i++)
        {
            int area = i % 2 + 1;
            choices[i].onClick.AddListener(() => Request(RelicDrawAction.Select, area));
        }

        for (int i = 0; i < draws.Length; i++)
        {
            int index = i;

            draws[i].onClick.AddListener(() =>
            {
                var action = index < 4 ? RelicDrawAction.Explore : RelicDrawAction.Repeat;
                if (movieRequest == null)
                    Send(Order(action, index % 2 == 0 ? 1 : 10));
            });
        }

        actions[0].onClick.AddListener(() => Request(RelicDrawAction.Album));
        actions[1].onClick.AddListener(() => Request(RelicDrawAction.Sets));
        actions[2].onClick.AddListener(() => Request(RelicDrawAction.Album));
        actions[3].onClick.AddListener(() => ShowHelp(true));
        actions[4].onClick.AddListener(() => explorePage.gameObject.SetActive(false));
        actions[5].onClick.AddListener(() => Request(RelicDrawAction.Preview));
        actions[6].onClick.AddListener(() => previewPage.gameObject.SetActive(false));
        actions[7].onClick.AddListener(() => ShowHelp(false));
        actions[8].onClick.AddListener(() => helpPage.gameObject.SetActive(false));
        hurry.onClick.AddListener(() => fast = true);
        dismiss.onClick.AddListener(() => Request(RelicDrawAction.Dismiss));
        next.onClick.AddListener(() => acquired.gameObject.SetActive(false));
        int position = 0;
        foreach (var row in Excel.relicDefinitionConfig.Values)
        {
            var sprite = icons[position++];
            art.Add(row.ID, sprite);
            art.Add(row.FragmentID, sprite);
            fragments.Add(row.FragmentID, row.Quality);
        }

        var materials = Excel.relicPoolConfig[1].MaterialIDs;
        for (int i = 0; i < materials.Count; i++)
            art.Add(materials[i], stones[i]);

        return true;
    }

    /// <summary>Show the task map or the normal catalogue tab.</summary>
    /// <param name="village">Owner of exploration data.</param>
    /// <param name="guide">Whether the original task sequence owns this route.</param>
    /// <param name="previousPool">Area retained by the current catalogue instance, zero on first entry.</param>
    /// <returns>Selected area for the lifetime of this catalogue.</returns>
    internal int Open(HomeVillageEntity village, bool guide, int previousPool)
    {
        var pending = village.CaptureRelicDraw();
        backdrop.gameObject.SetActive(!guide);
        mapPage.SetActive(guide);
        drawPage.SetActive(!guide);
        explorePage.gameObject.SetActive(false);
        previewPage.gameObject.SetActive(false);
        helpPage.gameObject.SetActive(false);
        screen.gameObject.SetActive(false);
        HideRewards();
        pool = pending?.poolId ?? (previousPool > 0 && village.CanDrawRelic(previousPool) ? previousPool : 1);
        Invalidate(village);
        if (!guide)
            StartCoroutine(Enter(pending == null && previousPool == 0));

        if (pending != null)
            ShowRewards(village, pending);

        return pool;
    }

    /// <summary>Reflect the current account data without starting another reveal.</summary>
    /// <param name="village">Current village.</param>
    internal void Invalidate(HomeVillageEntity village)
    {
        revision = village.relicRevision;
        check.SetActive(village.skipRelicMovie);
        drawBadge.SetActive(village.relicDrawRedDot);
        bool reminder = false;
        foreach (int id in Excel.relicDefinitionConfig.Keys)
        {
            var flags = village.RelicRedDots(id);
            if (flags.progress || flags.star || village.IsNewRelic(id))
            {
                reminder = true;
                break;
            }
        }

        albumBadge.SetActive(reminder);
        poolArt.sprite = maps[pool - 1];
        poolName.text = CommonText.Get(pool == 1 ? Excel.TEXT_RELIC_DRAW_POOL1 : Excel.TEXT_RELIC_DRAW_POOL2);
        bool second = village.CanDrawRelic(2);
        for (int i = 0; i < areas.Length; i++)
        {
            bool available = i == 0 || second;
            areas[i].SetActive(available);
            locks[i].SetActive(!available);
            unlocked[i].SetActive(available);
            for (int part = 0; part < 4; part++)
            {
                var graphic = mapArtwork[i * 4 + part];
                var color = graphic.color;
                color.a = available ? 1 : .7f;
                graphic.color = color;
                graphic.raycastTarget = available && part == 0;
                if (graphic is Image image)
                    image.material = available ? null : lockedMapMaterial;
            }
        }

        for (int i = 0; i < highlights.Length; i++)
            highlights[i].SetActive(i % 2 == pool - 1);

        for (int i = 0; i < banners.Length; i++)
        {
            banners[i].SetActive(i % 2 == 0 || second);
            var rect = (RectTransform)banners[i].transform;
            float offset = second ? (i % 2 == 0 ? -79.5f : 79.5f) : 0;
            rect.anchoredPosition = new Vector2(offset * 1.5f, 0);
        }

        for (int i = 0; i < 2; i++)
        {
            int count = i == 0 ? 1 : 10;
            long balance;
            bool valid = rewards.gameObject.activeSelf
                ? village.TryQuoteNextRelic(pool, count, out quotes[i], out balance)
                : village.TryQuoteRelic(pool, count, out quotes[i], out balance);
            if (i == 0)
            {
                foreach (var wallet in wallets)
                    wallet.text = balance.ToString();
            }

            int label = i == 1 ? Excel.TEXT_RELIC_DRAW_TEN
                : quotes[i] == 0 ? Excel.TEXT_RELIC_DRAW_FREE : Excel.TEXT_RELIC_DRAW_SINGLE;
            for (int j = i; j < draws.Length; j += 2)
            {
                draws[j].interactable = valid;
                charges[j].SetActive(quotes[i] > 0);
                prices[j].text = quotes[i].ToString();
                prices[j].color = balance < quotes[i] ? Color.red : Color.white;
                titles[j].text = CommonText.Get(label);
                titles[j].rectTransform.anchoredPosition = new Vector2(0, quotes[i] == 0 ? 0 : 27);
            }
        }
    }

    /// <summary>Open a guided map popup or synchronize both banner strips.</summary>
    /// <param name="village">Current village.</param>
    /// <param name="area">Unlocked area.</param>
    internal void Select(HomeVillageEntity village, int area)
    {
        pool = area;
        if (mapPage.activeSelf && !explorePage.gameObject.activeSelf)
            Present(explorePage);

        Invalidate(village);
    }

    /// <summary>Display a localized rejection.</summary>
    /// <param name="label">Language identity.</param>
    /// <param name="values">Format arguments.</param>
    internal void Warn(int label, params object[] values)
    {
        notice.Show(string.Format(CommonText.Get(label), values));
    }

    /// <summary>Run the original full-screen exploration movie before settlement.</summary>
    /// <param name="count">Confirmed draw count.</param>
    internal void PlayMovie(int count)
    {
        movieRequest = Order(RelicDrawAction.MovieEnd, count);
        screen.gameObject.SetActive(true);
        screen.color = Color.black;
        player.prepareCompleted += OnPrepared;
        player.loopPointReached += OnFinished;
        player.errorReceived += OnFailure;
        player.Prepare();
    }

    /// <summary>Rebuild the scroll content from exact joint and outer interval widths.</summary>
    /// <param name="village">Source of the active probability table.</param>
    internal void ShowPreview(HomeVillageEntity village)
    {
        int total = village.RelicPoolWeight(pool);
        var config = Excel.relicPoolConfig[pool];
        var rows = village.RelicChances(pool);
        var percentages = new Dictionary<int, double>();
        foreach (var row in rows)
            percentages.Add(row.outputId, 100d * row.numerator / row.denominator);

        int index = 0;
        for (int i = 0; i < config.Qualities.Count; i++)
        {
            rates[i].text = string.Format(CommonText.Get(Excel.TEXT_RELIC_DRAW_RATE),
                100d * config.WholeWeights[i] / total, 100d * config.FragmentWeights[i] / total);
            foreach (int id in village.RelicGroup(pool, config.Qualities[i]))
            {
                var row = Excel.relicDefinitionConfig[id];
                bool owned = village.TryGetRelic(id, out int level, out int stars);

                previews[index].Render(new VMRelicAlbumCard
                {
                    id = id,
                    owned = owned,
                    level = level,
                    stars = stars,
                    pieces = village.Count(row.FragmentID),
                    art = art[id],
                    frame = previewFrames[row.Quality],
                    inset = previewInsets[row.Quality]
                });

                names[index].text = CommonText.Get(row.NameTextID);
                chances[index].text = string.Format(CommonText.Get(Excel.TEXT_RELIC_DRAW_CELL),
                    percentages[id], percentages[row.FragmentID]);
                index++;
            }
        }

        for (int i = 0; i < materialRates.Length; i++)
            materialRates[i].text = percentages[config.MaterialIDs[i]].ToString("F3") + "%";

        probabilityRule = string.Format(CommonText.Get(Excel.TEXT_RELIC_DRAW_RULE), total);
        Present(previewPage);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
    }

    /// <summary>Present only the committed receipt, including a recovered batch.</summary>
    /// <param name="village">Current account.</param>
    /// <param name="receipt">Detached receipt.</param>
    internal void ShowRewards(HomeVillageEntity village, RelicDrawReceipt receipt)
    {
        Present(rewards);
        Invalidate(village);
        foreach (var cell in cells)
            cell.SetActive(false);

        foreach (var glow in glows)
            glow.gameObject.SetActive(false);

        fast = false;
        draws[4].gameObject.SetActive(false);
        draws[5].gameObject.SetActive(false);
        dismiss.interactable = false;
        hurry.gameObject.SetActive(true);
        StartCoroutine(RewardBanner(rewards, 0));
        StartCoroutine(Reveal(receipt.results));
    }

    /// <summary>Remove acknowledged presentation before the next operation.</summary>
    internal void HideRewards()
    {
        if (rewards.gameObject.activeSelf)
        {
            StopAllCoroutines();
            if (drawPage.activeSelf)
                SampleEntrance(.575f);
        }

        acquired.gameObject.SetActive(false);
        rewards.gameObject.SetActive(false);
    }

    /// <summary>Capture the lower stage without disabling the shared widget canvas.</summary>
    /// <param name="popup">Stage owning its snapshot and shield.</param>
    private static void Present(GrowthPopupBackdrop popup)
    {
        popup.gameObject.SetActive(true);
        popup.Capture(null);
    }

    /// <summary>Separate map documentation from the exact interval explanation.</summary>
    /// <param name="map">Whether the original map title button opened this page.</param>
    private void ShowHelp(bool map)
    {
        helpTitle.text = CommonText.Get(map ? Excel.TEXT_RELIC_DRAW_TITLE : Excel.TEXT_RELIC_DRAW_PREVIEW);
        rule.text = map
            ? CommonText.Get(Excel.TEXT_RELIC_DRAW_MAP_NOTE) + "\n\n" + CommonText.Get(Excel.TEXT_RELIC_DRAW_MAP_INFO)
            : probabilityRule;
        Present(helpPage);
        rule.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rule.preferredHeight);
        helpScroll.StopMovement();
        helpScroll.verticalNormalizedPosition = 1;
    }

    /// <summary>Stop local callbacks on dismissal or unbinding.</summary>
    private void StopPresentation()
    {
        StopAllCoroutines();
        StopMovie();
    }

    /// <summary>Use the original one-second background lead and delayed map markers.</summary>
    /// <param name="animate">Whether this is a fresh opening.</param>
    /// <returns>Unscaled animation sequence.</returns>
    private IEnumerator Enter(bool animate)
    {
        backdrop.Initialize(false);
        entrance.blocksRaycasts = !animate;
        if (animate)
        {
            backdrop.AnimationState.SetAnimation(0, RelicDrawAnimation.enter, false);
            backdrop.AnimationState.AddAnimation(0, RelicDrawAnimation.idle, true, 0);
            float start = Time.unscaledTime;
            SampleEntrance(0);
            yield return new WaitForSecondsRealtime(1);
            while (Time.unscaledTime - start < 1.575f)
            {
                float elapsed = Time.unscaledTime - start - 1;
                SampleEntrance(elapsed);
                entrance.blocksRaycasts = elapsed >= .2f;
                yield return null;
            }
        }
        else
            backdrop.AnimationState.SetAnimation(0, RelicDrawAnimation.idle, true);

        SampleEntrance(.575f);
        entrance.blocksRaycasts = true;
    }

    /// <summary>Apply the catalogue in and DrawCom t0 keys relative to the background lead.</summary>
    /// <param name="elapsed">Seconds since the original one-second pause ended.</param>
    private void SampleEntrance(float elapsed)
    {
        float fade = QuadOut(elapsed * 4);
        float scale = BackOut(elapsed * 4);
        for (int i = 0; i < 5; i++)
            drawTracks[i].alpha = fade;

        drawTracks[2].transform.localScale = Vector3.one * (.8f * scale);
        drawTracks[3].transform.localScale = Vector3.one * (.5f + .5f * scale);
        drawTracks[4].transform.localScale = drawTracks[3].transform.localScale;
        drawTracks[5].alpha = QuadOut(elapsed / .375f);
        float title = Mathf.Clamp01((elapsed - .125f) * 4);
        drawTracks[6].alpha = QuadOut(title);
        float offset = title >= 1 ? 0 : Mathf.Pow(2, -10 * title);
        ((RectTransform)drawTracks[6].transform).anchoredPosition = new Vector2(offset, 41 * offset) * 1.5f;
        float footer = BackOut(elapsed * 24 / 5);
        footerTracks[0].anchoredPosition = new Vector2(406, Mathf.LerpUnclamped(-70.5f, 67.5f, footer)) * 1.5f;
        footerTracks[1].anchoredPosition = new Vector2(360, Mathf.LerpUnclamped(-69.5f, 69.5f, footer)) * 1.5f;
        footerTracks[2].localScale = Vector3.one * (.7f * BackOut((elapsed * 24 - 2) / 5));
        float frames = (elapsed - .2f) * 24;
        for (int index = 0; index < mapTracks.Length; index += 3)
        {
            var image = (RectTransform)mapTracks[index].transform;
            mapTracks[index].alpha = QuadOut(frames / 6);
            mapTracks[index + 1].alpha = QuadOut((frames - 5) / 4);
            mapTracks[index + 2].alpha = QuadOut((frames - 6) / 3);
            float fall = landing.Evaluate(Mathf.Clamp01(frames / 7));
            image.anchoredPosition = new Vector2(34.5f, -111 + 38 * (1 - fall)) * 1.5f;
            float angle = frames < 4 ? QuadOut(frames / 4) : 1 - QuadOut((frames - 4) / 3);
            image.localRotation = Quaternion.Euler(0, 0, 2 * angle);
        }
    }

    /// <summary>Source ease type 5.</summary>
    /// <param name="t">Normalized time.</param>
    /// <returns>Quadratic output.</returns>
    private static float QuadOut(float t)
    {
        t = 1 - Mathf.Clamp01(t);

        return 1 - t * t;
    }

    /// <summary>Source ease type 26, shared by tab and button tracks.</summary>
    /// <param name="t">Normalized time.</param>
    /// <returns>Back-out progress including overshoot.</returns>
    private static float BackOut(float t)
    {
        t = Mathf.Clamp01(t) - 1;

        return 1 + t * t * (2.70158f * t + 1.70158f);
    }

    /// <summary>Send navigation or presentation confirmation.</summary>
    /// <param name="action">Requested transition.</param>
    /// <param name="area">Optional selected pool.</param>
    /// <returns>Whether the request was dispatched.</returns>
    private bool Request(RelicDrawAction action, int area = 0)
    {
        return Send(new ReqManorRelicDraw { action = action, revision = revision, pool = area });
    }

    /// <summary>Capture payment terms before the animation starts.</summary>
    /// <param name="action">Originating surface.</param>
    /// <param name="count">Attempt count.</param>
    /// <returns>Request with the original displayed terms.</returns>
    private ReqManorRelicDraw Order(RelicDrawAction action, int count)
    {
        return new ReqManorRelicDraw {
            action = action, count = count, revision = revision, pool = pool, price = quotes[count == 1 ? 0 : 1]
        };
    }

    /// <summary>Play only once the decoder has produced a texture.</summary>
    /// <param name="source">Prepared player.</param>
    private void OnPrepared(VideoPlayer source)
    {
        screen.texture = source.texture;
        screen.color = Color.white;
        source.Play();
        StartCoroutine(CheckPlayback(movieRequest));
    }

    /// <summary>Release a prepared decoder that stopped without a completion or error callback.</summary>
    /// <param name="request">The pending operation that owns this clip.</param>
    /// <returns>One clip duration of grace before checking for a silent stop.</returns>
    private IEnumerator CheckPlayback(ReqManorRelicDraw request)
    {
        yield return new WaitForSecondsRealtime((float)player.clip.length);
        while (ReferenceEquals(request, movieRequest) && player.isPlaying)
            yield return null;

        // Give the decoder its end-of-frame completion event before treating a stop as failure.
        yield return null;
        if (request != null && ReferenceEquals(request, movieRequest) && !player.isPlaying)
        {
            StopMovie();
            Warn(Excel.TEXT_RELIC_DRAW_VIDEO);
        }
    }

    /// <summary>Post one confirmed request after successful playback.</summary>
    /// <param name="source">Completed clip.</param>
    private void OnFinished(VideoPlayer source)
    {
        var request = movieRequest;
        StopMovie();
        if (request != null)
            Send(request);
    }

    /// <summary>Abort without spending tickets on a decoder failure.</summary>
    /// <param name="source">Failed decoder.</param>
    /// <param name="message">Decoder diagnostic.</param>
    private void OnFailure(VideoPlayer source, string message)
    {
        StopMovie();
        Debug.LogError(message);
        Warn(Excel.TEXT_RELIC_DRAW_VIDEO);
    }

    /// <summary>Release all three callbacks and the native movie texture.</summary>
    private void StopMovie()
    {
        movieRequest = null;
        player.prepareCompleted -= OnPrepared;
        player.loopPointReached -= OnFinished;
        player.errorReceived -= OnFailure;
        player.Stop();
        screen.texture = null;
        screen.gameObject.SetActive(false);
    }

    /// <summary>Play the source CommonItem transition independently of the next reveal.</summary>
    /// <param name="slot">Original single or batch slot.</param>
    /// <returns>Three four-frame segments of the inventory award.</returns>
    private IEnumerator ItemEntry(int slot)
    {
        float start = Time.unscaledTime;
        while (cells[slot].activeInHierarchy)
        {
            float tick = (Time.unscaledTime - start) * 7.5f;
            float width = tick < 1 ? Mathf.Lerp(.56f, 1.35f, QuadOut(tick))
                : tick < 2 ? Mathf.Lerp(1.35f, .9f, QuadOut(tick - 1)) : Mathf.Lerp(.9f, 1, QuadOut(tick - 2));
            float x = tick < 1 ? Mathf.Lerp(112, 163, QuadOut(tick))
                : tick < 2 ? Mathf.Lerp(163, 134, QuadOut(tick - 1)) : Mathf.Lerp(134, 140, QuadOut(tick - 2));
            frames[slot].transform.localScale = new Vector3(width, 1, 1);
            drops[slot].transform.localScale = new Vector3(width, 1, 1);
            counts[slot].rectTransform.anchoredPosition = new Vector2(x, -124) * 1.5f;
            if (tick >= 3)
                break;

            yield return null;
        }
    }

    /// <summary>Play the nested RewardPanel timeline after the underlying pixels are captured.</summary>
    /// <param name="popup">Current result overlay.</param>
    /// <param name="offset">First of four original graphics in the timeline.</param>
    /// <returns>Visible frames through the final title key.</returns>
    private IEnumerator RewardBanner(GrowthPopupBackdrop popup, int offset)
    {
        for (int i = 0; i < 4; i++)
            rewardTracks[offset + i].color = new Color(1, 1, 1, 0);

        while (popup.isActiveAndEnabled && !popup.IsReady())
            yield return null;

        float start = Time.unscaledTime;
        while (popup.isActiveAndEnabled)
        {
            float frame = (Time.unscaledTime - start) * 24;
            float body = QuadOut((frame - 2) / 6);
            var banner = rewardTracks[offset + 2];
            var title = rewardTracks[offset + 3];
            rewardTracks[offset].color = new Color(1, 1, 1, body);
            rewardTracks[offset + 1].color = rewardTracks[offset].color;
            banner.color = new Color(1, 1, 1, QuadOut(frame / 7));
            banner.transform.localScale = new Vector3(.1f + .9f * BackOut(frame / 7), 1, 1);
            title.color = new Color(1, 1, 1, BounceOut(Mathf.Clamp01((frame - 5) / 5)));
            title.transform.localScale = Vector3.one * BackOut((frame - 5) / 8);
            if (frame >= 13)
                break;

            yield return null;
        }
    }

    /// <summary>FGUI ease type 29.</summary>
    /// <param name="progress">Normalized sample time.</param>
    /// <returns>Interpolated title opacity.</returns>
    private static float BounceOut(float progress)
    {
        if (progress < 1 / 2.75f)
            return 7.5625f * progress * progress;
        if (progress < 2 / 2.75f)
            return 7.5625f * Mathf.Pow(progress - 1.5f / 2.75f, 2) + .75f;
        if (progress < 2.5f / 2.75f)
            return 7.5625f * Mathf.Pow(progress - 2.25f / 2.75f, 2) + .9375f;

        return 7.5625f * Mathf.Pow(progress - 2.625f / 2.75f, 2) + .984375f;
    }

    /// <summary>Resume the queue only after each new relic card has been acknowledged.</summary>
    /// <param name="results">Awards in original draw order.</param>
    /// <returns>Page-owned reveal sequence.</returns>
    private IEnumerator Reveal(List<RelicDrawResult> results)
    {
        while (!rewards.IsReady())
            yield return null;

        for (int i = 0; i < results.Count; i++)
        {
            int slot = results.Count == 1 ? 0 : i + 1;
            var row = results[i];
            bool whole = row.relicId > 0;
            bool piece = fragments.TryGetValue(row.itemId, out int quality);
            var icon = art[whole ? row.relicId : row.itemId];
            drops[slot].sprite = icon;
            frames[slot].enabled = !whole;
            if (!whole)
            {
                int tier = piece ? quality + 2 : row.itemId == 190001 ? 4 : row.itemId == 190003 ? 2 : 3;
                frames[slot].sprite = borders[tier - 2];
            }

            counts[slot].text = whole ? string.Empty : row.amount.ToString();
            tags[slot].text = !piece ? string.Empty : CommonText.Get(row.duplicateId > 0
                ? Excel.TEXT_RELIC_DRAW_TURN : Excel.TEXT_RELIC_DRAW_PIECE);
            var cell = cells[slot];
            cell.SetActive(true);
            if (whole)
                drops[slot].transform.localScale = Vector3.one * 1.2f;
            else
                StartCoroutine(ItemEntry(slot));

            if (!fast)
                yield return new WaitForSecondsRealtime(.2f);

            if (!whole)
                continue;

            var definition = Excel.relicDefinitionConfig[row.relicId];
            glows[slot * 3 + definition.Quality].Play();
            newFrame.sprite = newFrames[definition.Quality];
            newIcon.sprite = icon;
            newName.text = CommonText.Get(definition.NameTextID);
            var level = Excel.relicLevelConfig[row.relicId * 1000];
            newBonus.text = string.Empty;
            for (int j = 0; j < level.AttributeIDs.Count; j++)
            {
                if (j > 0)
                    newBonus.text += "  ";

                newBonus.text += UIRelicAlbum.AttributeText(level.AttributeIDs[j], level.AttributeValues[j]);
            }

            Present(acquired);
            StartCoroutine(RewardBanner(acquired, 4));
            while (acquired.gameObject.activeSelf)
                yield return null;
        }

        hurry.gameObject.SetActive(false);
        dismiss.interactable = true;
        draws[4].gameObject.SetActive(true);
        draws[5].gameObject.SetActive(true);
    }

    /// <summary>Keep the source-stage header and footer inside the device bounds.</summary>
    private void LateUpdate()
    {
        var size = safe.rect.size;
        if (size == bounds || size.x <= 0 || size.y <= 0)
            return;

        bounds = size;
        float width = size.x / 1080;
        float fit = Mathf.Min(width, size.y / 2340);
        foreach (var panel in panels)
            panel.localScale = Vector3.one * fit;

    }
}
