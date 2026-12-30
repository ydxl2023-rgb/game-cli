using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Config;

/// <summary>Projects current collection bonuses without persisting a second copy of hero attributes.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Each set is visited once through its first member. The index expires with its source table.</summary>
    private static readonly ConditionalWeakTable<IReadOnlyDictionary<int, RelicSet>, Dictionary<int, List<int>>>
        relicSetsByLead = new ConditionalWeakTable<IReadOnlyDictionary<int, RelicSet>, Dictionary<int, List<int>>>();

    /// <summary>Apply each current level, star and complete set exactly once for a hero trade.</summary>
    /// <param name="village">The actual committed village or isolated transaction or preview.</param>
    /// <param name="trade">Trade of the hero being evaluated.</param>
    /// <param name="modifiers">Full snapshot destination, or null for a health-only calculation.</param>
    /// <returns>Additional flat and percentage health when no snapshot is requested.</returns>
    internal static (int flat, int percent) AddRelicModifiers(HomeVillageSave village, int trade,
        Dictionary<int, int> modifiers)
    {
        var owned = village.relicDraw?.owned;
        if (owned == null || owned.Count == 0)
            return default;

        var sets = Excel.relicSetConfig;
        if (!relicSetsByLead.TryGetValue(sets, out var index))
            index = relicSetsByLead.GetValue(sets, IndexRelicSets);

        (int flat, int percent) health = default;
        int day = 0;
        foreach (var pair in owned)
        {
            int prefix = checked(pair.Key * 1000);
            var level = Excel.relicLevelConfig[prefix + pair.Value.level];
            var star = Excel.relicStarConfig[prefix + pair.Value.star];
            Apply(level.AttributeIDs, level.AttributeValues);
            Apply(star.AttributeIDs, star.AttributeValues);

            if (!index.TryGetValue(pair.Key, out var ids))
                continue;

            foreach (int id in ids)
            {
                var set = sets[id];
                if (day == 0)
                    day = ExploreEntity.CalculateServerDay(village, DateTime.UtcNow.Ticks);
                int minimum = RelicSetTier(village, set, day, out _);
                if (minimum < 0)
                    continue;

                var effect = Excel.relicSetEffectConfig[checked(id * 1000 + minimum)];
                Apply(effect.AttributeIDs, effect.AttributeValues);
            }
        }

        return health;

        void Apply(List<int> ids, List<int> amounts)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                var row = Excel.relicAttributeConfig[ids[i]];
                if (row.Trade != (int)BlacksmithTrade.Common && row.Trade != trade)
                    continue;

                int id = row.CommonID > 0 ? row.CommonID : row.ID;
                if (modifiers != null)
                {
                    modifiers.TryGetValue(id, out int current);
                    modifiers[id] = checked(current + amounts[i]);
                }
                else if (id == 4101)
                    health.flat = checked(health.flat + amounts[i]);
                else if (id == 4113)
                    health.percent = checked(health.percent + amounts[i]);
            }
        }
    }

    /// <summary>Read the same active tier used by the battle calculation and count collected members.</summary>
    /// <param name="id">Set definition.</param>
    /// <param name="collected">Number of distinct members currently owned.</param>
    /// <returns>Active star tier, or minus one when locked or incomplete.</returns>
    internal int ReadRelicSet(int id, out int collected)
    {
        collected = 0;
        if (!Excel.relicSetConfig.TryGetValue(id, out var set))
            return -1;

        return RelicSetTier(state, set, ExploreEntity.CalculateServerDay(state, DateTime.UtcNow.Ticks), out collected);
    }

    /// <summary>Resolve a set against the supplied committed or preview village.</summary>
    /// <param name="village">Owner of the collection.</param>
    /// <param name="set">Configured membership and day gate.</param>
    /// <param name="day">Current server day.</param>
    /// <param name="collected">Count including partial sets.</param>
    /// <returns>Minimum star across a complete open set, otherwise minus one.</returns>
    private static int RelicSetTier(HomeVillageSave village, RelicSet set, int day, out int collected)
    {
        collected = 0;
        var owned = village.relicDraw?.owned;
        if (owned == null || set.Members.Count == 0)
            return -1;

        int minimum = int.MaxValue;
        foreach (int id in set.Members)
        {
            if (!owned.TryGetValue(id, out var relic))
                continue;

            collected++;
            minimum = Math.Min(minimum, relic.star);
        }

        return day >= set.RequiredDay && collected == set.Members.Count ? minimum : -1;
    }

    /// <summary>Index set identities without caching mutable ownership or day eligibility.</summary>
    /// <param name="sets">One successfully loaded configuration table.</param>
    /// <returns>All sets starting with each member, in configuration order.</returns>
    private static Dictionary<int, List<int>> IndexRelicSets(IReadOnlyDictionary<int, RelicSet> sets)
    {
        var index = new Dictionary<int, List<int>>();
        foreach (var pair in sets)
        {
            int lead = pair.Value.Members[0];
            if (!index.TryGetValue(lead, out var ids))
            {
                ids = new List<int>();
                index.Add(lead, ids);
            }

            ids.Add(pair.Key);
        }

        return index;
    }
}
