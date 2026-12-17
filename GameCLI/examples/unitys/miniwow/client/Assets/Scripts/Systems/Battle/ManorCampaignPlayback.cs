using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Own a single offline campaign room for either a live challenge or a recorded replay.</summary>
public sealed class ManorCampaignPlayback : MonoBehaviour
{
    /// <summary>Native actor and combat effect catalog.</summary>
    [SerializeField]
    private UIFight fightTemplate;

    /// <summary>Original relative room names paired with stage backgrounds.</summary>
    [SerializeField]
    private string[] maps;

    /// <summary>Native exploration scenery in the same order as the room keys.</summary>
    [SerializeField]
    private GameObject[] backgrounds;

    /// <summary>Page-owned health, status and impact projection.</summary>
    [SerializeField]
    private BattleNumberPresenter indicators;

    /// <summary>Captain's camera strip.</summary>
    [SerializeField]
    private RawImage surface;

    /// <summary>Remaining round count across all waves.</summary>
    [SerializeField]
    private Text remaining;

    /// <summary>Team kill count updated on visible impact.</summary>
    [SerializeField]
    private Text kills;

    /// <summary>Combined count and goal for the single local party.</summary>
    [SerializeField]
    private Text total;

    /// <summary>Original campaign objective fill.</summary>
    [SerializeField]
    private Image progress;

    /// <summary>One private camera for this viewing.</summary>
    private BattleLaneView lane;

    /// <summary>Called only after the final team has stopped.</summary>
    private Action completed;

    /// <summary>Local presentation speed without changing the simulation clock.</summary>
    private float speed;

    /// <summary>Number of monster deaths already presented.</summary>
    private int count;

    /// <summary>Original target retained in the report.</summary>
    private int goal;

    /// <summary>Original round limit retained in the report.</summary>
    private int rounds;

    /// <summary>Start one view without consuming a receipt or invoking settlement.</summary>
    /// <param name="report">Accepted or historical action stream.</param>
    /// <param name="speedup">Saved campaign speed preference.</param>
    /// <param name="finished">Natural playback completion callback.</param>
    /// <returns>Whether the selected room, models and report could be mounted.</returns>
    public bool Play(FightReport report, bool speedup, Action finished)
    {
        if (lane || report.mode != FightMode.ManorCampaign || report.formation.Count != 1
            || report.campaignGoal.GetValueOrDefault() <= 0 || report.campaignRounds.GetValueOrDefault() <= 0)
            return false;

        int index = Array.IndexOf(maps, report.roomPath);
        if (index < 0 || index >= backgrounds.Length || !backgrounds[index])
            return false;

        var path = report.formation[0];
        if (!path.encounters.Any(wave => wave.rounds.Any(round => round.actions.Count > 0)))
            return false;

        try
        {
            var models = path.GetMembers().Select(hero => fightTemplate.FindModel(hero.modelId)).ToArray();
            lane = Instantiate(fightTemplate.GetRoom(report), new Vector3(1000, 1000, 0), Quaternion.identity);
            lane.BindCampaign(this, backgrounds[index]);
            surface.texture = lane.Open(models, path, 0);
            lane.AttachIndicators(indicators, surface.rectTransform, null, null, null);
            OnRectTransformDimensionsChange();
            SetSpeed(speedup);
        }
        catch (Exception failure)
        {
            Close();
            Debug.LogException(failure);

            return false;
        }

        goal = report.campaignGoal.Value;
        rounds = report.campaignRounds.Value;
        count = 0;
        completed = finished;

        BeginRound(1);
        RefreshKills();

        return true;
    }

    /// <summary>Change only the native animation and effect clocks.</summary>
    /// <param name="speedup">Use the original accelerated presentation rate.</param>
    public void SetSpeed(bool speedup)
    {
        speed = speedup ? 1.5f : 1f;
        if (lane)
            lane.SetPlaybackSpeed(speed);
    }

    /// <summary>Retire the current room without treating an interrupted view as a win.</summary>
    public void Close()
    {
        completed = null;
        if (!lane)
            return;

        lane.Close();
        surface.texture = null;
        indicators.Clear();
        lane.gameObject.SetActive(false);
        Destroy(lane.gameObject);
        lane = null;
    }

    /// <summary>Update the shared round counter at the first action of each round.</summary>
    /// <param name="number">One-based round number in the recorded stream.</param>
    internal void BeginRound(int number)
    {
        remaining.text = string.Format(CommonText.Get(Config.Excel.TEXT_CAMPAIGN_ROUNDS), rounds - number + 1);
    }

    /// <summary>Advance the visual objective after a distinct enemy dies.</summary>
    internal void RecordKill()
    {
        count++;
        RefreshKills();
    }

    /// <summary>Advance one camera only while its owning page is active.</summary>
    private void Update()
    {
        if (!lane || completed == null)
            return;

        lane.Tick(Time.deltaTime, speed);
        if (!lane.IsFinished())
            return;

        var callback = completed;
        completed = null;

        callback.Invoke();
    }

    /// <summary>Keep the projected indicators aligned to the active camera strip.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (!lane || !surface.texture)
            return;

        var rect = surface.rectTransform.rect;
        if (rect.width > 0 && rect.height > 0)
            lane.ResizeViewport(rect.width / rect.height);
    }

    /// <summary>Release native animation callbacks even when another page interrupts playback.</summary>
    private void OnDisable()
    {
        Close();
    }

    /// <summary>Present the same count in the team label and in the shared objective.</summary>
    private void RefreshKills()
    {
        kills.text = string.Format(CommonText.Get(Config.Excel.TEXT_CAMPAIGN_KILLS), count);
        total.text = $"{count}/{goal}";
        progress.fillAmount = (float)count / goal;
    }
}
