using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Entity;

/// <summary>Apply server-confirmed talents only between simulation batches.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Coalesce updates by hero until the worker finishes.</summary>
    private readonly HashSet<int> pendingTalents = new HashSet<int>();

    /// <summary>Hero identities with updated experience or level.</summary>
    private readonly HashSet<int> pendingProgress = new HashSet<int>();

    /// <summary>Highest acknowledged invasion kill awaiting the next simulation boundary.</summary>
    private long confirmedKills;

    /// <summary>Restore after HUD installation and only sample navigation between worker batches.</summary>
    private List<HomeLoot> pendingLoot;

    /// <summary>Skills installed by talents on each deployed defender.</summary>
    private readonly Dictionary<int, HashSet<int>> defenderGrants = new Dictionary<int, HashSet<int>>();

    /// <summary>Schedule a refresh without replacing the actor's appearance.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <returns>True for a newly queued hero.</returns>
    public bool RefreshTalents(int id)
    {
        return pendingTalents.Add(id);
    }

    /// <summary>Coalesce kill receipts while battle is processing a batch.</summary>
    /// <param name="receipt">Durable checkpoint and affected party.</param>
    /// <returns>True when queued.</returns>
    public bool QueueProgress(HomeKillsSettled receipt)
    {
        confirmedKills = Math.Max(confirmedKills, receipt.count);
        pendingLoot = XEntityManager.GetSingleton().QueryEntity<MasterEntity>().homeWorld.groundLoot;
        foreach (var pair in receipt.rewards.items)
        {
            var product = TownProducts.current.BagProduct(pair.Key);
            if (product != null)
            {
                var world = inputWorld;
                battleThread.SendInput(() => world.StorePortion(product.id, pair.Value));
            }
        }

        foreach (var item in receipt.rewards.heroes)
            pendingProgress.Add(item.heroId);

        return true;
    }

    /// <summary>Update base stats without resetting current health, buffs, skills or animation.</summary>
    private void ApplyProgress()
    {
        if (pendingLoot != null && fireRules != null)
        {
            presentation.ScatterLoot(logic, pendingLoot);
            pendingLoot = null;
        }

        if (confirmedKills == 0)
            return;

        logic.ConfirmKills(confirmedKills);
        confirmedKills = 0;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var id in pendingProgress)
        {
            var entity = master.GetHero(id);
            logic.ApplySatietyLimit(id, entity.satietyMax);
            var unit = logic.actor;
            if (id != hero.heroId && !logic.TryGetDefender(id, out unit))
                continue;

            if (unit.GetPropertyValue((int)UnitProperty.Level).Float != entity.level)
                UpdateBaseValues(entity, unit);
            else
                unit.SetPropertyBaseValue((int)UnitProperty.Experience, ToFixed(entity.experience));
        }

        pendingProgress.Clear();
    }

    /// <summary>Preserve resource pools and active modifiers.</summary>
    /// <param name="entity">Source of calculated hero attributes.</param>
    /// <param name="actor">Deployed combat actor.</param>
    private void ApplyHeroProperties(HeroEntity entity, IActor actor)
    {
        logic.InstallTalents(actor, entity.Capture().talents);
        UpdateBaseValues(entity, actor);
    }

    /// <summary>Refresh persistent properties while retaining active modifiers.</summary>
    /// <param name="entity">Committed roster member.</param>
    /// <param name="actor">Deployed actor.</param>
    private static void UpdateBaseValues(HeroEntity entity, IActor actor)
    {
        foreach (UnitProperty property in Enum.GetValues(typeof(UnitProperty)))
        {
            if (property != UnitProperty.Hp && property != UnitProperty.Mp
                && actor.TryGetProperty((int)property, out _))
                actor.SetPropertyBaseValue((int)property, ToFixed(entity.GetPropertyValue(property)));
        }
    }

    /// <summary>Update deployed heroes without changing the active weapon.</summary>
    private void ApplyTalents()
    {
        if (pendingTalents.Count == 0)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (int id in pendingTalents)
        {
            var entity = master.GetHero(id);
            if (id == hero.heroId)
            {
                ApplyHeroProperties(entity, logic.actor);
                RefreshSkills(id);
            }
            else if (logic.TryGetDefender(id, out var defender))
            {
                ApplyHeroProperties(entity, defender);
                if (TalentRules.CompanionTree(entity.configurationId))
                    continue;

                var grants = TalentRules.Grants(entity.Capture());
                if (defenderGrants.TryGetValue(id, out var previous))
                {
                    foreach (int skillId in previous.Except(grants))
                        defender.RemoveSkill(skillId);
                }

                defenderGrants[id] = grants;

                foreach (int skillId in grants.OrderBy(value => value))
                {
                    if (defender.TryGetSkill(skillId, out _))
                        continue;

                    var skill = logic.CreateSkill(skillId, 1);
                    skill.ownerActorId = defender.actorId;

                    defender.AddSkill(skill);
                }
            }
        }

        pendingTalents.Clear();
    }
}
