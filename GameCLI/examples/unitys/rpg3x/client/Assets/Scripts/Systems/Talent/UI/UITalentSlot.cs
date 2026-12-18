using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One legacy talent node and its downward connector.</summary>
public sealed class UITalentSlot : UIWidget<VMTalentSlot>
{
    /// <summary>Click area.</summary>
    public Button button;

    /// <summary>Talent name.</summary>
    public Text label;

    /// <summary>Current and maximum rank.</summary>
    public Text rank;

    /// <summary>Icon tint indicates availability.</summary>
    public Image icon;

    /// <summary>Original sliced vertical link.</summary>
    public RectTransform arrow;

    /// <summary>Install one immutable definition for this window.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <param name="learn">Click callback for this position.</param>
    public void BindTalent(int id, UnityEngine.Events.UnityAction learn)
    {
        var entry = Config.Excel.talentConfig[id];
        label.text = CommonText.GetLegacy(entry.Name);
        arrow.gameObject.SetActive(false);

        Ref(new VMTalentSlot
        {
            Icon = "Assets/Data/Widgets/Skill/Icons/"
                + System.IO.Path.GetFileName(entry.Icon).ToLowerInvariant() + ".png"
        });
        button.onClick.AddListener(learn);
    }

    /// <summary>Refresh the rank without reloading its sprite.</summary>
    /// <param name="hero">Current hero snapshot.</param>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    public void Refresh(HeroData hero, int id)
    {
        int limit = TalentRules.Limit(id);
        rank.text = limit == 0 ? "—" : hero.talents[id] + "/" + limit;
        icon.color = limit > 0 && TalentRules.Unlocked(hero, id) ? Color.white : Color.gray;
        rank.color = hero.talents[id] > 0 ? Color.green : Color.white;
    }

    /// <summary>Extend the original arrow to the linked slot.</summary>
    /// <param name="target">Linked node below this slot.</param>
    public void Link(UITalentSlot target)
    {
        var end = (RectTransform)target.transform;
        var start = (RectTransform)transform;
        arrow.offsetMin = new Vector2(arrow.offsetMin.x, end.anchoredPosition.y - start.anchoredPosition.y);

        arrow.gameObject.SetActive(true);
    }
}
