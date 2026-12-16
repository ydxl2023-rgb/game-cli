using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Config;

/// <summary>Detached weapon appearances used only by the Home keyboard preview.</summary>
public sealed class HomeWeaponPreview
{
    /// <summary>Controller code name displayed by the debug preview.</summary>
    public string name
    { get; private set; }

    /// <summary>Appearance without changes to owned equipment or persistence.</summary>
    public UnitAvatar avatar
    { get; private set; }

    /// <summary>Character template supplying temporary preview skills.</summary>
    public int skillCharacterId
    { get; private set; }

    /// <summary>Build the unarmed, equipped and alternate stances without changing inventory.</summary>
    /// <param name="hero">Hero whose body equipment remains unchanged.</param>
    /// <returns>Unarmed stance first, then the equipped and alternate weapon previews.</returns>
    public static IReadOnlyList<HomeWeaponPreview> Create(HeroEntity hero)
    {
        var current = hero.GetAvatar();

        var result = new List<HomeWeaponPreview>
        {
            new HomeWeaponPreview
            {
                name = Path.GetFileNameWithoutExtension(current.overrideController),
                avatar = current,
                skillCharacterId = hero.configurationId
            }
        };

        var controllers = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { current.overrideController };
        var candidates = new List<UnitAvatar> { hero.GetAvatar(Array.Empty<int>()) };
        var groups = Excel.itemConfig.Values.Where(item =>
            (item.PartType == UnitEquipmentParts.weapon || item.PartType == UnitEquipmentParts.assistant)
            && item.OverrideController.IndexOf("/Boy01/", StringComparison.OrdinalIgnoreCase) >= 0)
            .GroupBy(item => item.OverrideController, StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups)
        {
            var weapons = group.GroupBy(item => item.PartType)
                .Select(parts => parts.OrderBy(item => item.ID).First()).OrderBy(item => item.PartType).ToList();
            if (!weapons.Any(item => item.PartType == UnitEquipmentParts.weapon))
            {
                int mainHand;
                if (hero.TryGetEquipment(UnitEquipmentParts.weapon, out var equipped))
                    mainHand = equipped.configurationId;
                else
                    mainHand = Excel.characterConfig[hero.configurationId].Equips.First(id =>
                        Excel.itemConfig[id].PartType == UnitEquipmentParts.weapon);

                weapons.Insert(0, Excel.itemConfig[mainHand]);
            }

            candidates.Add(hero.GetAvatar(weapons.Select(item => item.ID).ToArray()));
        }

        foreach (var candidate in candidates.OrderBy(value => value.overrideController, StringComparer.Ordinal))
        {
            if (controllers.Add(candidate.overrideController))
            {
                result.Insert(candidate.armed ? result.Count : 0, new HomeWeaponPreview
                {
                    name = Path.GetFileNameWithoutExtension(candidate.overrideController),
                    avatar = candidate,
                    skillCharacterId = FindSkillCharacter(candidate.overrideController, hero.configurationId)
                });
            }
        }

        return result;
    }

    /// <summary>Match authored hand equipment to a weapon controller.</summary>
    /// <param name="controller">Resolved preview controller.</param>
    /// <param name="fallbackId">Original hero template when no profile exists.</param>
    /// <returns>Lowest matching playable character identifier.</returns>
    public static int FindSkillCharacter(string controller, int fallbackId)
    {
        foreach (var character in Excel.characterConfig.Values.Where(value => value.Type == 1)
            .OrderBy(value => value.ID))
        {
            string resolved = character.OverrideController;
            foreach (var item in character.Equips.Select(id => Excel.itemConfig[id]).OrderBy(value => value.PartType))
            {
                if ((item.PartType == UnitEquipmentParts.weapon || item.PartType == UnitEquipmentParts.assistant)
                    && !string.IsNullOrEmpty(item.OverrideController))
                    resolved = item.OverrideController;
            }

            if (string.Equals(resolved, controller, StringComparison.OrdinalIgnoreCase))
                return character.ID;
        }

        return fallbackId;
    }
}
