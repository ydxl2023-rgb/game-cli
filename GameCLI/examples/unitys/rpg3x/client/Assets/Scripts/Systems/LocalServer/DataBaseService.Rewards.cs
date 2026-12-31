using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Oathx.Battle;
using Oathx.Sql;

/// <summary>Settle the uncommitted suffix of the Home kill log with its world save.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Reject broken loot references before the first encounter.</summary>
    private static void ValidateDrops(TownProducts catalog)
    {
        foreach (var character in Excel.characterConfig.Values)
        {
            if (character.DropId != 0 && !Excel.monsterDropConfig.ContainsKey(character.DropId))
                throw new InvalidOperationException($"Character {character.ID} references missing drop {character.DropId}.");
        }

        foreach (var rule in Excel.monsterDropConfig.Values)
        {
            if (rule.Chance < 0 || rule.Chance > 10000 || rule.Chance > 0 && rule.Items.Count == 0
                || rule.Items.Any(id => !Excel.itemConfig.TryGetValue(id, out var item) || item.PartType <= 0))
                throw new InvalidOperationException($"Invalid equipment pool in drop {rule.ID}.");

            foreach (var entry in rule.Drops)
            {
                bool known = Excel.itemConfig.TryGetValue(entry.ItemId, out var item)
                    ? item.BagCategory != (int)BagCategory.Currency
                    : catalog.BagProduct(entry.ItemId) != null || catalog.Ingredient(entry.ItemId) != null;
                if (!known || entry.Count <= 0 || entry.Chance < 0 || entry.Chance > 10000)
                    throw new InvalidOperationException($"Invalid item {entry.ItemId} in drop {rule.ID}.");
            }
        }
    }

    /// <summary>Grant each kill once, even when adjacent saves overlap.</summary>
    /// <param name="session">Current world transaction.</param>
    /// <param name="checkpoint">Cumulative kill count and unacknowledged deaths.</param>
    /// <returns>Only newly committed rewards.</returns>
    private static KillRewards SettleKills(ISqlSession session, HomeWorldCheckpoint checkpoint)
    {
        var clock = session.Query("SELECT kill_count,ground_loot FROM world_clock WHERE world_id=?",
            checkpoint.worldId).FirstOrDefault();
        long previous = clock?.GetInt64("kill_count") ?? 0;
        long count = checkpoint.killCount - previous;
        var ground = ReadLoot(clock?.GetString("ground_loot"));
        checkpoint.groundLoot = ground;
        var arrived = checkpoint.collectedLoot;
        if (count == 0 && (arrived == null || !ground.Any(stack => arrived.Contains(stack.pickupId))))
            return null;

        if (count < 0 || count > checkpoint.kills.Count)
            throw new InvalidOperationException("Missing or stale Home kill sequence.");

        var result = new KillRewards();
        if (arrived != null)
        {
            var pickups = new HashSet<long>(arrived);
            foreach (var loot in ground)
            {
                if (!pickups.Contains(loot.pickupId))
                    continue;

                if (loot.itemId == 70001)
                    result.gold += loot.count;
                else
                    GrantDrop(session, result, loot);
            }

            ground.RemoveAll(stack => pickups.Contains(stack.pickupId));
        }

        var shares = new SortedDictionary<int, long>();
        foreach (var kill in checkpoint.kills.Skip(checkpoint.kills.Count - (int)count))
        {
            uint seed = unchecked((uint)++previous * 2654435761u ^ (uint)checkpoint.worldId);
            int dropId = Excel.characterConfig[kill.characterId].DropId;
            if (dropId == 0)
                continue;

            var rule = Excel.monsterDropConfig[dropId];
            var participants = kill.heroIds.Distinct().ToArray();
            foreach (int id in participants)
            {
                shares.TryGetValue(id, out long total);
                shares[id] = total + rule.Experience / participants.Length;
            }

            MonsterLoot.Roll(ground, rule, seed, previous, kill);
        }

        AssignPickupIds(ground);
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
            if (checkpoint.nutrition.TryGetValue(hero.heroId, out var food))
                food.AdjustCapacity(HeroGrowth.Get(hero.configurationId, hero.level).Capacity);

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

    /// <summary>Restore the original rolls even when the table changes between logins.</summary>
    private static List<HomeLoot> ReadLoot(string json)
    {
        var ground = string.IsNullOrEmpty(json) || json == "[]" ? new List<HomeLoot>()
            : Newtonsoft.Json.JsonConvert.DeserializeObject<List<HomeLoot>>(json);
        AssignPickupIds(ground);

        return ground;
    }

    /// <summary>Upgrade old saves in roll order, keeping surviving IDs after partial pickup.</summary>
    private static void AssignPickupIds(List<HomeLoot> ground)
    {
        long kill = -1;
        uint slot = 0;
        foreach (var stack in ground)
        {
            if (kill != stack.kill)
            {
                kill = stack.kill;
                slot = 0;
            }

            slot++;
            if (stack.pickupId == 0)
                stack.pickupId = (kill << 32) | slot;
        }
    }

    /// <summary>Equipment and loose items use the shared bag. Resources use the same balances as tasks.</summary>
    private static void GrantDrop(ISqlSession session, KillRewards result, HomeLoot loot)
    {
        int id = loot.itemId;
        int quantity = loot.count;
        if (Excel.itemConfig.TryGetValue(id, out var item)
            && (item.PartType > 0 || item.Type == 2 || item.BagCategory == (int)BagCategory.Miscellaneous))
        {
            result.bag ??= ReadBag(session);
            if (!StoreItems(session, result.bag, id, quantity, loot.power))
            {
                int gold = checked(quantity * loot.overflowGold);
                result.overflow += gold;
                result.gold += gold;

                return;
            }
        }
        else
        {
            long total = AddResource(session, id, quantity);
            result.lootBalances.Add(new TaskResource { id = id, number = total });
        }

        result.items.TryGetValue(id, out int received);
        result.items[id] = checked(received + quantity);
    }

    /// <summary>Settle one equipment pool per room and outing in the checkpoint transaction.</summary>
    /// <param name="session">Room reward transaction.</param>
    /// <param name="request">Unique outing and selected party.</param>
    /// <param name="stage">Completed map area.</param>
    /// <param name="result">Items and balances to report.</param>
    /// <param name="replacement">Record the visit without paying the earlier room rewards again.</param>
    private static void GrantLevelDrops(ISqlSession session, ReqTaskInteract request, LevelMap stage,
        TaskResponse result, bool replacement)
    {
        session.Execute("CREATE TABLE IF NOT EXISTS level_rewards(visit TEXT, chapter INTEGER, room INTEGER,"
            + "PRIMARY KEY(visit,chapter,room))");
        if (session.Execute("INSERT OR IGNORE INTO level_rewards VALUES(?,?,?)",
            request.expeditionId, stage.chapter, stage.number) == 0 || replacement)
            return;

        var pool = stage.encounter;
        var random = new System.Random(Guid.NewGuid().GetHashCode());
        var choices = pool.equipment.ToList();
        var spoils = new KillRewards { bag = ReadBag(session) };
        foreach (var stack in pool.RollLoot(request.expeditionId, stage.number))
            GrantDrop(session, spoils, stack);

        foreach (var balance in spoils.lootBalances)
            result.resources[balance.id] = balance.number;

        result.levelLoot = spoils.items;
        result.levelOverflow = spoils.overflow;
        result.bag = spoils.bag;
        result.levelDrops = new System.Collections.Generic.List<int>();

        foreach (var weights in pool.weights)
        {
            int roll = random.Next(weights.Sum());
            int quality = 0;
            while (roll >= weights[quality])
            {
                roll -= weights[quality];
                quality++;
            }

            int index = random.Next(choices.Count);
            int item = choices[index][quality];
            choices.RemoveAt(index);

            if (StoreItems(session, result.bag, item, 1, pool.power + quality * 3))
                result.levelDrops.Add(item);
            else
                result.levelOverflow += pool.overflowGold;
        }

        if (result.levelOverflow > 0)
            result.resources[pool.currency] = AddResource(session, pool.currency, result.levelOverflow);
    }

    /// <summary>Create a normal wearable item with an independent identity.</summary>
    /// <param name="itemId">Equipment template from the drop pool.</param>
    /// <param name="power">Configured base stat bonus.</param>
    /// <returns>Loose equipment ready for persistence.</returns>
    private static ItemData CreateDrop(int itemId, int power)
    {
        var template = Excel.itemConfig[itemId];
        var stat = template.Type == 3 || template.PartType == 1 ? UnitProperty.Attack : UnitProperty.Defense;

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
