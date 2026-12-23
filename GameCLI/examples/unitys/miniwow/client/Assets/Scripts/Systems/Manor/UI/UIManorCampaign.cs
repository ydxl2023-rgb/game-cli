using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Pages owned by the offline campaign.</summary>
public enum CampaignPage
{
    /// <summary>Configured stages.</summary>
    Main,
    /// <summary>Current squad.</summary>
    Party,
    /// <summary>Hero selection.</summary>
    Adjust,
    /// <summary>Timed challenge.</summary>
    Confirm,
    /// <summary>History.</summary>
    Reports,
    /// <summary>Kill summary.</summary>
    Result,
    /// <summary>Granted items.</summary>
    Reward,
    /// <summary>Live or recorded combat.</summary>
    Battle
}

/// <summary>Decisions routed to the manor owner.</summary>
public enum CampaignControl
{
    /// <summary>Return to the previous page.</summary>
    Close,
    /// <summary>Inspect or create the team.</summary>
    Party,
    /// <summary>Edit the formation.</summary>
    Adjust,
    /// <summary>Apply the formation.</summary>
    Save,
    /// <summary>Request a challenge.</summary>
    Challenge,
    /// <summary>Commit an accepted challenge.</summary>
    Confirm,
    /// <summary>Leave the party.</summary>
    Leave,
    /// <summary>Inspect the record list.</summary>
    Reports,
    /// <summary>Watch a frozen attempt.</summary>
    Replay,
    /// <summary>Collect a pending reward.</summary>
    Claim,
    /// <summary>Inspect stage benefits.</summary>
    Attributes,
    /// <summary>Conclude playback.</summary>
    Finish,
    /// <summary>Change playback rate.</summary>
    Speed
}

/// <summary>Player intent against one displayed campaign revision.</summary>
public sealed class ReqManorCampaign : UIRequestEvent
{
    /// <summary>Page that owned the button.</summary>
    public CampaignPage page { get; set; }

    /// <summary>Requested operation.</summary>
    public CampaignControl control { get; set; }

    /// <summary>Revision used for this operation.</summary>
    public long revision { get; set; }

    /// <summary>Stage or record identity.</summary>
    public long id { get; set; }

    /// <summary>Draft sent only on explicit save.</summary>
    public int[] heroes { get; set; }
}

/// <summary>Owned hero offered for deployment.</summary>
public sealed class CampaignHeroView
{
    /// <summary>Hero definition.</summary>
    public int id { get; set; }

    /// <summary>Personal combat power.</summary>
    public long power { get; set; }

    /// <summary>Actual level.</summary>
    public int level { get; set; }

    /// <summary>Actual star rank.</summary>
    public int star { get; set; } = 1;
}

/// <summary>One recorded challenge summary.</summary>
public sealed class CampaignReportView
{
    /// <summary>Replay identity.</summary>
    public long id { get; set; }

    /// <summary>Recorded stage.</summary>
    public int stageId { get; set; }

    /// <summary>Recorded outcome.</summary>
    public bool win { get; set; }

    /// <summary>Defeated enemy count.</summary>
    public int kills { get; set; }
}

/// <summary>Read-only projection supplied by the owning system.</summary>
public sealed class ManorCampaignView
{
    /// <summary>Active source panel.</summary>
    public CampaignPage page { get; set; }

    /// <summary>Submitted revision.</summary>
    public long revision { get; set; }

    /// <summary>Current stage.</summary>
    public int currentId { get; set; }

    /// <summary>Claim receipts.</summary>
    public int[] claimed { get; set; } = Array.Empty<int>();

    /// <summary>Victories.</summary>
    public int[] cleared { get; set; } = Array.Empty<int>();

    /// <summary>Saved formation.</summary>
    public int[] heroes { get; set; } = Array.Empty<int>();

    /// <summary>Owned roster.</summary>
    public CampaignHeroView[] roster { get; set; } = Array.Empty<CampaignHeroView>();

    /// <summary>Newest reports first.</summary>
    public CampaignReportView[] reports { get; set; } = Array.Empty<CampaignReportView>();

    /// <summary>Result currently displayed.</summary>
    public CampaignReportView result { get; set; }

    /// <summary>Remaining confirmation time.</summary>
    public int seconds { get; set; }

    /// <summary>Just collected stage.</summary>
    public int rewardId { get; set; }

    /// <summary>Captain name.</summary>
    public string playerName { get; set; }

    /// <summary>Captain sprite path.</summary>
    public string avatar { get; set; }

    /// <summary>Configured help allowance.</summary>
    public int helpLimit { get; set; }

