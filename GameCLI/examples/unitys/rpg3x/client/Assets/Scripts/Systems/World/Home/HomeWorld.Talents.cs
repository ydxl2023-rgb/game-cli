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

    /// <summary>Skills installed by talents on each deployed defender.</summary>
    private readonly Dictionary<int, HashSet<int>> defenderGrants = new Dictionary<int, HashSet<int>>();

    /// <summary>Schedule a refresh without replacing the actor's appearance.</summary>
    /// <param name="id">Configuration or persistent identity for the requested operation.</param>
    /// <returns>True for a newly queued hero.</returns>
    public bool RefreshTalents(int id)
    {
        return pendingTalents.Add(id);
    }

    /// <summary>Preserve resource pools and active modifiers.</summary>
    /// <param name="entity">Source of calculated hero attributes.</param>
    /// <param name="actor">Deployed combat actor.</param>
    private void ApplyHeroProperties(HeroEntity entity, IActor actor)
    {
        logic.InstallTalents(actor, entity.Capture().talents);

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
