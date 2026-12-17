using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Oathx.Battle;
using Oathx.Sql;

/// <summary>Settle the uncommitted suffix of the Home kill log with its world save.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Grant each kill once, even when adjacent saves overlap.</summary>
    /// <param name="session">Current world transaction.</param>
    /// <param name="checkpoint">Cumulative kill count and unacknowledged deaths.</param>
    /// <returns>Only newly committed rewards.</returns>
    private static KillRewards SettleKills(ISqlSession session, HomeWorldCheckpoint checkpoint)
    {
        long previous = (long)session.Scalar("SELECT COALESCE(MAX(kill_count),0) FROM world_clock WHERE world_id=?",
            checkpoint.worldId);
        long count = checkpoint.killCount - previous;
        if (count == 0)
            return null;

        if (count < 0 || count > checkpoint.kills.Count)
            throw new InvalidOperationException("Missing or stale Home kill sequence.");

        var result = new KillRewards();
        var shares = new SortedDictionary<int, long>();
        BagData inventory = null;
        foreach (var kill in checkpoint.kills.Skip(checkpoint.kills.Count - (int)count))
        {
            var rule = Excel.monsterDropConfig[kill.characterId];
            var participants = kill.heroIds.Distinct().ToArray();
            foreach (int id in participants)
            {
                shares.TryGetValue(id, out long total);
                shares[id] = total + rule.Experience / participants.Length;
            }

            result.gold += rule.Gold;
            uint seed = unchecked((uint)++previous * 2654435761u ^ (uint)checkpoint.worldId);
            var random = new BattleDamageRandom(seed);
            if (random.Next(1, 10000) > rule.Chance)
                continue;

            inventory ??= ReadBag(session);
            int capacity = BagEntity.baseCapacity + inventory.packs.Sum(pack => Excel.itemConfig[pack.propId].Value);
            if (inventory.items.Count >= capacity)
            {
                result.overflow += rule.OverflowGold;
                result.gold += rule.OverflowGold;

                continue;
            }

            int itemId = rule.Items[random.Next(0, rule.Items.Count - 1)];
            var item = CreateDrop(itemId, rule.Power);
            InsertItem(session, item, null, 0);
            inventory.items.Add(item);
            result.items.Add(itemId);
            result.bag = inventory;
        }

        foreach (var pair in shares)
        {
            var row = session.Query("SELECT config,level,experience FROM server_hero WHERE id=? AND unlocked=1",
                pair.Key).Single();

            var hero = new HeroData
            {
                heroId = pair.Key,
                configurationId = Int(row, "config"),
                level = Int(row, "level"),
                experience = row.GetInt64("experience")
            };

            long gained = HeroEntity.AdvanceLevel(hero, pair.Value);
            if (gained == 0)
                continue;

            session.Execute("UPDATE server_hero SET level=?,experience=? WHERE id=?",
                hero.level, hero.experience, hero.heroId);
            result.heroes.Add(new HeroProgress
            {
                heroId = hero.heroId,
                gained = gained,
                level = hero.level,
                experience = hero.experience
            });
        }

        result.balance = new TaskResource { id = 70001, number = AddResource(session, 70001, result.gold) };
        session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
        result.revision = (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1");

        return result;
    }

    /// <summary>Create a normal wearable item with an independent identity.</summary>
    /// <param name="itemId">Equipment template from the drop pool.</param>
    /// <param name="power">Configured base stat bonus.</param>
    /// <returns>Loose equipment ready for persistence.</returns>
    private static ItemData CreateDrop(int itemId, int power)
    {
        var template = Excel.itemConfig[itemId];
        var stat = template.PartType == 1 ? UnitProperty.Attack : UnitProperty.Defense;

        return new ItemData
        {
            guid = Guid.NewGuid().ToString("N"),
            propId = itemId,
            level = template.Level,
            quality = template.Quality,
            mainAttrs = new[] { new ItemAttribute { attrId = (int)stat, value = power } },
            resolvePrice = new ItemResource
            {
                resourceId = int.Parse(Excel.propConstById(Excel.CONST_DISMANTLE_RESOURCE).Value),
                number = template.Quality
            }
        };
    }
}
