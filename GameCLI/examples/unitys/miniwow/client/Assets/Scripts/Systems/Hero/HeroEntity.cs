using Oathx.Entity;
using System;

/// <summary>Persistent hero identity and local recovery data, separate from scene actors.</summary>
public sealed class HeroEntity : XEntity
{
    /// <summary>Hero configuration ID; zero means no hero has been recruited.</summary>
    public int configurationId
    { get; private set; }

    /// <summary>Original configured starting stars; local star-upgrade transactions are not implemented.</summary>
    public int initialStar
    { get; private set; }

    /// <summary>Normalized offline health, not an inferred original combat attribute.</summary>
    public int healthPercent
    { get; private set; }

    /// <summary>Personal currency used to pay for treatment.</summary>
    public long gold
    { get; private set; }

    /// <summary>Persistent hospital operation.</summary>
    public HeroRecoveryPhase recovery
    { get; private set; }

    /// <summary>UTC deadline retained across runtime recreation.</summary>
    private long healingEndTicks;

    /// <summary>Remaining configured recovery time.</summary>
    public float remainingSeconds
    {
        get {
            return (float)Math.Max(0,
                (healingEndTicks - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond);
        }
    }

    /// <summary>Restores detached committed recovery data.</summary>
    /// <param name="saved">Committed hero recovery data.</param>
    /// <param name="heroId">Owned identity, or zero for the primary hero.</param>
    public HeroEntity(HomeVillageSave saved, int heroId = 0)
    {
        Restore(saved, heroId);
    }

    /// <summary>Reads the existing authoritative integer health percentage for one owned hero.</summary>
    /// <param name="saved">Committed or detached village aggregate.</param>
    /// <param name="heroId">Actual owned hero identity.</param>
    /// <returns>Health in percentage points, with capacity one hundred; zero for an absent hero.</returns>
    public static int ReadHealth(HomeVillageSave saved, int heroId)
    {
        if (heroId <= 0)
            return 0;

        if (heroId == saved.heroId)
            return saved.healthPercent;

        if (!saved.recruit.heroes.Contains(heroId))
            return 0;

        return saved.recruit.health.TryGetValue(heroId, out int health)
            ? health : Config.Excel.recruitHeroConfig[heroId].InitialHealthPercent;
    }

    /// <summary>Applies medicine percentage points to the unique existing health source.</summary>
    /// <param name="next">Detached candidate committed with payment and service receipts.</param>
    /// <param name="heroId">Actual living owner.</param>
    /// <param name="percent">Frozen positive medicine effect.</param>
    /// <returns>Actual percentage points recovered after the one hundred point limit.</returns>
    internal static int RecoverHealth(HomeVillageSave next, int heroId, int percent)
    {
        int before = ReadHealth(next, heroId);
        if (before <= 0 || percent <= 0)
            return 0;

        int after = Math.Min(100, checked(before + percent));
        if (heroId == next.heroId)
            next.healthPercent = after;
        else
            next.recruit.health[heroId] = after;

        return after - before;
    }

    /// <summary>Applies committed data while preserving the owned hero entity instance.</summary>
    /// <param name="saved">Committed transaction state.</param>
    /// <param name="heroId">Owned identity, or zero for the primary hero.</param>
    internal void Restore(HomeVillageSave saved, int heroId = 0)
    {
        configurationId = heroId == 0 ? saved.heroId : heroId;
        initialStar = configurationId == 0 ? 0 : Config.Excel.blacksmithHeroConfig[configurationId].InitialStar;
        healthPercent = ReadHealth(saved, configurationId);
        gold = HomeVillageEntity.ReadHeroGold(saved, configurationId);
        recovery = configurationId == saved.heroId ? saved.recovery : HeroRecoveryPhase.Idle;
        healingEndTicks = configurationId == saved.heroId ? saved.healingEndTicks : 0;
        if (saved.hospital != null && saved.hospital.visits.TryGetValue(configurationId, out var visit))
        {
            if (visit.phase == HospitalVisitPhase.Healing)
                recovery = HeroRecoveryPhase.Healing;
            else if (visit.phase == HospitalVisitPhase.Leaving || visit.phase == HospitalVisitPhase.Complete
                && visit.endTicks > 0)
                recovery = HeroRecoveryPhase.Complete;
            else if (visit.phase != HospitalVisitPhase.Complete)
                recovery = HeroRecoveryPhase.Traveling;
            healingEndTicks = visit.endTicks;
        }
    }
}
