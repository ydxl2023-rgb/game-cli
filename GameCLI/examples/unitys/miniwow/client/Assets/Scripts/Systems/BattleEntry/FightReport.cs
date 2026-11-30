using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Persistent outcome and ordered HP changes for one local attempt.</summary>
public sealed class FightReport
{
    /// <summary>Unique identity of this attempt.</summary>
    public string attemptId { get; set; }

    /// <summary>Selected stage configuration ID.</summary>
    public int stageId { get; set; }

    /// <summary>Rules used to calculate this report.</summary>
    public int ruleVersion { get; set; }

    /// <summary>Number of victorious lanes.</summary>
    public int wins { get; set; }

    /// <summary>Number of resolved lanes.</summary>
    public int lanes { get; set; }

    /// <summary>Whether the configured victory threshold was met.</summary>
    public bool won { get; set; }

    /// <summary>Ordered attacks for playback.</summary>
    public List<FightAction> actions { get; set; } = new List<FightAction>();

    /// <summary>Resolves a frozen party against the product's versioned lane configuration.</summary>
    /// <param name="stageId">Selected stage configuration ID.</param>
    /// <param name="party">Owned hero roster.</param>
    /// <returns>Calculated result, or null for an unavailable roster.</returns>
    public static FightReport Resolve(int stageId, HeroCollectionEntity party)
    {
        var rule = Config.Excel.fightRuleConfig[stageId];
        var lanes = Config.Excel.fightLaneConfig.Values
            .Where(row => row.StageID == stageId).OrderBy(row => row.Lane).ToArray();
        if (lanes.Length < rule.WinsNeeded
            || lanes.Any(row => row.EnemyHP <= 0 || row.HeroDamage <= 0 || row.EnemyDamage <= 0))
            throw new InvalidOperationException("Invalid battle lane configuration.");

        var waves = Config.Excel.fightWaveConfig.Values
            .Where(row => row.StageID == stageId).OrderBy(row => row.Wave).ToArray();
        if (waves.Length == 0 || waves.Any(row => row.DamageDivisor <= 0 || row.Monsters.Count == 0
            || row.Health.Count != row.Monsters.Count || row.Health.Any(value => value <= 0)))
            throw new InvalidOperationException("Invalid wave configuration.");

        var report = new FightReport {
            attemptId = Guid.NewGuid().ToString("N"),
            stageId = stageId,
            ruleVersion = rule.Version,
            lanes = lanes.Length
        };

        foreach (var lane in lanes)
        {
            var hero = party.Find(lane.HeroID);
            if (hero == null || hero.healthPercent <= 0 || hero.recovery == HeroRecoveryPhase.Healing)
                return null;

            int hp = hero.healthPercent;
            int round = 0;
            foreach (var wave in waves)
            {
                var remaining = wave.Health.ToArray();
                for (int slot = 0; slot < remaining.Length && hp > 0; slot++)
                {
                    while (remaining[slot] > 0 && hp > 0)
                    {
                        round++;
                        int damage = Math.Min(remaining[slot], lane.HeroDamage);
                        remaining[slot] -= damage;
                        report.actions.Add(new FightAction(lane.ID, round, true, damage, hp,
                            remaining[slot], wave.ID, slot));
                        int counter = Array.FindIndex(remaining, value => value > 0);
                        if (counter < 0)
                            break;

                        damage = Math.Min(hp, Math.Max(1, lane.EnemyDamage / wave.DamageDivisor));
                        hp -= damage;
                        report.actions.Add(new FightAction(lane.ID, round, false, damage, hp,
                            remaining[counter], wave.ID, counter));
                    }
                }

                if (hp == 0)
                    break;
            }

            if (hp > 0)
                report.wins++;
        }

        report.won = report.wins >= rule.WinsNeeded;

        return report;
    }
}

/// <summary>One attack and its post-action state. The lane definition identifies both combatants.</summary>
public sealed class FightAction
{
    /// <summary>Lane configuration ID.</summary>
    public int laneId { get; }

    /// <summary>One-based round number.</summary>
    public int round { get; }

    /// <summary>Whether the hero delivered this attack.</summary>
    public bool heroAttacked { get; }

    /// <summary>Actual HP deducted.</summary>
    public int damage { get; }

    /// <summary>Wave configuration for this action.</summary>
    public int waveId { get; }

    /// <summary>Enemy formation slot.</summary>
    public int slot { get; }

    /// <summary>Remaining hero HP.</summary>
    public int heroHp { get; }

    /// <summary>Remaining enemy HP.</summary>
    public int enemyHp { get; }

    /// <summary>Records one attack and its resulting health.</summary>
    /// <param name="laneId">Lane configuration ID.</param>
    /// <param name="round">One-based round number.</param>
    /// <param name="heroAttacked">Whether the hero delivered this attack.</param>
    /// <param name="damage">Actual HP deducted.</param>
    /// <param name="heroHp">Remaining hero HP.</param>
    /// <param name="enemyHp">Remaining enemy HP.</param>
    /// <param name="waveId">Wave configuration ID.</param>
    /// <param name="slot">Enemy formation slot.</param>
    public FightAction(int laneId, int round, bool heroAttacked, int damage, int heroHp, int enemyHp,
        int waveId = 0, int slot = 0)
    {
        this.laneId = laneId;
        this.round = round;
        this.heroAttacked = heroAttacked;
        this.waveId = waveId;
        this.slot = slot;
        this.damage = damage;
        this.heroHp = heroHp;
        this.enemyHp = enemyHp;
    }
}
