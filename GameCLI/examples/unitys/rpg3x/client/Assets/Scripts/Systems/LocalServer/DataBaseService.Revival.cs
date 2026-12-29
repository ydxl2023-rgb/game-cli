using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Sql;

/// <summary>Death history and material payment share the same checkpoint transaction.</summary>
public sealed partial class DataBaseService
{
    private static void CreateDeathHistory(ISqlSession session)
    {
        session.Execute("CREATE TABLE hero_death(world_id INTEGER,hero_id INTEGER,stamp INTEGER,detail TEXT,"
            + "revived INTEGER DEFAULT 0,PRIMARY KEY(world_id,hero_id,stamp))");
        foreach (var row in session.Query("SELECT * FROM world_fallen"))
        {
            var entry = new HeroDeath { heroId = Int(row, "hero_id"), cause = "Legacy", stamp = -1 };
            SaveDeath(session, Int(row, "world_id"), entry);
        }
    }

    private static long SaveDeath(ISqlSession session, int worldId, HeroDeath entry)
    {
        return session.Execute("INSERT OR IGNORE INTO hero_death(world_id,hero_id,stamp,detail) VALUES(?,?,?,?)",
            worldId, entry.heroId, entry.stamp, JsonConvert.SerializeObject(entry));
    }

    private static List<HeroDeath> ReadDeaths(ISqlSession session, int worldId)
    {
        return session.Query("SELECT detail,revived FROM hero_death WHERE world_id=?"
            + " AND (revived=0 OR rowid IN (SELECT rowid FROM hero_death WHERE world_id=? AND revived=1"
            + " ORDER BY stamp DESC LIMIT 30)) ORDER BY stamp DESC", worldId, worldId).Select(row =>
        {
            var death = JsonConvert.DeserializeObject<HeroDeath>(row.GetString("detail"));
            death.revived = Int(row, "revived") != 0;

            return death;
        }).ToList();
    }

    private RevivalResult SettleDeaths(ISqlSession session, HomeWorldCheckpoint world, List<TaskResource> stock)
    {
        var request = world.revive;
        RevivalResult receipt = null;
        foreach (var entry in world.deaths)
        {
            if (entry.revived || !world.fallenHeroes.Contains(entry.heroId))
                continue;

            // A second checkpoint may have left the simulation before payment was acknowledged.
            if (SaveDeath(session, world.worldId, entry) == 0 && (long)session.Scalar(
                "SELECT revived FROM hero_death WHERE world_id=? AND hero_id=? AND stamp=?",
                world.worldId, entry.heroId, entry.stamp) != 0)
            {
                entry.revived = true;
                world.fallenHeroes.Remove(entry.heroId);

                continue;
            }

            if (request == null || request.heroId != entry.heroId || request.stamp != entry.stamp)
                continue;

            string detail = (string)session.Scalar("SELECT detail FROM hero_death WHERE world_id=? AND hero_id=? AND stamp=?",
                world.worldId, entry.heroId, entry.stamp);
            var death = JsonConvert.DeserializeObject<HeroDeath>(detail);
            receipt = new RevivalResult { death = death };
            if (!session.Query("SELECT facility_id FROM master_facilities").Any(row =>
                Config.Excel.facilityConfig[Int(row, "facility_id")].Function == "SpiritHealer"))
            {
                receipt.error = "请先解锁灵魂医者。";
                continue;
            }

            var rule = RevivalRules.For(death);
            long need = rule.Amount;
            foreach (int id in RevivalRules.Materials(rule, products))
            {
                long take = Math.Min(need, ProductBalance(session, id));
                if (take > 0)
                    receipt.spent.Add(new TaskResource { id = id, number = take });

                need -= take;
                if (need == 0)
                    break;
            }

            if (need > 0)
            {
                receipt.spent.Clear();
                receipt.error = "复活材料不足，请先补充。";
                continue;
            }

            foreach (var cost in receipt.spent)
                stock.Add(new TaskResource { id = cost.id, number = AddResource(session, cost.id, -cost.number) });

            session.Execute("UPDATE hero_death SET revived=1 WHERE world_id=? AND hero_id=? AND stamp=?",
                world.worldId, entry.heroId, entry.stamp);
            entry.revived = true;
            world.fallenHeroes.Remove(entry.heroId);
            if (world.nutrition.TryGetValue(entry.heroId, out var state) && rule.Satiety > 0)
            {
                state.units = Math.Max(state.units, rule.Satiety * 60);
                state.starving = false;
            }
        }

        return receipt;
    }
}
