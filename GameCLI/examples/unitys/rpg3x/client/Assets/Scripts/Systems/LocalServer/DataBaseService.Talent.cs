using System.Linq;
using Oathx.Sql;

/// <summary>Commit ranks, skill grants and the master revision atomically.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Retain v13 ranks for recovery and refund the replaced trees.</summary>
    private static void UpgradeTalentTrees(ISqlSession session)
    {
        session.Execute("CREATE TABLE hero_ranks_v13 AS SELECT * FROM hero_ranks");

        foreach (var row in session.Query("SELECT * FROM server_hero"))
        {
            var hero = ReadHero(session, row);
            if (hero.talents.Keys.Any(id => id >= 20000))
                continue;

            foreach (int id in TalentRules.Grants(hero))
                session.Execute("DELETE FROM hero_ranks WHERE hero_id=? AND kind=0 AND id=?", hero.heroId, id);

            session.Execute("DELETE FROM hero_ranks WHERE hero_id=? AND kind=1", hero.heroId);
            var character = Config.Excel.characterConfig[hero.configurationId];
            foreach (var slot in Newtonsoft.Json.Linq.JObject.Parse(character.Talents).Properties())
                session.Execute("INSERT INTO hero_ranks VALUES(?,1,?,0)", hero.heroId, (int)slot.Value);
        }
    }

    /// <summary>Archive retired profession ranks and refund them once, leaving other heroes intact.</summary>
    private static void UpgradeTree(ISqlSession session, int characterId, string archive)
    {
        var character = Config.Excel.characterConfig[characterId];
        var slots = Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<int, int>>(character.Talents);
        session.Execute($"CREATE TABLE {archive} AS SELECT * FROM hero_ranks WHERE hero_id IN "
            + "(SELECT id FROM server_hero WHERE config=?)", characterId);

        foreach (var row in session.Query("SELECT id FROM server_hero WHERE config=?", characterId))
        {
            int id = Int(row, "id");
            session.Execute("DELETE FROM hero_ranks WHERE hero_id=?", id);

            var hero = new HeroData { heroId = id, configurationId = characterId, level = 1 };
            foreach (int skill in character.Skills)
                hero.skills.Add(skill, 1);

            foreach (int talent in slots.Values)
                hero.talents.Add(talent, 0);

            TalentRules.LearnStarter(hero);
            foreach (var skill in hero.skills)
                session.Execute("INSERT INTO hero_ranks VALUES(?,0,?,?)", id, skill.Key, skill.Value);

            foreach (var rank in hero.talents)
                session.Execute("INSERT INTO hero_ranks VALUES(?,1,?,?)", id, rank.Key, rank.Value);
        }
    }

    /// <summary>Validate the saved hero before changing its tree.</summary>
    /// <param name="request">Requested action and target hero.</param>
    /// <returns>Committed result or null for an invalid operation.</returns>
    public TalentResponse ChangeTalent(ReqChangeTalent request)
    {
        return database.Transaction(session =>
        {
            var revision = (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1");
            var rows = session.Query("SELECT * FROM server_hero WHERE id=? AND unlocked=1", request.heroId);
            if (revision != request.revision || rows.Count == 0)
                return null;

            var hero = ReadHero(session, rows[0]);
            var previous = TalentRules.Grants(hero);
            var saved = hero.talents.ToArray();
            if (request.reset)
            {
                if (request.action != TalentAction.Learn || request.talentId != 0 || TalentRules.Spent(hero) == 0)
                    return null;

                foreach (int key in hero.talents.Keys.ToArray())
                    hero.talents[key] = 0;
            }
            else if (request.action == TalentAction.Recommend)
            {
                if (request.talentId != 0 || TalentRules.Remaining(hero) < TalentRules.cost)
                    return null;

                while (TalentRules.Remaining(hero) >= TalentRules.cost)
                {
                    int id = TalentRules.Next(hero);
                    if (id == 0 || TalentRules.Check(hero, id) != 0)
                        return null;

                    hero.talents[id]++;
                }
            }
            else if (request.action == TalentAction.Refund)
            {
                if (!TalentRules.CanRefund(hero, request.talentId))
                    return null;

                hero.talents[request.talentId]--;
            }
            else
            {
                if (request.action != TalentAction.Learn || TalentRules.Check(hero, request.talentId) != 0)
                    return null;

                hero.talents[request.talentId]++;
            }

            foreach (var pair in saved)
            {
                if (pair.Value != hero.talents[pair.Key])
                    session.Execute("UPDATE hero_ranks SET level=? WHERE hero_id=? AND kind=1 AND id=?",
                        hero.talents[pair.Key], hero.heroId, pair.Key);
            }

            var current = TalentRules.Grants(hero);
            foreach (int skill in previous.Except(current))
                session.Execute("DELETE FROM hero_ranks WHERE hero_id=? AND kind=0 AND id=?", hero.heroId, skill);

            foreach (int skill in current.Except(previous))
                session.Execute("INSERT INTO hero_ranks VALUES(?,0,?,1)", hero.heroId, skill);

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

            return new TalentResponse
            {
                revision = revision + 1,
                hero = ReadHero(session, rows[0])
            };
        });
    }
}
