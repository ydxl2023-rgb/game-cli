using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>Owns persistent hero instances independently of their scene actors.</summary>
public sealed class HeroCollectionEntity : XEntity
{
    /// <summary>Owned additional heroes keyed by configuration identity.</summary>
    private readonly Dictionary<int, HeroEntity> members = new Dictionary<int, HeroEntity>();

    /// <summary>The existing primary hero, including its pre-recruitment empty identity.</summary>
    public HeroEntity primary
    { get; private set; }

    /// <summary>Number of actually recruited heroes.</summary>
    public int count
    { get { return members.Count + (primary.configurationId == 0 ? 0 : 1); } }

    /// <summary>Creates the roster from the existing aggregate save.</summary>
    /// <param name="saved">Committed village save.</param>
    public HeroCollectionEntity(HomeVillageSave saved)
    {
        primary = new HeroEntity(saved);
        Restore(saved);
    }

    /// <summary>Releases each owned hero exactly once.</summary>
    public override void Destroy()
    {
        primary.Destroy();
        foreach (var hero in members.Values)
            hero.Destroy();

        members.Clear();

        base.Destroy();
    }

    /// <summary>Gets the owned hero used to freeze battle health.</summary>
    /// <param name="heroId">Owned hero configuration key.</param>
    /// <returns>The owned hero, or null when the roster has no matching instance.</returns>
    public HeroEntity Find(int heroId)
    {
        return primary.configurationId == heroId ? primary : members.TryGetValue(heroId, out var hero) ? hero : null;
    }

    /// <summary>Checks actual hero ownership rather than task completion or visible models.</summary>
    /// <param name="heroId">Hero configuration identity.</param>
    /// <returns>Whether this hero is in the persistent roster.</returns>
    public bool Contains(int heroId)
    {
        return heroId != 0 && (primary.configurationId == heroId || members.ContainsKey(heroId));
    }

    /// <summary>Returns owned hero identities without exposing the mutable collection.</summary>
    /// <returns>A detached identity list.</returns>
    public int[] GetHeroIds()
    {
        var ids = members.Keys.ToList();
        if (primary.configurationId != 0)
            ids.Insert(0, primary.configurationId);

        return ids.ToArray();
    }

    /// <summary>Applies a configured AutoUse hero reward inside the caller's aggregate transaction.</summary>
    /// <param name="next">Detached village candidate, including other rewards in the same batch.</param>
    /// <param name="result">Existing recruitment result definition and original activation item.</param>
    /// <param name="amount">Number of activation items in this reward.</param>
    /// <param name="taskId">Task receipt committed by the caller with the complete batch.</param>
    public void ActivateReward(HomeVillageSave next, Config.RecruitResult result, long amount, int taskId)
    {
        if (amount <= 0 || result.AutoUseItemID <= 0 || result.ChipID <= 0 || result.DuplicateFragments <= 0
            || !Config.Excel.recruitHeroConfig.ContainsKey(result.ID)
            || !Config.Excel.blacksmithHeroConfig.ContainsKey(result.ID))
            throw new InvalidOperationException("Hero activation reward configuration is incomplete.");

        bool owned = next.heroId == result.ID || next.recruit.heroes.Contains(result.ID);
        long duplicates = amount - (owned ? 0 : 1);
        long fragments = checked(duplicates * result.DuplicateFragments);
        next.items.TryGetValue(result.ChipID, out long pieces);
        next.items[result.ChipID] = checked(pieces + fragments);
        if (!owned)
            next.recruit.heroes.Add(result.ID);

        next.recruit.pendingRewards.Add(new HeroRewardReceipt {
            taskId = taskId,
            itemId = result.AutoUseItemID,
            heroId = result.ID,
            newHero = !owned,
            fragments = fragments
        });
    }

    /// <summary>Updates primary data and materializes newly committed recruits.</summary>
    /// <param name="saved">Authoritative village snapshot.</param>
    public void Restore(HomeVillageSave saved)
    {
        primary.Restore(saved);
        foreach (int id in saved.recruit.heroes)
        {
            if (id == saved.heroId)
                continue;

            var definition = Config.Excel.recruitHeroConfig[id];

            var data = new HomeVillageSave {
                heroId = id,
                healthPercent = saved.recruit.health.TryGetValue(id, out int hp) ? hp : definition.InitialHealthPercent,
                heroGold = HomeVillageEntity.ReadHeroGold(saved, id)
            };

            if (members.TryGetValue(id, out var hero))
                hero.Restore(data);
            else
                members.Add(id, new HeroEntity(data));
        }
    }
}
