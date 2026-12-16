using System;
using System.Linq;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Owns a single arena camera, live actor projections and one completion callback.</summary>
public sealed class ArenaBattlePlayback : MonoBehaviour
{
    /// <summary>Camera output above the original arena backdrop.</summary>
    [SerializeField]
    private RawImage surface;

    /// <summary>Original projected health bars, state icons and impact indicators.</summary>
    [SerializeField]
    private BattleNumberPresenter indicators;

    /// <summary>Authored duel scene containing the original actor mounts and effects.</summary>
    [SerializeField]
    private BattleLaneView room;

    /// <summary>Hero configuration identities matching the skeleton catalog.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Native combat skeletons used by both teams.</summary>
    [SerializeField]
    private SkeletonDataAsset[] heroes;

    /// <summary>The sole live scene for this viewing session.</summary>
    private BattleLaneView lane;

    /// <summary>Receives the source remaining-round count.</summary>
    private Action<int> roundChanged;

    /// <summary>Called only after the last recorded action finishes.</summary>
    private Action completed;

    /// <summary>Local presentation multiplier independent of other clocks.</summary>
    private float speed;

    /// <summary>Maximum opening health of the attacker.</summary>
    private long attackMaximum;

    /// <summary>Maximum opening health of the defender.</summary>
    private long defenseMaximum;

    /// <summary>Attacker's displayed total after applied effects.</summary>
    private long attackHealth;

    /// <summary>Defender's displayed total after applied effects.</summary>
    private long defenseHealth;

    /// <summary>Selects the source choreography for the active report.</summary>
    internal bool tower
    { get; private set; }

    /// <summary>Publishes attacker and defender health fractions at the recorded impact time.</summary>
    public event Action<float, float> healthChanged;

    /// <summary>Starts a new viewing of the live or archived report without changing any receipt.</summary>
    /// <param name="report">Accepted arena report.</param>
    /// <param name="speedup">Stored arena speed preference.</param>
    /// <param name="onRound">Remaining-round label update.</param>
    /// <param name="onComplete">Natural completion only. Skips are owned by the page.</param>
    /// <returns>Whether a playable camera and both complete teams were created.</returns>
    public bool Play(FightReport report, bool speedup, Action<int> onRound, Action onComplete)
    {
        if (lane || report.mode != FightMode.Arena && report.mode != FightMode.Tower || report.formation.Count != 1
            || !room || !indicators || !surface)
            return false;

        tower = report.mode == FightMode.Tower;
        var path = report.formation[0];
        if (path.encounters.Count != 1 || !path.encounters[0].rounds.Any(turn => turn.actions.Count > 0))
            return false;

        var guards = path.encounters[0].enemies;
        var members = path.GetMembers();
        if (members.Length == 0 || guards.Length == 0 || members.Concat(guards).Any(actor =>
            actor.maxHealth.GetValueOrDefault() <= 0 || !FindModel(actor.modelId)))
            return false;

        try
        {
            var models = members.Select(actor => FindModel(actor.modelId)).ToArray();
            lane = Instantiate(room, new Vector3(1000, 1000, 0), Quaternion.identity);
            lane.BindArena(this);
            surface.texture = lane.Open(models, path, 0);
            surface.enabled = true;

            OnRectTransformDimensionsChange();
            lane.AttachIndicators(indicators, surface.rectTransform, null, null, null);
            SetSpeed(speedup);
        }
        catch (Exception failure)
        {
            Close();
            Debug.LogException(failure);

            return false;
        }

        attackHealth = attackMaximum = members.Sum(actor => (long)actor.maxHealth.Value);
        defenseHealth = defenseMaximum = guards.Sum(actor => (long)actor.maxHealth.Value);
        roundChanged = onRound;
        completed = onComplete;

        healthChanged?.Invoke(1, 1);
        BeginRound(0);

        return true;
    }

    /// <summary>Propagates speed to actor tracks, tweens, projectiles and particle clocks.</summary>
    /// <param name="speedup">Whether the source speed button is selected.</param>
    public void SetSpeed(bool speedup)
    {
        speed = !speedup ? 1f : tower ? Config.Excel.towerSettingConfig[1].Speedup
            : Config.Excel.arenaSettingConfig[1].Speedup;

        if (lane)
            lane.SetPlaybackSpeed(speed);
    }

    /// <summary>Ends a viewing without publishing a second result or advancing a task.</summary>
    public void Close()
    {
        completed = null;
        roundChanged = null;
        if (lane)
        {
            lane.Close();
            lane.gameObject.SetActive(false);
            Destroy(lane.gameObject);
            lane = null;
        }

        if (surface)
        {
            surface.texture = null;
            surface.enabled = false;
        }
        if (indicators)
            indicators.Clear();
    }

    /// <summary>Projects one source battle round before its first action.</summary>
    /// <param name="round">Current round, or zero at initialization.</param>
    internal void BeginRound(int round)
    {
        int limit = tower ? Config.Excel.towerSettingConfig[1].MaxRound : Config.Excel.arenaSettingConfig[1].MaxRound;
        roundChanged?.Invoke(limit - round);
    }

    /// <summary>Updates the team total only when the recorded HP mutation becomes visible.</summary>
    /// <param name="attacker">Whether the recipient belongs to the attacker.</param>
    /// <param name="delta">Actual HP change after absorption and overheal.</param>
    internal void ApplyHealth(bool attacker, int delta)
    {
        if (attacker)
            attackHealth += delta;
        else
            defenseHealth += delta;

        healthChanged?.Invoke((float)attackHealth / attackMaximum, (float)defenseHealth / defenseMaximum);
    }

    /// <summary>Ticks the same actor and effect clock as existing battle scenes.</summary>
    private void Update()
    {
        if (!lane || completed == null)
            return;

        lane.Tick(Time.deltaTime, speed);
        if (!lane || !lane.IsFinished())
            return;

        var finish = completed;
        completed = null;

        finish();
    }

    /// <summary>Maintains the source camera width after portrait layout changes.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (!lane || !surface)
            return;

        var rect = surface.rectTransform.rect;
        if (rect.height > 0 && rect.width > 0)
            lane.ResizeArena(rect.width / rect.height);
    }

    /// <summary>Reads a native asset by its stable hero identity.</summary>
    /// <param name="id">Recorded model identity.</param>
    /// <returns>The requested model, or null for a missing catalog binding.</returns>
    private SkeletonDataAsset FindModel(int id)
    {
        int index = Array.IndexOf(heroIds, id);

        return index < 0 || index >= heroes.Length ? null : heroes[index];
    }

    /// <summary>Retires native presentation even when the page exits during an action.</summary>
    private void OnDisable()
    {
        Close();
    }
}