    /// <summary>Configured party capacity.</summary>
    public int playerLimit { get; set; }

    /// <summary>Authoritative playback input.</summary>
    public FightReport battle { get; set; }

    /// <summary>Current playback rate preference.</summary>
    public bool speedup { get; set; }
}

/// <summary>Original stage list, team, formation and recorded battle overlays.</summary>
[Config("Assets/Data/Widgets/Manor/UIManorCampaign.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed partial class UIManorCampaign : UIWidget<VMManorCampaign>
{
    /// <summary>Original panels in page order.</summary>
    [SerializeField]
    private GameObject[] pages;

    /// <summary>Source buttons with explicit page routing.</summary>
    [SerializeField]
    private Button[] actions;

    /// <summary>Summary and history captions.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Virtual source list.</summary>
    [SerializeField]
    private FancyView stages;

    /// <summary>Empty record presentation.</summary>
    [SerializeField]
    private GameObject empty;

    /// <summary>Team departure confirmation.</summary>
    [SerializeField]
    private GameObject departure;

    /// <summary>Stage bonus overview.</summary>
    [SerializeField]
    private GameObject bonuses;

    /// <summary>Original feedback strip.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Configured award identities.</summary>
    [SerializeField]
    private int[] rewardIds;

    /// <summary>Ordered quality art.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Ordered item art.</summary>
    [SerializeField]
    private Sprite[] icons;

    /// <summary>Granted reward frames and icons.</summary>
    [SerializeField]
    private Image[] prizes;

    /// <summary>Granted reward amounts.</summary>
    [SerializeField]
    private Text[] quantities;

    /// <summary>Bonus identifiers.</summary>
    [SerializeField]
    private int[] attributeIds;

    /// <summary>Existing default captain portrait from the local profile catalog.</summary>
    [SerializeField]
    private string defaultAvatar;

    /// <summary>Reward panel banner, plates and title.</summary>
    [SerializeField]
    private CanvasGroup[] awardLayers;

    /// <summary>Confirmation window, buttons and caption.</summary>
    [SerializeField]
    private CanvasGroup[] leaveLayers;

    /// <summary>Original sliding reveal at the start of a lane.</summary>
    [SerializeField]
    private Image mask;

    /// <summary>Total bonuses by source attribute.</summary>
    [SerializeField]
    private Text[] totals;

    /// <summary>Report defeat and victory badges.</summary>
    [SerializeField]
    private string[] stamps;

    /// <summary>Outcome panels in win then defeat order.</summary>
    [SerializeField]
    private GameObject[] outcomes;

    /// <summary>Live battle projector.</summary>
    [SerializeField]
    private ManorCampaignPlayback playback;

    /// <summary>Speed toggle image.</summary>
    [SerializeField]
    private Image speed;

    /// <summary>Playback mode icons.</summary>
    [SerializeField]
    private Sprite[] speeds;

    /// <summary>Last visible immutable input.</summary>
    private ManorCampaignView state;

    /// <summary>Sprite cache references owned by the campaign window.</summary>
    private readonly Dictionary<string, UIAsset> prepared = new Dictionary<string, UIAsset>();

    /// <summary>Return prepared artwork when this non-cached page is discarded.</summary>
    /// <param name="model">Model being released by the widget system.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model))
            ReleasePrepared();

        base.Unref(model);
    }

    /// <summary>Release player input and in-flight playback.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        playback.Close();
        foreach (var action in actions.Concat(filters).Concat(removals))
            action.onClick.RemoveAllListeners();

        ReleasePrepared();
        state = null;
        base.Deactive();
    }

    /// <summary>Show a localized rejection without discarding the current page.</summary>
    /// <param name="message">Translated reason.</param>
    public void ShowTip(string message)
    {
        notice.Show(message);
    }

    /// <summary>Refresh the current projection without restarting a running report.</summary>
    /// <param name="next">Current campaign snapshot.</param>
    public void Invalidate(ManorCampaignView next)
    {
        if (state == null)
            PrepareCampaignArt(next);

        bool changed = state == null || next.page != state.page;
        if (changed)
        {
            StopAllCoroutines();
            if (state?.page == CampaignPage.Battle)
                playback.Close();
        }

        state = next;
        if (changed)
        {
            for (int i = 0; i < pages.Length; i++)
                pages[i].SetActive(i == (int)next.page);

            bonuses.SetActive(false);
            departure.SetActive(false);
        }

        switch (state.page)
        {
            case CampaignPage.Main:
                FillStages();
                break;
            case CampaignPage.Party:
                labels[1].text = PlayerName();
                labels[2].text = string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_CURRENT), Title(state.currentId));
                vm.Captain = Avatar();
                break;
            case CampaignPage.Adjust:
                if (changed)
                    BeginDraft();
                break;
            case CampaignPage.Confirm:
                labels[3].text = state.seconds.ToString();
                break;
            case CampaignPage.Reports:
                ShowRecords();
                break;
            case CampaignPage.Result:
                ShowResult(state.result);
                break;
            case CampaignPage.Reward:
                ShowGranted();
                if (changed)
                    StartCoroutine(AnimateAward());
                break;
            case CampaignPage.Battle:
                speed.sprite = speeds[state.speedup ? 1 : 0];
                if (changed)
                {
                    Canvas.ForceUpdateCanvases();
                    StartCoroutine(Reveal());
                    labels[8].text = string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_TEAM), 1);
                    labels[9].text = state.battle.formation[0].GetMembers().Sum(m => (long)m.power).ToString();
                    long receipt = state.result.id;
                    if (!playback.Play(state.battle, state.speedup, () => Submit(CampaignControl.Finish, receipt)))
                        ShowTip(CommonText.Get(Excel.TEXT_CAMPAIGN_REJECT));
                }
                else
                    playback.SetSpeed(state.speedup);
                break;
        }
    }

    /// <summary>Connect only authored buttons and templates.</summary>
    /// <returns>Whether the input surface was registered.</returns>
    protected override bool Bind()
    {
        vm.Records = new VList<VMManorCampaignRecord>();
        vm.Heroes = new VList<VMArenaHero>();
        foreach (var action in actions)
            action.onClick.AddListener(() => Route(action.name));

        for (int i = 0; i < filters.Length; i++)
        {
            int index = i;
            filters[i].onClick.AddListener(() => Filter(index));
        }

        for (int i = 0; i < removals.Length; i++)
        {
            int index = i;
            removals[i].onClick.AddListener(() => Toggle(draft[index]));
        }

        return true;
    }

    /// <summary>Release each successful campaign acquisition exactly once.</summary>
    private void ReleasePrepared()
    {
        foreach (var asset in prepared.Values)
            UIResourceManager.GetSingleton().Release(asset);

        prepared.Clear();
    }

    /// <summary>Open the same sprite paths used by SyncSprite before revealing the roster and results.</summary>
    /// <param name="view">Owned roster for this visit.</param>
    private void PrepareCampaignArt(ManorCampaignView view)
    {
        var paths = view.roster.Select(hero => Excel.heroGrowthConfig[hero.id].Portrait)
            .Concat(cards).Concat(ribbons).Concat(trades).Concat(stars).Concat(stamps).Append(defaultAvatar);
        foreach (string path in paths.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct())
        {
            string address = path.ToLowerInvariant();

            UIResourceManager.GetSingleton().LoadAsync<Sprite>(address, sprite =>
            {
                var resources = UIResourceManager.GetSingleton();
                var asset = resources.GetLoadedAsset(address, sprite);
                if (asset != null && this && vm && isActiveAndEnabled && !prepared.ContainsKey(address))
                    prepared.Add(address, asset);
                else
                    resources.Release(asset);
            });
        }
    }

    /// <summary>Reproduce the original RewardPanel entrance at its authored 24 fps key times.</summary>
    /// <returns>Frame waits until the title settles.</returns>
    private System.Collections.IEnumerator AnimateAward()
    {
        float start = Time.unscaledTime;
        while (true)
        {
            float time = Time.unscaledTime - start;
            float banner = Mathf.Clamp01(time * 24f / 7f);
            float title = Mathf.Clamp01((time - 5f / 24f) * 3f);
            float panel = Mathf.Clamp01((time - 2f / 24f) * 4f);
            awardLayers[0].alpha = banner * (2 - banner);
            awardLayers[0].transform.localScale = new Vector3(.1f + .9f * BackOut(banner), 1, 1);
            awardLayers[1].alpha = panel * (2 - panel);
            awardLayers[2].alpha = awardLayers[1].alpha;
            awardLayers[3].alpha = Mathf.Clamp01((time - 5f / 24f) * 24f / 5f);
            awardLayers[3].transform.localScale = Vector3.one * BackOut(title);
            if (title >= 1)
                yield break;

            yield return null;
        }
    }

    /// <summary>Animate the original two-button exit confirmation.</summary>
    /// <returns>Frame waits through the last content fade.</returns>
    private System.Collections.IEnumerator AnimateLeave()
    {
        float start = Time.unscaledTime;
        while (true)
        {
            float time = Time.unscaledTime - start;
            float window = BackOut(Mathf.Clamp01(time * 24f / 7f));
            float button = BackOut(Mathf.Clamp01((time - 4f / 24f) * 4f));
            float caption = Mathf.Clamp01((time - 5f / 24f) * 4f);
            leaveLayers[0].transform.localScale = Vector3.one * window;
            leaveLayers[1].transform.localScale = Vector3.one * window;
            leaveLayers[2].transform.localScale = Vector3.one * (.8f * button);
            leaveLayers[3].transform.localScale = Vector3.one * (.8f * button);
            leaveLayers[4].alpha = caption * (2 - caption);
            if (caption >= 1)
                yield break;

            yield return null;
        }
    }

    /// <summary>Use the same source easing as the hero reward panel.</summary>
    /// <param name="t">Normalized frame time.</param>
    /// <returns>Scale multiplier.</returns>
    private static float BackOut(float t)
    {
        float value = t - 1f;

        return 1f + value * value * (2.70158f * value + 1.70158f);
    }

    /// <summary>Mirror the source three-second quadratic reveal and half-second fade.</summary>
    /// <returns>Frame waits until the mask leaves the visible strip.</returns>
    private System.Collections.IEnumerator Reveal()
    {
        mask.gameObject.SetActive(true);
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 3)
        {
            float t = Time.unscaledTime - start;
            float offset = Mathf.Lerp(-88, 735, t / 3 * (2 - t / 3));
            mask.rectTransform.anchoredPosition = Vector2.right * (offset * 1.5f);
            mask.color = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01((2 - t) * 2), 2));
            yield return null;
        }

        mask.gameObject.SetActive(false);
    }

    /// <summary>Resolve the captain without inventing other members.</summary>
    /// <returns>Visible player name.</returns>
    private string PlayerName()
    {
        return string.IsNullOrEmpty(state.playerName) ? CommonText.Get(Excel.TEXT_CAMPAIGN_PERSONAL) : state.playerName;
    }

    /// <summary>Resolve the original local avatar.</summary>
    /// <returns>Native sprite path.</returns>
    private string Avatar()
    {
        return string.IsNullOrEmpty(state.avatar) ? defaultAvatar : state.avatar;
    }

    /// <summary>Resolve a stage name.</summary>
    /// <param name="id">Configured stage.</param>
    /// <returns>Localized title.</returns>
    private static string Title(int id)
    {
        return UIManorCampaignStage.Localize(Excel.manorCampaignConfig[id].Name);
    }

    /// <summary>Use the source display limit and select the earliest unclaimed clear.</summary>
    private void FillStages()
    {
        labels[0].text = string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_HELP), state.helpLimit, state.helpLimit);
        var current = Excel.manorCampaignConfig[state.currentId];
        int count = current.MaxWarLevelID > 0 ? current.MaxWarLevelID : state.currentId + 20;
        int focus = -1;
        int cursor = 0;
        var rows = new List<VMManorCampaignStage>();
        foreach (var row in Excel.manorCampaignConfig.Values.OrderBy(r => r.ID).Take(count))
        {
            int id = row.ID;
            bool paid = state.claimed.Contains(id);
            bool due = !paid && state.cleared.Contains(id);
            bool available = id == state.currentId && !paid && !due;
            if (id == state.currentId)
                cursor = rows.Count;

            if (due && focus < 0)
                focus = rows.Count;

            var item = new VMManorCampaignStage
            {
                index = rows.Count,
                stageId = id,
                Received = paid,
                Pending = due,
                Available = available,
                Locked = !paid && !due && !available,
                ClaimClick = button => Submit(CampaignControl.Claim, id),
                ChallengeClick = button => Submit(CampaignControl.Party, id),
                icons = row.RewardItemIDs.Select(key => icons[Array.IndexOf(rewardIds, key)]).ToArray(),
                borders = row.RewardItemIDs.Select(key => borders[Array.IndexOf(rewardIds, key)]).ToArray(),
                benefit = row.AttributeIDs.Count == 0 ? "" : Benefit(row.AttributeIDs[0], row.AttributeValues[0])
            };

            rows.Add(item);
        }

        vm.Stages = new VList<VMManorCampaignStage>(rows);
        stages.JumpTo(focus < 0 ? cursor : focus, Alignment.Upper);
    }

    /// <summary>Apply the source absolute or percentage precision.</summary>
    /// <param name="id">Attribute definition.</param>
    /// <param name="value">Accumulated value.</param>
    /// <returns>Formatted effect.</returns>
    private string Benefit(int id, int value)
    {
        var definition = Excel.manorCampaignAttributeConfig[id];
        string label = UIManorCampaignStage.Localize(definition.Name);
        string amount = definition.DataType != 0 ? (value / 100.0).ToString("F2") + "%" : value.ToString();

        return string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_BONUS), label, amount);
    }

    /// <summary>Show exactly the configured awards after a successful receipt.</summary>
    private void ShowGranted()
    {
        var row = Excel.manorCampaignConfig[state.rewardId];
        for (int i = 0; i < quantities.Length; i++)
        {
            int key = Array.IndexOf(rewardIds, row.RewardItemIDs[i]);
            prizes[i * 2].sprite = borders[key];
            prizes[i * 2 + 1].sprite = icons[key];
            quantities[i].text = row.RewardAmounts[i].ToString();
        }
    }

    /// <summary>Keep the record identifier independent from ordering.</summary>
    private void ShowRecords()
    {
        vm.Records.Clear();
        empty.SetActive(state.reports.Length == 0);
        foreach (var r in state.reports)
        {
            vm.Records.Add(new VMManorCampaignRecord
            {
                Player = PlayerName(),
                Avatar = Avatar(),
                Stamp = stamps[r.win ? 1 : 0],
                Detail = string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_RECORD), Title(r.stageId), r.kills),
                ReplayClick = button => Submit(CampaignControl.Replay, r.id)
            });
        }
    }

    /// <summary>Show the frozen kills without consulting current hero power.</summary>
    /// <param name="result">Recorded summary.</param>
    private void ShowResult(CampaignReportView result)
    {
        outcomes[0].SetActive(result.win);
        outcomes[1].SetActive(!result.win);
        vm.Participant = Avatar();
        labels[4].text = PlayerName();
        labels[5].text = result.kills.ToString();
        labels[6].text = string.Format(CommonText.Get(Excel.TEXT_CAMPAIGN_TOTAL),
            result.win ? "#4fec18" : "#ff2b2b", result.kills, Excel.manorCampaignConfig[result.stageId].Kill);
    }

    /// <summary>Translate authored button names into page-local or business actions.</summary>
    /// <param name="key">Original control name.</param>
    private void Route(string key)
    {
        switch (key)
        {
            case "deployBtn":
                Submit(CampaignControl.Adjust);
                break;
            case "totalAttrBtn":
                for (int i = 0; i < totals.Length; i++)
                {
                    int value = 0;
                    foreach (int id in state.cleared)
                    {
                        var row = Excel.manorCampaignConfig[id];
                        int index = row.AttributeIDs.IndexOf(attributeIds[i]);
                        if (index >= 0)
                            value += row.AttributeValues[index];
                    }

                    totals[i].text = Benefit(attributeIds[i], value);
                }

                bonuses.SetActive(true);
                break;
            case "hideBonuses":
                bonuses.SetActive(false);
                break;
            case "checkTeamBtn":
                Submit(CampaignControl.Party, state.currentId);
                break;
            case "leaveBtn":
                labels[7].text = CommonText.Get(Excel.TEXT_CAMPAIGN_LEAVE);
                departure.SetActive(true);
                StartCoroutine(AnimateLeave());
                break;
            case "inviteBtn":
                ShowTip(CommonText.Get(Excel.TEXT_CAMPAIGN_OFFLINE));
                break;
            case "btnCancel":
                StopAllCoroutines();
                departure.SetActive(false);
                break;
            case "btnConfirm":
                StopAllCoroutines();
                departure.SetActive(false);
                Submit(CampaignControl.Leave);
                break;
            case "reportBtn":
                Submit(CampaignControl.Reports);
                break;
            case "challengeBtn":
                Submit(CampaignControl.Challenge);
                break;
            case "confirmBtn":
                Submit(CampaignControl.Confirm);
                break;
            case "downBtn":
                draft.Clear();
                RefreshDraft();
                break;
            case "saveBtn":
                Submit(CampaignControl.Save);
                break;
            case "speedBtn":
                Submit(CampaignControl.Speed);
                break;
            case "jumpBtn":
                Submit(CampaignControl.Finish, state.result.id);
                break;
            default:
                Submit(CampaignControl.Close);
                break;
        }
    }

    /// <summary>Send the displayed identity with the last observed revision.</summary>
    /// <param name="action">Requested operation.</param>
    /// <param name="id">Stable stage or replay identity.</param>
    /// <returns>Whether dispatch succeeded.</returns>
    private bool Submit(CampaignControl action, long id = 0)
    {
        return Post(new ReqManorCampaign
        {
            page = state.page,
            control = action,
            id = id,
            revision = state.revision,
            heroes = action == CampaignControl.Save ? draft.ToArray() : null
        });
    }
}
