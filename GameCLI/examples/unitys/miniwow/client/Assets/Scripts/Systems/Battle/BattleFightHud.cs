using System.Linq;
using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Projects the three lane overlays and independent Boss, member and route-result UI clocks.</summary>
public sealed class BattleFightHud : MonoBehaviour
{
    /// <summary>Lanes for this battle presentation.</summary>
    [SerializeField]
    private GameObject lanes;

    /// <summary>Warnings for this battle presentation.</summary>
    [SerializeField]
    private GameObject[] warnings;

    /// <summary>Warning text for this battle presentation.</summary>
    [SerializeField]
    private Text[] warningText;

    /// <summary>Boss names for this battle presentation.</summary>
    [SerializeField]
    private Text[] bossNames;

    /// <summary>Boss announcement for this battle presentation.</summary>
    [SerializeField]
    private SkeletonDataAsset bossAnnouncement;

    /// <summary>Source skeleton world units converted to native canvas units before SkeletonGraphic's mesh multiplier.</summary>
    [SerializeField]
    private float bossAnnouncementCanvasScale;

    /// <summary>Spine material for this battle presentation.</summary>
    [SerializeField]
    private Material spineMaterial;

    /// <summary>Boss bars for this battle presentation.</summary>
    [SerializeField]
    private GameObject[] bossBars;

    /// <summary>Original large Boss components with independent immediate and trailing health layers.</summary>
    [SerializeField]
    private BattleBossHealthIndicator[] bossMeters;

    /// <summary>Original dynamic-font Boss titles using the shared native source renderer.</summary>
    [SerializeField]
    private BattleDynamicText[] bossTitles;

    /// <summary>Lane ends for this battle presentation.</summary>
    [SerializeField]
    private GameObject[] laneEnds;

    /// <summary>Existing route-ending shades fitted to their live room before they cover the attribute layer.</summary>
    [SerializeField]
    private RectTransform[] laneShades;

    /// <summary>Seals for this battle presentation.</summary>
    [SerializeField]
    private Image[] seals;

    /// <summary>Native source route-overlay clips bound to each existing row hierarchy.</summary>
    [SerializeField]
    private AnimationClip[] laneOutcomeClips;

    /// <summary>Source Boss HUD alpha transition, independent of battle playback speed.</summary>
    [SerializeField]
    private AnimationClip bossRevealClip;

    /// <summary>Original victory seal dimensions in authored canvas units.</summary>
    [SerializeField]
    private Vector2 winSealSize;

    /// <summary>Original defeat seal dimensions in authored canvas units.</summary>
    [SerializeField]
    private Vector2 lossSealSize;

    /// <summary>Original victory seal center relation to its route viewport.</summary>
    [SerializeField]
    private Vector2 winSealOffset;

    /// <summary>Original defeat seal center relation to its route viewport.</summary>
    [SerializeField]
    private Vector2 lossSealOffset;

    /// <summary>Defeat for this battle presentation.</summary>
    [SerializeField]
    private Sprite defeat;

    /// <summary>Per-route hero detail panels.</summary>
    [SerializeField]
    private GameObject[] routeDetails;

    /// <summary>Original member HUD items in visible lane and attacker order.</summary>
    [SerializeField]
    private BattleMemberHud[] routeMembers;

    /// <summary>Original team headings hidden while their source detail drawer is visible.</summary>
    [SerializeField]
    private GameObject[] routeHeadings;

    /// <summary>Actual frozen occupancy used only to fit the original complete HUD blocks into a short viewport.</summary>
    private readonly int[] routeMemberCounts = new int[3];

    /// <summary>Original hero detail drawer control.</summary>
    [SerializeField]
    private Button detailToggle;

    /// <summary>Initial detail display elapsed time.</summary>
    private float detailTime;

    /// <summary>Whether the player has explicitly changed the detail drawer.</summary>
    private bool detailManual;

    /// <summary>Boss time for this battle presentation.</summary>
    private readonly float[] bossTime = new float[3];

    /// <summary>UI clock captured synchronously by the original next-fight notification.</summary>
    private readonly double[] bossStartUi = new double[3];

    /// <summary>Route transitions that have received their source exit notification.</summary>
    private readonly bool[] laneOutcomeStarted = new bool[3];

    /// <summary>Independent UI ages of the native route-result transitions.</summary>
    private readonly float[] laneOutcomeTime = new float[3];

    /// <summary>UI clock captured synchronously by the source team-end notification.</summary>
    private readonly double[] laneOutcomeStartUi = new double[3];

    /// <summary>Portrait keys for this battle presentation.</summary>
    [SerializeField]
    private int[] portraitKeys;

