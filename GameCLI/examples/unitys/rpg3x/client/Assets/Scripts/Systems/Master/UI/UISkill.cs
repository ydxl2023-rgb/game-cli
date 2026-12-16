using System.Linq;
using Config;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scrollable skill rows and a fixed learning panel.</summary>
[Config("Assets/Data/Widgets/Skill/UISkill.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UISkill : UIWidget<VMSkill>
{
    [SerializeField]
    private HeroBook book;

    [SerializeField]
    private Button row;

    [SerializeField]
    private Text caption;

    [SerializeField]
    private Text progress;

    private int selected;

    /// <summary>Roster selection independent of the Home actor.</summary>
    public int selectedHeroId
    { get; private set; }

    /// <summary>Refresh the committed hero and keep the scroll position after learning.</summary>
    public bool Invalidate(MasterEntity entity, int heroId = 0)
    {
        if (!vm)
            return false;

        int id = heroId != 0 ? heroId : selectedHeroId != 0 ? selectedHeroId : entity.mainHeroId;
        var hero = entity.GetHero(id);
        if (!hero)
            return false;

        var character = Excel.characterConfig[hero.configurationId];
        var list = character.SkillList;
        var content = (RectTransform)row.transform.parent;
        if (selectedHeroId != id)
        {
            selected = list.First();
            selectedHeroId = id;
            content.anchoredPosition = Vector2.zero;
        }

        book.Roster(entity, id, entry => Send(new ReqSelectSkillHero { heroId = entry.heroId }));
        caption.text = CommonText.Get(Excel.BOOK_HERO,
            CommonText.GetLegacy(character.Name), hero.level);
        progress.text = CommonText.Get(Excel.BOOK_KNOWN, list.Count(value => hero.TryGetSkill(value, out _)), list.Count());
        content.sizeDelta = new Vector2(content.sizeDelta.x, list.Count() * 166 - 10);

        int index = 0;
        foreach (int key in list)
        {
            var config = Excel.skillConfig[key];
            var learned = hero.TryGetSkill(key, out var skill);
            int rank = learned ? skill.level : 0;
            var attr = Excel.skillAttrConfig[config.Attr * 100 + Mathf.Max(1, rank)];
            var button = HeroBook.Cell(row, index++);
            var name = CommonText.GetLegacy(config.Name);
            string distance = attr.MaxCastDistance > 0
                ? CommonText.Get(Excel.BOOK_RANGE, attr.MaxCastDistance) : CommonText.Get(Excel.BOOK_SELF);

            button.image.color = key == selected ? new Color32(255, 225, 149, 255) : new Color32(255, 249, 235, 200);
            button.transform.Find("Icon").GetComponent<Image>().sprite = book.Icon(config.Icon);
            button.transform.Find("Name").GetComponent<Text>().text = name;
            button.transform.Find("Stats").GetComponent<Text>().text = CommonText.Get(Excel.BOOK_CD, attr.cd, distance);
            var state = button.transform.Find("State").GetComponent<Text>();
            state.text = CommonText.Get(learned ? Excel.BOOK_LEARNED : Excel.BOOK_AVAILABLE);
            state.color = learned ? new Color32(139, 98, 62, 255) : new Color32(71, 121, 28, 255);
            button.onClick.AddListener(() =>
            {
                selected = key;
                Invalidate(entity, id);
            });

            if (selected != key)
                continue;

            int max = Excel.skillAttrConfig.Values.Count(value => value.GroupId == config.Attr);
            book.Describe(Excel.BOOK_SKILL, name, CommonText.Get(Excel.BOOK_LEVEL, rank, max),
                CommonText.GetLegacy(attr.Desc), CommonText.Get(config.CastCondition == "Staff"
                    ? Excel.BOOK_STAFF : Excel.BOOK_FREE), learned ? Excel.BOOK_LEARNED : Excel.BOOK_STUDY,
                learned ? null : () => Send(new ReqLearnSkill { heroId = id, skillId = key }));
        }

        for (int i = index + 1; i < content.childCount; i++)
            content.GetChild(i).gameObject.SetActive(false);

        vm.ResultText = string.Empty;

        return true;
    }

    /// <summary>Display the server result.</summary>
    public bool ShowResult(int textId)
    {
        if (!vm)
            return false;

        vm.ResultText = CommonText.Get(textId);

        return true;
    }

    /// <summary>Close the independent skill page.</summary>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqCloseSkill>;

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
