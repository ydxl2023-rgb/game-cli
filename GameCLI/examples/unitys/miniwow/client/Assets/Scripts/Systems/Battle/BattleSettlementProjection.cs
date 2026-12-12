using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Original three statistic categories in their authored order.</summary>
public enum BattleStatisticKind
{
    /// <summary>Effective damage dealt, including shield absorption.</summary>
    Damage,

    /// <summary>Effective damage received, including shield absorption.</summary>
    Taken,

    /// <summary>Actual health restored by this participant.</summary>
    Healing
}

/// <summary>Detached display totals for one recorded participant.</summary>
public sealed class BattleHeroStatistic
{
    /// <summary>Frozen participant identity.</summary>
    public FightParticipant participant
    { get; set; }

    /// <summary>Effective health and shield damage caused.</summary>
    public long damage
    { get; set; }

    /// <summary>Effective health and shield damage received.</summary>
    public long taken
    { get; set; }

    /// <summary>Actual health restored.</summary>
    public long healing
    { get; set; }

    /// <summary>Reads a value in the original statistic-tab order.</summary>
    /// <param name="kind">Original category.</param>
    /// <returns>The recorded total for that category.</returns>
    public long Read(BattleStatisticKind kind)
    {
        return kind == BattleStatisticKind.Damage ? damage : kind == BattleStatisticKind.Taken ? taken : healing;
    }
}

/// <summary>Projects immutable battle results without inventing rewards or changing persistent state.</summary>
public static class BattleSettlementProjection
{
    /// <summary>Reads the same frozen route result and legacy final health used by battle playback.</summary>
    /// <param name="lane">The actual displayed route.</param>
    /// <returns>Its explicit result, or the existing old-report final-action result.</returns>
    public static bool Won(FightLane lane)
    {
        return lane.won ?? lane.encounters.SelectMany(room => room.rounds)
            .SelectMany(round => round.actions).Last().heroHp > 0;
    }

    /// <summary>Builds per-member statistics from ordered frozen effect deltas.</summary>
    /// <param name="lane">Actual resolved team.</param>
    /// <returns>Member statistics in original formation order.</returns>
    public static BattleHeroStatistic[] Statistics(FightLane lane)
    {
        var members = lane.GetMembers().Select(member => new BattleHeroStatistic
        {
            participant = member
        }).ToArray();

        var byId = members.ToDictionary(row => row.participant.instanceId);
        foreach (var action in lane.encounters.SelectMany(room => room.rounds).SelectMany(round => round.actions))
        {
            foreach (var effect in action.effects)
            {
                byId.TryGetValue(effect.sourceId ?? action.casterId, out var source);
                foreach (var target in effect.targets)
                {
                    bool damaging = !effect.kind.HasValue || effect.kind == FightEffectKind.Damage;
                    long damage = damaging ? Math.Max(0, -(long)target.delta)
                        + Math.Max(0, -(long)(target.shieldDelta ?? 0)) : 0;
                    if (source != null)
                    {
                        source.damage += damage;
                        if (!effect.kind.HasValue || effect.kind == FightEffectKind.Heal)
                            source.healing += Math.Max(0, (long)target.delta);
                    }
                    if (byId.TryGetValue(target.instanceId, out var recipient))
                        recipient.taken += damage;
                }
            }
        }

        return members;
    }

    /// <summary>Selects the original maximum-damage MVP, retaining first-member ties and the zero-damage empty state.</summary>
    /// <param name="lane">Actual resolved team.</param>
    /// <returns>The MVP identity, or null when no member dealt effective damage.</returns>
    public static FightParticipant Mvp(FightLane lane)
    {
        var winner = Statistics(lane).OrderByDescending(row => row.damage).FirstOrDefault();

        return winner != null && winner.damage > 0 ? winner.participant : null;
    }

    /// <summary>Evaluates the source IsFinal controller using only the accepted frozen context.</summary>
    /// <param name="report">Accepted result.</param>
    /// <returns>The original final-page branch.</returns>
    public static bool IsFinal(FightReport report)
    {
        var context = report.settlement;
        if (context == null)
            return true;

        return report.won && context.finalBossId == report.stageId
            || context.currentAreaId == 1 && !context.area2Unlocked;
    }

    /// <summary>Retains the accepted granted items and the explicit old-report compatibility boundary.</summary>
    /// <param name="report">Accepted result.</param>
    /// <returns>The actual ordered reward list.</returns>
    public static FightReward[] Granted(FightReport report)
    {
        if (report.grantedRewards != null)
            return report.grantedRewards.ToArray();

        return report.rewardCount > 0 && report.firstClearReward != null
            ? new[] { new FightReward { itemId = report.firstClearReward.itemId, amount = report.rewardCount } }
            : Array.Empty<FightReward>();
    }
}
