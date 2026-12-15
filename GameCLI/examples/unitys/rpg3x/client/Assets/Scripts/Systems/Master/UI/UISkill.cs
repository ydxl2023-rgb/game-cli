using System.Linq;
using Oathx.Widget;
using UnityEngine;

/// <summary>Displays learned skills and sends learning intentions.</summary>
[Config("Assets/Data/Widgets/Skill/UISkill.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UISkill : UIWidget<VMSkill>
{
    /// <summary>Original unlearned skill background effect.</summary>
    [SerializeField]
    private Material unlearnedMaterial;

    /// <summary>Persistent identities corresponding to the hero list.</summary>
    private int[] heroIds;

    /// <summary>Hero currently shown in the learning page.</summary>
    public int selectedHeroId
    { get; private set; }

    /// <summary>Refresh the selected hero and learning list.</summary>
    /// <param name="entity">Player roster.</param>
    /// <param name="heroId">Hero to select, or zero to preserve selection.</param>
    /// <returns>Whether the page was refreshed.</returns>
    public bool Invalidate(MasterEntity entity, int heroId = 0)
    {
        if (!vm)
            return false;

        selectedHeroId = heroId != 0 ? heroId : selectedHeroId != 0 ? selectedHeroId : entity.mainHeroId;
        var hero = entity.GetHero(selectedHeroId);
        if (!hero)
            return false;

        var roster = entity.GetUnlockHeros();
        heroIds = roster.Select(value => value.heroId).ToArray();
        var heros = new VList<VMSkillHero>();
        foreach (var entry in roster)
        {
            heros.Add(new VMSkillHero
            {
                Portrait = "Assets/Data/Widgets/Skill/Icons/"
                    + (string.IsNullOrEmpty(Config.Excel.characterConfig[entry.configurationId].HeadUrl)
                        ? "common_empty" : System.IO.Path.GetFileName(
                            Config.Excel.characterConfig[entry.configurationId].HeadUrl)) + ".png",
                Scale = Vector3.one * (entry.heroId == selectedHeroId ? 1.1f : 1f)
            });
        }

        vm.Heros = heros;
        var skills = new VList<VMSkillEntry>();
        foreach (var id in Config.Excel.characterConfig[hero.configurationId].SkillList)
        {
            var config = Config.Excel.skillConfig[id];
            var learned = hero.TryGetSkill(id, out var skill);
            var level = learned ? skill.level : 0;
            var attr = Config.Excel.skillAttrConfig[config.Attr * 100 + (learned ? level : 1)];
            var maximum = Config.Excel.skillAttrConfig.Values.Count(value => value.GroupId == config.Attr);
            var currentHeroId = hero.heroId;
            var currentSkillId = id;

            skills.Add(new VMSkillEntry
            {
                SkillName = CommonText.Get(Config.Excel.SKILL_NAME_LEVEL, level, maximum,
                    CommonText.GetLegacy(config.Name)),
                Description = attr.Desc == 0 ? string.Empty : CommonText.GetLegacy(attr.Desc),
                Icon = "Assets/Data/Widgets/Skill/Icons/" + (string.IsNullOrEmpty(config.Icon)
                    ? "common_empty" : System.IO.Path.GetFileName(config.Icon)) + ".png",
                LearnVisible = !learned,
                LearnedVisible = learned,
                BackgroundMaterial = learned ? UnityEngine.UI.Graphic.defaultGraphicMaterial : unlearnedMaterial,
                LearnClick = sender => Send(new ReqLearnSkill { heroId = currentHeroId, skillId = currentSkillId })
            });
        }

        vm.Skills = skills;

        return true;
    }

    /// <summary>Display the result of a learning request.</summary>
    /// <param name="textId">Configured feedback text.</param>
    /// <returns>Whether the message was displayed.</returns>
    public bool ShowResult(int textId)
    {
        if (!vm)
            return false;

        vm.ResultText = CommonText.Get(textId);

        return true;
    }

    /// <summary>Bind page actions.</summary>
    /// <returns>True after binding.</returns>
    protected override bool Bind()
    {
        MetadataSyncFactory.GetSingleton().Register(nameof(SyncMaterial), new SyncMaterial());

        vm.CloseClick = Send<ReqCloseSkill>;
        vm.HeroClick = (sender, index) => Send(new ReqSelectSkillHero { heroId = heroIds[index] });
        vm.HeroTemplate = false;
        vm.SkillTemplate = false;

        return true;
    }
}

/// <summary>Open skill learning.</summary>
public sealed class ReqOpenSkill : UIRequestEvent
{
    /// <summary>Optional hero selected in the roster.</summary>
    public int heroId;
}

/// <summary>Close skill learning.</summary>
public sealed class ReqCloseSkill : UIRequestEvent
{
}

/// <summary>Select a roster hero.</summary>
public sealed class ReqSelectSkillHero : UIRequestEvent
{
    /// <summary>Persistent hero identity.</summary>
    public int heroId { get; set; }
}

/// <summary>Learn a configured skill for the selected hero.</summary>
public sealed class ReqLearnSkill : UIRequestEvent
{
    /// <summary>Persistent hero identity.</summary>
    public int heroId { get; set; }

    /// <summary>Configured skill identity.</summary>
    public int skillId { get; set; }
}