    /// <summary>Original static MVP body icons, including native transparent padding.</summary>
    [SerializeField]
    private Sprite[] bodyPortraits;

    /// <summary>Source image dimensions before loader scaling.</summary>
    [SerializeField]
    private Vector2[] bodySizes;

    /// <summary>Initializes this battle's independent UI and binds its frozen party.</summary>
    /// <param name="report">Current frozen report, shared read-only with other page projections.</param>
    internal void Initialize(FightReport report)
    {
        detailToggle.onClick.AddListener(ToggleDetails);
        lanes.SetActive(false);
        for (int index = 0; index < 3; index++)
        {
            warningText[index].text = CommonText.Get(Config.Excel.TEXT_FIGHT_BOSS_ALERT);
            bossNames[index].text = CommonText.Get(Config.Excel.TEXT_FIGHT_BOSS_NAME);
            warnings[index].SetActive(false);
            bossBars[index].SetActive(false);
            laneEnds[index].SetActive(false);
            laneOutcomeStarted[index] = false;
            laneOutcomeTime[index] = 0;
            laneOutcomeStartUi[index] = 0;
            bossStartUi[index] = 0;
            bossTime[index] = 0;
        }
        BindParty(report);
    }

    /// <summary>Projects only the member HUD from this report's actual participants.</summary>
    /// <param name="report">Frozen party in its actual display order.</param>
    internal void BindParty(FightReport report)
    {
        var ordered = report.formation.OrderBy(lane => lane.displayOrder).ToArray();
        for (int lane = 0; lane < ordered.Length; lane++)
        {
            var roster = ordered[lane].GetMembers();
            routeMemberCounts[lane] = roster.Length;
            for (int slot = 0; slot < 5; slot++)
            {
                int index = lane * 5 + slot;
                if (slot < roster.Length)
                {
                    int portrait = Array.IndexOf(portraitKeys, roster[slot].modelId);
                    routeMembers[index].Bind(roster[slot], bodyPortraits[portrait], bodySizes[portrait],
                        CommonText.Get(Config.Excel.blacksmithHeroConfig[roster[slot].modelId].NameTextID), slot == 0);
                }
                else
                    routeMembers[index].Clear();
            }
        }
    }

    /// <summary>Shows the live-room stage and starts the original member entrance tracks.</summary>
    internal void Show()
    {
        lanes.SetActive(true);
        SetHeroDetails(true);
        for (int index = 0; index < routeMembers.Length; index++)
            routeMembers[index].Begin(index % 5);
    }

    /// <summary>Hides the live-room stage before settlement.</summary>
    internal void Hide()
    {
        lanes.SetActive(false);
    }

    /// <summary>Retires independent UI tweens and this instance's button listener.</summary>
    internal void Close()
    {
        StopBossHealth();
        detailToggle.onClick.RemoveListener(ToggleDetails);
    }

