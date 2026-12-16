using System.Linq;

/// <summary>One original combatant's effective damage, resisted damage and healing.</summary>
public sealed class ArenaBattleStatistics
{
    /// <summary>Original hero configuration identity.</summary>
    public int heroId { get; private set; }

    /// <summary>Level frozen for this battle.</summary>
    public int level { get; private set; }

    /// <summary>Star frozen for this battle.</summary>
    public int star { get; private set; }

    /// <summary>Recorded opposing HP and shield removed by this combatant.</summary>
    public long damage { get; private set; }

    /// <summary>Recorded HP and shield damage received.</summary>
    public long taken { get; private set; }

    /// <summary>Actual restored health excluding overheal and shields.</summary>
    public long healing { get; private set; }

    /// <summary>Projects either side using effect-source identities, including counters and periodic effects.</summary>
    /// <param name="report">Original accepted duel.</param>
    /// <param name="self">Selects the local attacker when true.</param>
    /// <returns>Per-hero values in frozen team order.</returns>
    public static ArenaBattleStatistics[] Calculate(FightReport report, bool self)
    {
        var path = report.formation.Single();
        var encounter = path.encounters.Single();
        var team = self ? path.GetMembers() : encounter.enemies;
        var rows = team.ToDictionary(member => member.instanceId, member => new ArenaBattleStatistics
        {
            heroId = member.modelId,
            level = member.level,
            star = member.star.Value
        });

        foreach (var action in encounter.rounds.SelectMany(round => round.actions))
        {
            foreach (var effect in action.effects)
            {
                rows.TryGetValue(effect.sourceId ?? action.casterId, out var source);
                foreach (var target in effect.targets)
                {
                    if (effect.kind == FightEffectKind.Heal && target.delta > 0 && source != null)
                        source.healing += target.delta;
                    if (effect.kind != FightEffectKind.Damage)
                        continue;

                    long loss = -System.Math.Min(0L, target.delta) - System.Math.Min(0L, target.shieldDelta ?? 0);
                    if (rows.TryGetValue(target.instanceId, out var victim))
                        victim.taken += loss;
                    else if (source != null)
                        source.damage += loss;
                }
            }
        }

        return team.Select(member => rows[member.instanceId]).ToArray();
    }
}
