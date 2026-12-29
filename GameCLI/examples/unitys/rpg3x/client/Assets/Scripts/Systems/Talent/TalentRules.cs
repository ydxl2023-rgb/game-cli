using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json.Linq;

/// <summary>One atomic talent edit.</summary>
public enum TalentAction
{
    Learn,
    Refund,
    Recommend
}

/// <summary>Shared allocation rules for the UI and local server.</summary>
public static class TalentRules
{
    private static IReadOnlyDictionary<int, Config.Task> source;
    private static Dictionary<int, TaskParameters> contracts;

    /// <summary>One character template per specialization, including story companions.</summary>
    public static IReadOnlyDictionary<int, TaskParameters> Contracts
    {
        get
        {
            if (source != Excel.taskConfig)
            {
                contracts = Excel.taskConfig.Values.Where(task => task.Condition == "ReceiveFreeHero")
                    .Select(task => TaskParameters.Definition(task.ID))
                    .Where(rule => !string.IsNullOrEmpty(rule.specialization))
                    .ToDictionary(rule => rule.heroConfigId);
                source = Excel.taskConfig;
            }

            return contracts;
        }
    }

    /// <summary>Rescue companions belong to the roster but never to a service counter.</summary>
    public static IEnumerable<TaskParameters> StationOffers(int facilityId)
    {
        return Contracts.Values.Where(rule => !rule.joinAtRescue && rule.facilityId == facilityId);
    }

    /// <summary>Share an existing rig without sharing talents or roster identity.</summary>
    public static int Appearance(int character)
    {
        return Contracts.TryGetValue(character, out var rule) ? rule.appearanceId : character;
    }

    /// <summary>Price of one rank.</summary>
    public static int cost
    {
        get
        {
            return int.Parse(Excel.propConstById(Excel.CONST_TALENT_COST).Value);
        }
    }

    /// <summary>Spent points are derived from ranks, including after re-login.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <returns>Points invested across all ranks.</returns>
    public static int Spent(HeroData hero)
    {
        return hero.talents.Values.Sum() * cost;
    }

    /// <summary>Unspent points for this hero's current level.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <returns>Available points.</returns>
    public static int Remaining(HeroData hero)
    {
        int initial = int.Parse(Excel.propConstById(Excel.CONST_TALENT_INITIAL).Value);
        int perLevel = int.Parse(Excel.propConstById(Excel.CONST_TALENT_PER_LEVEL).Value);

        return System.Math.Min(SingleTree(hero.configurationId) ? Plan(hero.configurationId).Length : 51, initial + (hero.level - 1) * perLevel) - Spent(hero);
    }

    /// <summary>Only consecutive configured ranks are learnable.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <returns>Highest consecutive configured rank.</returns>
    public static int Limit(int id)
    {
        int group = Excel.talentConfig[id].AttrId;
        int rank = 0;
        while (Excel.talentAttrConfig.ContainsKey(group * 100 + rank + 1))
            rank++;

        return rank;
    }

    /// <summary>Check a prerequisite and the invested ranks in earlier tiers.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <returns>Whether all requirements are satisfied.</returns>
    public static bool Unlocked(HeroData hero, int id)
    {
        return Requirement(hero, id) == null;
    }

    /// <summary>Only earlier tiers in the same branch contribute to its gate.</summary>
    public static string Requirement(HeroData hero, int id)
    {
        var rule = Rule(id);
        if (rule[2] != 0 && !hero.talents.TryGetValue(rule[2], out _))
            return CommonText.Get(Excel.TALENT_NONE);

        if (rule[2] != 0 && hero.talents[rule[2]] == 0)
            return CommonText.Get(Excel.BOOK_PRE, CommonText.Get(Excel.talentConfig[rule[2]].Name));

        if (Invested(hero, rule[0], rule[1]) < rule[1])
            return CommonText.Get(Excel.BOOK_NEED, rule[1]);

        return null;
    }

    /// <summary>Branch, tier, prerequisite, title and atlas cell.</summary>
    public static int[] Rule(int id)
    {
        return Newtonsoft.Json.JsonConvert.DeserializeObject<int[]>(Excel.talentConfig[id].Condition);
    }

    /// <summary>Sum ranks in one specialization.</summary>
    public static int Invested(HeroData hero, int branch, int threshold = int.MaxValue)
    {
        int count = 0;
        foreach (var entry in hero.talents)
        {
            if (entry.Value == 0)
                continue;

            var rule = Rule(entry.Key);
            if (rule[0] == branch && rule[1] < threshold)
                count += entry.Value;
        }

        return count;
    }

