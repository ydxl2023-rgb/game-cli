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
            if (request.reset)
            {
                if (request.talentId != 0 || TalentRules.Spent(hero) == 0)
                    return null;

                foreach (int key in hero.talents.Keys.ToArray())
                    hero.talents[key] = 0;

                session.Execute("UPDATE hero_ranks SET level=0 WHERE hero_id=? AND kind=1", hero.heroId);
            }
            else
            {
                if (TalentRules.Check(hero, request.talentId) != 0)
                    return null;

                hero.talents[request.talentId]++;

                session.Execute("UPDATE hero_ranks SET level=level+1 WHERE hero_id=? AND kind=1 AND id=?",
                    hero.heroId, request.talentId);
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
