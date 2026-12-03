using System;
using System.Linq;
using Config;

/// <summary>Read the configuration dictionaries installed by GamePlugin in Play Mode.</summary>
public static class Rpg3xCombatConfigVerification
{
    public static string Inspect()
    {
        var warrior = Excel.propCharacterById(Excel.CHAR_WARRIOR);
        var attr = Excel.propAttrById(warrior.Attr + 1);
        var skill = Excel.propSkillById(warrior.Skills.First());
        var rank = Excel.propSkillAttrById(skill.Attr * 100 + 1);
        var monster = Excel.propCharacterById(21001);
        var factor = Excel.propAttrFactorById(monster.AttrFactor);
        var copy = Excel.propCopyById(10001);
        var chapter = Excel.propChapterById(copy.ChapterId);
        var level = Excel.propLevelById(chapter.Levels.First());
        var scene = Excel.propSceneById(level.SceneID);
        if (Excel.characterConfig.Count != 31 || attr.ID != 110001 || attr.Hp != 203
            || skill.ID != 11001 || rank.ID != 1100101 || rank.DamageRate != 10
            || factor.ID != 100001 || Math.Abs(factor.Hp - 0.2) > 1e-12
            || scene.ID != 30001 || Excel.propSceneById(Excel.SCENE_HOME).Path != Excel.propSceneById(10002).Path)
            throw new InvalidOperationException("Combat configuration differs from v0.");
        return $"Warrior {warrior.ID}, HP {attr.Hp}, skill {skill.ID}, rank {rank.ID}, damage rate {rank.DamageRate}, monster HP factor {factor.Hp}, copy {copy.ID}, chapter {chapter.ID}, level {level.ID}, scene {scene.ID}";
    }
}