    /// <summary>Keeps each original announcement, Boss meter and outcome in its displayed room.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="surface">Actual camera strip owned by the fight widget.</param>
    internal void FitBattleLane(int index, RectTransform surface)
    {
        var overlay = (RectTransform)bossBars[index].transform.parent;
        overlay.SetParent(surface, false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        var ending = (RectTransform)laneEnds[index].transform;
        ending.SetParent(lanes.transform, false);
        ending.anchorMin = ending.anchorMax = new Vector2(.5f, .5f);
        ending.pivot = new Vector2(.5f, .5f);
        ending.localScale = Vector3.one;
        ending.sizeDelta = surface.rect.size;
        ending.position = surface.TransformPoint(surface.rect.center);
        var shade = laneShades[index];
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = shade.offsetMax = Vector2.zero;
        var detail = (RectTransform)routeDetails[index].transform;
        detail.SetParent(overlay, false);
        detail.anchorMin = detail.anchorMax = new Vector2(0, 1);
        detail.pivot = new Vector2(0, 1);
        detail.anchoredPosition = new Vector2(0, -6);
        detail.sizeDelta = new Vector2(283.5f, surface.rect.height - 58.5f);
        float contentHeight = 128.7f + Mathf.Max(0, routeMemberCounts[index] - 1) * 93f;
        detail.localScale = Vector3.one * Mathf.Min(1f, (surface.rect.height - 6f) / contentHeight);
    }

    /// <summary>Places the original detail control wholly inside the real safe viewport.</summary>
    /// <param name="safe">Safe rectangle in the full-screen widget coordinate space.</param>
    internal void FitBattleControls(Rect safe)
    {
        var viewport = (RectTransform)lanes.transform;
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        var button = (RectTransform)detailToggle.transform;
        button.anchorMin = button.anchorMax = new Vector2(.5f, .5f);
        button.localPosition = new Vector3(safe.xMin + 80, safe.yMin + 83);
    }

    /// <summary>Starts the original Boss UI notification in the same frame as encounter selection.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="boss">Whether this source encounter supplies a Boss announcement.</param>
    internal void BeginEncounter(int index, bool boss)
    {
        if (!boss)
            return;

        bossStartUi[index] = Time.unscaledTimeAsDouble;
        bossTime[index] = 0;
        warnings[index].SetActive(true);
        var banner = SkeletonGraphic.NewSkeletonGraphicGameObject(bossAnnouncement,
            warnings[index].transform, spineMaterial);
        banner.raycastTarget = false;
        banner.UnscaledTime = true;
        banner.timeScale = 1;
        banner.transform.localPosition = Vector3.zero;
        banner.transform.localRotation = Quaternion.identity;
        banner.transform.localScale = Vector3.one
            * (bossAnnouncementCanvasScale / banner.canvas.referencePixelsPerUnit);
        banner.AnimationState.SetAnimation(0, BattlePassageAnimationNames.animation, false);
        banner.Update(0);
    }

    /// <summary>Receives original Boss attachment and attribute changes synchronously from the current lane.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="current">Authoritative consumed health.</param>
    /// <param name="maximum">Frozen report ceiling.</param>
    /// <param name="attaching">Whether this is the source initial Boss binding.</param>
    internal void UpdateBossHealth(int index, int current, int maximum, bool attaching)
    {
        if (attaching)
        {
            bossTitles[index].SetText(bossNames[index].text);
            bossMeters[index].Attach(current, maximum);
        }
        else
            bossMeters[index].ChangeHealth(current, maximum);
    }

    /// <summary>Retires the page-owned Boss UI tweens before deferred scene or widget destruction.</summary>
    internal void StopBossHealth()
    {
        foreach (var meter in bossMeters)
            meter.Stop();
    }

    /// <summary>Receives the source team-end notification before any later frame polls the room.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="won">Actual frozen route result.</param>
    internal void EndRoute(int index, bool won)
    {
        if (!won)
            seals[index].sprite = defeat;
        seals[index].rectTransform.sizeDelta = won ? winSealSize : lossSealSize;
        seals[index].rectTransform.anchoredPosition = won ? winSealOffset : lossSealOffset;
        laneOutcomeStarted[index] = true;
        laneOutcomeTime[index] = 0;
        laneOutcomeStartUi[index] = Time.unscaledTimeAsDouble;
        laneEnds[index].SetActive(true);
        laneOutcomeClips[index].SampleAnimation(laneEnds[index], 0);
    }

    /// <summary>Samples source notifications on their original independent UI clock.</summary>
    /// <param name="i">Visible lane index.</param>
    /// <param name="room">Live room for this lane.</param>
    /// <param name="elapsed">Elapsed UI time independent of the lane playback multiplier.</param>
    internal void UpdateRoom(int i, BattleLaneView room, float elapsed)
    {
        for (int slot = 0; slot < 5; slot++)
            routeMembers[i * 5 + slot].Tick(room, elapsed);
        if (i == 0)
        {
            detailTime += elapsed;
            if (!detailManual && detailTime >= 4f)
                SetHeroDetails(false);
        }
        if (room.bossPresent)
        {
            bossMeters[i].Tick();
            bossTime[i] = (float)(Time.unscaledTimeAsDouble - bossStartUi[i]);
            warnings[i].SetActive(bossTime[i] < 1.5f);
            bossBars[i].SetActive(bossTime[i] >= 1.5f);
            if (bossTime[i] >= 1.5f)
                bossRevealClip.SampleAnimation(bossBars[i], Mathf.Min(bossTime[i] - 1.5f, bossRevealClip.length));
        }
        if (laneOutcomeStarted[i])
        {
            laneOutcomeTime[i] = (float)(Time.unscaledTimeAsDouble - laneOutcomeStartUi[i]);
            laneOutcomeClips[i].SampleAnimation(laneEnds[i],
                Mathf.Min(laneOutcomeTime[i], laneOutcomeClips[i].length));
        }
    }

    /// <summary>Toggles the real per-route participant and health details.</summary>
    private void ToggleDetails()
    {
        detailManual = true;
        bool visible = !routeDetails[0].activeSelf;
        SetHeroDetails(visible);
    }

    /// <summary>Applies the original detail controller's inverse team-heading visibility.</summary>
    /// <param name="visible">Whether individual member details are expanded.</param>
    private void SetHeroDetails(bool visible)
    {
        foreach (var detail in routeDetails)
            detail.SetActive(visible);
        foreach (var heading in routeHeadings)
            heading.SetActive(!visible);
    }

}