    /// <summary>Return the display reason for an unavailable rank, or zero.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <returns>Zero when allowed, otherwise a message key.</returns>
    public static int Check(HeroData hero, int id)
    {
        if (!hero.talents.TryGetValue(id, out int level) || Limit(id) == 0)
            return Excel.TALENT_NONE;
        if (level >= Limit(id))
            return Excel.TALENT_FULL;
        if (!Unlocked(hero, id))
            return Excel.TALENT_LOCKED;
        if (cost <= 0 || Remaining(hero) < cost)
            return Excel.TALENT_LACK;

        return 0;
    }

    /// <summary>First unlearned skill introduced by this experience settlement.</summary>
    public static int Guide(HeroData hero, int previousLevel)
    {
        if (hero.configurationId != Excel.CHAR_WARRIOR || Remaining(hero) < cost)
            return 0;

        var steps = Newtonsoft.Json.JsonConvert.DeserializeObject<int[][]>(Excel.propConstById(Excel.CONST_GUARD_GUIDE).Value);
        foreach (var step in steps)
        {
            int id = step[1];
            if (step[0] > previousLevel && step[0] <= hero.level && hero.talents[id] == 0 && Unlocked(hero, id))
                return id;
        }

        return 0;
    }

    /// <summary>These professions earn their additional skills exclusively through one tree.</summary>
    public static bool SingleTree(int character)
    {
        return character == Excel.CHAR_WARRIOR || CompanionTree(character);
    }

    public static bool CompanionTree(int character)
    {
        return Contracts.ContainsKey(character);
    }

    private static int[] Plan(int character)
    {
        if (Contracts.TryGetValue(character, out var rule) && rule.plan != null)
            return rule.plan;

        int key = character switch
        {
            Excel.CHAR_ROBBERS => Excel.CONST_ROGUE_PLAN,
            Excel.CHAR_PASTOR => Excel.CONST_PRIEST_PLAN,
            _ => Excel.CONST_GUARD_PLAN
        };

        return Newtonsoft.Json.JsonConvert.DeserializeObject<int[]>(Excel.propConstById(key).Value);
    }

    /// <summary>Specialists with an opening plan begin with its first rank.</summary>
    public static void LearnStarter(HeroData hero)
    {
        if ((hero.configurationId == Excel.CHAR_PASTOR || Contracts.TryGetValue(hero.configurationId, out var rule)
            && rule.plan != null) && Remaining(hero) >= cost)
        {
            hero.talents[Next(hero)]++;
            foreach (int grant in Grants(hero))
                hero.skills[grant] = 1;
        }
    }

    /// <summary>Find the first missing rank without replacing player choices.</summary>
    public static int Next(HeroData hero)
    {
        if (!SingleTree(hero.configurationId))
            return 0;

        var ranks = new Dictionary<int, int>();
        foreach (int id in Plan(hero.configurationId))
        {
            ranks.TryGetValue(id, out int rank);
            ranks[id] = rank + 1;

            if (hero.talents[id] <= rank && Unlocked(hero, id))
                return id;
        }

        return 0;
    }

    /// <summary>Check prerequisites and tier costs after removing one point.</summary>
    public static bool CanRefund(HeroData hero, int id)
    {
        if (!hero.talents.TryGetValue(id, out int rank) || rank == 0)
            return false;

        hero.talents[id]--;
        bool valid = hero.talents.All(pair => pair.Value == 0 || Unlocked(hero, pair.Key));
        hero.talents[id]++;

        return valid;
    }

    /// <summary>Skill grants belonging exclusively to the allocated ranks.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <returns>Skills exclusive to this talent allocation.</returns>
    public static HashSet<int> Grants(HeroData hero)
    {
        var skills = new HashSet<int>();
        var character = Excel.characterConfig[hero.configurationId];
        foreach (var pair in hero.talents)
        {
            if (pair.Value == 0)
                continue;

            int key = Excel.talentConfig[pair.Key].AttrId * 100 + pair.Value;
            foreach (var effect in JArray.Parse(Excel.talentAttrConfig[key].Effects))
            {
                if ((string)effect[0] == "AddSkill")
                    skills.Add((int)effect[1]);
            }
        }

        skills.ExceptWith(character.Skills);
        if (!SingleTree(hero.configurationId))
            skills.ExceptWith(character.SkillList);

        return skills;
    }
}
