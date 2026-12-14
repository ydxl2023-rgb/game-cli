using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Local weighted draws from positive material previews, independent of combat randomness.</summary>
public sealed class FightMaterialDrops
{
    /// <summary>Ordered potential item keys for each lane number, then wave and elite slot.</summary>
    public Dictionary<int, int[]> eliteItems { get; set; } = new Dictionary<int, int[]>();

    /// <summary>Ordered one-unit draws conditional on overall victory.</summary>
    public int[] bonusItems { get; set; }

    /// <summary>Captures even the last wave when the initial party cannot reach it.</summary>
    /// <param name="inputs">All previously sampled lineups for this attempt.</param>
    /// <param name="source">Original preview filtered to positive material weights by the exporter.</param>
    /// <returns>Potential rewards without altering the combat random sequence.</returns>
    internal static FightMaterialDrops Freeze(FightRuleSnapshot inputs, Config.ExploreRandomEvent source)
    {
        if (source.MaterialItemIDs.Count == 0 || source.MaterialItemIDs.Count != source.MaterialWeights.Count
            || source.MaterialItemIDs.Any(id => id <= 0) || source.MaterialWeights.Any(weight => weight <= 0)
            || source.BonusDraws < 0)
            throw new InvalidOperationException("Invalid random encounter material weights.");

        var random = new Random(Guid.NewGuid().GetHashCode());
        int total = source.MaterialWeights.Sum();
        var result = new FightMaterialDrops();
        foreach (var lane in inputs.lanes.OrderBy(row => row.Lane))
        {
            var items = new List<int>();
            foreach (var wave in inputs.waves)
            {
                var lineups = new[] { wave.Monsters, wave.MiddleMonsters, wave.LowerMonsters };
                foreach (int modelId in lineups[lane.DisplayOrder - 1])
                    if (inputs.models[modelId].IsElite)
                        items.Add(Draw(source, random, total));
            }
            result.eliteItems.Add(lane.Lane, items.ToArray());
        }
        result.bonusItems = new int[source.BonusDraws];
        for (int index = 0; index < result.bonusItems.Length; index++)
            result.bonusItems[index] = Draw(source, random, total);

        return result;
    }

    /// <summary>Projects a single hero's accepted units from frozen slots and actual terminal kills.</summary>
    /// <param name="report">Authoritative paid report from the village save.</param>
    /// <param name="lane">Hero's final frozen lane.</param>
    /// <param name="heroId">Owned identity receiving this receipt.</param>
    /// <returns>One quantity per distinct material, in first receipt order.</returns>
    internal static List<FightReward> Assign(FightReport report, FightLane lane, int heroId)
    {
        var drops = report.materialDrops;
        var items = new List<int>();
        if (drops == null)
            return new List<FightReward>();

        if (lane.won == true)
        {
            var members = lane.GetMembers().OrderBy(member => member.slot).ToArray();
            var killed = new HashSet<int>(lane.encounters.SelectMany(room => room.rounds)
                .SelectMany(round => round.actions).SelectMany(action => action.effects)
                .SelectMany(effect => effect.targets).Where(target => target.health == 0)
                .Select(target => target.instanceId));
            int position = 0;
            int awarded = 0;
            foreach (var elite in lane.encounters.SelectMany(room => room.enemies)
                .Where(enemy => enemy.isElite == true).GroupBy(enemy => enemy.instanceId))
            {
                int itemId = drops.eliteItems[lane.number][position++];
                if (killed.Contains(elite.Key) && members[awarded++ % members.Length].ownedHeroId == heroId)
                    items.Add(itemId);
            }
        }

        if (report.won)
        {
            var roster = report.formation.OrderBy(team => team.number)
                .SelectMany(team => team.GetMembers().OrderBy(member => member.slot)).ToArray();
            for (int index = 0; index < drops.bonusItems.Length; index++)
                if (roster[index % roster.Length].ownedHeroId == heroId)
                    items.Add(drops.bonusItems[index]);
        }

        return items.GroupBy(id => id).Select(group => new FightReward {
            itemId = group.Key, amount = group.Count()
        }).ToList();
    }

    /// <summary>Uses the preview quantity only as a weight for one unit.</summary>
    /// <param name="source">Validated parallel source arrays.</param>
    /// <param name="random">Attempt-local material random source.</param>
    /// <param name="total">Sum of validated positive weights.</param>
    /// <returns>One material item key.</returns>
    private static int Draw(Config.ExploreRandomEvent source, Random random, int total)
    {
        int value = random.Next(total);
        for (int index = 0; index < source.MaterialWeights.Count; index++)
        {
            value -= source.MaterialWeights[index];
            if (value < 0)
                return source.MaterialItemIDs[index];
        }

        throw new InvalidOperationException("Unresolved material draw.");
    }
}
