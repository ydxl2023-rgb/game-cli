using System;
using System.Collections.Generic;
using System.IO;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Roster, preview, stats and the original thirteen equipment slots.</summary>
public sealed class UICharacterInfo : MonoBehaviour
{
    /// <summary>Independent 3D preview.</summary>
    public UIModel model;

    /// <summary>Inactive roster cell.</summary>
    public UISkillHero portrait;

    /// <summary>Reusable item cells.</summary>
    public UIItemSlot[] slots;

    /// <summary>Numeric level beside the chart.</summary>
    public Text level;

    /// <summary>Detailed attributes panel.</summary>
    public GameObject stats;

    /// <summary>Value labels in the original panel order.</summary>
    public Text[] values;

    /// <summary>Five primary attributes.</summary>
    public CharacterRadar radar;

    /// <summary>Property order shared with the legacy labels.</summary>
    private static readonly UnitProperty[] properties =
    {
        UnitProperty.Strength, UnitProperty.Wit, UnitProperty.Stamina, UnitProperty.Agility,
        UnitProperty.Spirit, UnitProperty.Attack, UnitProperty.Defense, UnitProperty.HitRate,
        UnitProperty.DodgeRate, UnitProperty.BlockRate, UnitProperty.CriticalRate,
        UnitProperty.MaxHp, UnitProperty.MaxMp
    };

    /// <summary>Toggle the attributes panel.</summary>
    public Button expand;

    /// <summary>Roster cells indexed by hero identity.</summary>
    private readonly Dictionary<int, UISkillHero> portraits = new Dictionary<int, UISkillHero>();

    /// <summary>Reuse the existing hero portrait bindings for each owned hero.</summary>
    public void Bind(HeroEntity[] heroes, Action<int> select)
    {
        expand.onClick.AddListener(() => stats.SetActive(!stats.activeSelf));
        foreach (var entity in heroes)
        {
            var config = Config.Excel.characterConfig[entity.configurationId];
            var cell = Instantiate(portrait, portrait.transform.parent);
            cell.gameObject.SetActive(true);
            cell.Ref(new VMSkillHero
            {
                Portrait = "Assets/Data/Widgets/Skill/Icons/" + Path.GetFileName(config.HeadUrl) + ".png"
            });
            HeroBook.NamePortrait(cell.transform, entity, level.font);

            cell.GetComponent<Button>().onClick.AddListener(() => select(entity.heroId));
            portraits.Add(entity.heroId, cell);
        }
    }

    /// <summary>Refresh visible gear, derived values and preview.</summary>
    public void Show(HeroEntity entity, HeroData hero, UICharacter page)
    {
        foreach (var pair in portraits)
            pair.Value.vm.Scale = Vector3.one * (pair.Key == entity.heroId ? 1.1f : 1f);

        ShowStats(entity);

        for (int i = 0; i < slots.Length; i++)
        {
            hero.equipment.TryGetValue(i + 1, out var item);
            bool empty = item == null || EquipmentSystem.IsDefault(hero, item);
            page.Present(slots[i], empty ? null : item, true);
        }

        model.Apply(entity.GetAvatar());
    }

    /// <summary>Refresh growth values without reloading equipment or the preview.</summary>
    /// <param name="entity">Selected hero.</param>
    public void ShowStats(HeroEntity entity)
    {
        level.text = entity.level.ToString();
        for (int i = 0; i < properties.Length; i++)
        {
            var property = properties[i];
            var add = entity.GetProperty(property).GetAddValue() / (double)UnitEntity.GetPropertyScale(property);
            values[i].text = entity.GetPropertyValue(property).ToString("0.##");
            if (add != 0)
                values[i].text += $"<color=#65FF40>({add:+0.##;-0.##})</color>";
        }

        radar.Show(entity);
    }

    /// <summary>Display labels shared by the character and item detail panes.</summary>
    public static string Attribute(UnitProperty property)
    {
        return property switch
        {
            UnitProperty.MaxHp => "生命",
            UnitProperty.MaxMp => "法力",
            UnitProperty.Attack => "攻击",
            UnitProperty.Defense => "防御",
            UnitProperty.Strength => "力量",
            UnitProperty.Wit => "智力",
            UnitProperty.Stamina => "耐力",
            UnitProperty.Agility => "敏捷",
            UnitProperty.Spirit => "精神",
            UnitProperty.HitRate => "命中",
            UnitProperty.DodgeRate => "闪避",
            UnitProperty.BlockRate => "格挡",
            UnitProperty.CriticalRate => "暴击",
            _ => property.ToString()
        };
    }
}
