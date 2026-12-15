using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json.Linq;

/// <summary>Shared allocation rules for the UI and local server.</summary>
public static class TalentRules
{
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

        return initial + (hero.level - 1) * perLevel - Spent(hero);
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

    /// <summary>Legacy AND groups compare level or allocated points with a minimum.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <returns>Whether all requirements are satisfied.</returns>
    public static bool Unlocked(HeroData hero, int id)
    {
        var group = JArray.Parse(Excel.talentConfig[id].Condition);
        if ((int)group[0] != 0)
            return false;

        foreach (var test in group[1])
        {
            if ((string)test[0] != "Attr" || (int)test[2] != 4)
                return false;

            int value = (UnitProperty)(int)test[1] switch
            {
                UnitProperty.Level => hero.level,
                UnitProperty.Talent => Spent(hero),
                _ => -1
            };

            if (value < (int)test[3])
                return false;
        }

        return true;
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
        skills.ExceptWith(character.SkillList);

        return skills;
    }
}
