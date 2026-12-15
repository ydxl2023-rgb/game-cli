using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Entity;
using UnityEngine;

/// <summary>Synchronize committed inventory updates at Home frame boundaries.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Persistent hero identities awaiting a batch boundary.</summary>
    private readonly HashSet<int> pendingOutfits = new HashSet<int>();

    /// <summary>Last requested appearance per deployed actor.</summary>
    private readonly Dictionary<int, int> outfitVersions = new Dictionary<int, int>();

    /// <summary>Coalesce repeated changes while an earlier appearance is loading.</summary>
    public bool RefreshEquipment(int id)
    {
        return state == PlayWorldState.Fight && pendingOutfits.Add(id);
    }

    /// <summary>Restore custom outfits after recruitment, login or revival.</summary>
    private void QueueWornOutfit(HeroEntity entry)
    {
        var data = entry.Capture();
        if (data.talents.Values.Any(rank => rank > 0))
            RefreshTalents(entry.heroId);

        if (data.equipment.Values.Any(item => !EquipmentSystem.IsDefault(data, item)))
            pendingOutfits.Add(entry.heroId);
    }

    /// <summary>Replace base values without resetting active effects, health or mana.</summary>
    private void ApplyEquipment()
    {
        if (pendingOutfits.Count == 0)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var id in pendingOutfits.ToArray())
        {
            var entity = master.GetHero(id);
            bool leader = id == hero.heroId;
            if (leader && weaponLoading != null)
                continue;

            IActor actor = logic.actor;
            pendingOutfits.Remove(id);
            if (!leader && !logic.TryGetDefender(id, out actor))
                continue;

            ApplyHeroProperties(entity, actor);

            if (leader)
            {
                weaponPreviews = HomeWeaponPreview.Create(hero);
                requestedWeaponIndex = Mathf.Min(weaponIndex, weaponPreviews.Count - 1);
                weaponLoading = presentation.LoadAppearance(weaponPreviews[requestedWeaponIndex].avatar,
                    OnWeaponLoaded, OnWeaponLoadFailed);
            }
            else
                LoadDefenderOutfit(entity, actor.actorId);
        }
    }

    /// <summary>Replace one recruit's view without mutating the shared character template.</summary>
    private void LoadDefenderOutfit(HeroEntity entity, int actorId)
    {
        outfitVersions.TryGetValue(actorId, out int previous);
        int version = outfitVersions[actorId] = previous + 1;
        presentation.LoadAppearance(entity.GetAvatar(), shape =>
        {
            if (isClosing || isClosed || outfitVersions[actorId] != version
                || !presentation.TryGetView(actorId, out var view) || !view.gameObject.activeSelf)
                return false;

            presentation.ReplaceShape(actorId, shape);

            return true;
        }, Debug.LogException);
    }
}
