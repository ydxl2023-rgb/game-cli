using System;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Render;

/// <summary>Peaceful and armed appearances of the same village chief.</summary>
public static class HomeWeaponPreview
{
    /// <summary>Use the hero's sword and shield, falling back to the class equipment for old outfits.</summary>
    public static UnitAvatar[] Create(HeroEntity hero)
    {
        var armed = hero.GetAvatar();
        if (WorldEventConfiguration.ResolveWeaponCondition(armed.overrideController) != SkillCastCondition.SwordShield)
        {
            var weapons = Config.Excel.characterConfig[hero.configurationId].Equips
                .Where(id => Config.Excel.itemConfig[id].PartType is UnitEquipmentParts.weapon or UnitEquipmentParts.assistant);
            armed = hero.GetAvatar(weapons.ToArray());
        }

        var peaceful = hero.GetAvatar(Array.Empty<int>());
        peaceful.attachments = armed.attachments;

        return new[] { peaceful, armed };
    }

    /// <summary>Keep the chief's hands free without changing the combat grip.</summary>
    public static void CarryOnBack(ActorShape shape)
    {
        shape.SetWeaponDrawn(false, shape.GetBoneNogPoint("41"), shape.GetBoneNogPoint("40"));
    }
}
