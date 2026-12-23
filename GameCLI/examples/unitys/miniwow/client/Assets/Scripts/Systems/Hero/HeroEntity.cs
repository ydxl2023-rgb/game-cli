using Oathx.Entity;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Persistent hero identity and local recovery data, separate from scene actors.</summary>
public sealed partial class HeroEntity : XEntity
{
    /// <summary>Hero configuration ID; zero means no hero has been recruited.</summary>
    public int configurationId
    { get; private set; }

    /// <summary>Configured acquisition star, independent of subsequent upgrades.</summary>
    public int initialStar
    { get; private set; }

    /// <summary>Display-only percentage derived from original-unit health.</summary>
    public int healthPercent
    { get; private set; }

    /// <summary>Unique committed integer health in original attribute units.</summary>
    public long health
    { get; private set; }

    /// <summary>Current original-unit maximum from actual hero and equipped attributes.</summary>
    public long maxHealth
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

    /// <summary>Reads the unique original-unit integer health for one owned hero.</summary>
    /// <param name="saved">Committed or detached village aggregate.</param>
    /// <param name="heroId">Actual owned hero identity.</param>
    /// <returns>Actual health, including zero for a dead or absent hero.</returns>
    public static long ReadHealth(HomeVillageSave saved, int heroId)
    {
        return ReadHealth(saved, heroId, out _);
    }

    /// <summary>Reads actual and maximum health from the same equipment calculation.</summary>
    /// <param name="saved">Committed state or isolated candidate.</param>
    /// <param name="heroId">Actual owned identity.</param>
    /// <param name="maximum">Health limit for this exact input.</param>
    /// <returns>Health capped at the equipped maximum, preserving zero for death.</returns>
    public static long ReadHealth(HomeVillageSave saved, int heroId, out long maximum)
    {
        maximum = ReadMaxHealth(saved, heroId);
        if (maximum == 0)
            return 0;

        if (saved.healthPoints != null && saved.healthPoints.TryGetValue(heroId, out long current))
            return Math.Max(0, Math.Min(maximum, current));

        int percent = heroId == saved.heroId ? saved.healthPercent
            : saved.recruit.health.TryGetValue(heroId, out int legacy)
                ? legacy : Config.Excel.recruitHeroConfig[heroId].InitialHealthPercent;

        return Math.Min(maximum, checked((maximum * Math.Max(0, percent) + 99) / 100));
    }

    /// <summary>Reads the original-unit maximum through the existing equipment attribute contract.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual owned identity.</param>
    /// <returns>Maximum health, or zero for an unowned identity.</returns>
    public static long ReadMaxHealth(HomeVillageSave saved, int heroId)
    {
        if (heroId <= 0 || heroId != saved.heroId && !saved.recruit.heroes.Contains(heroId))
            return 0;

        return BlacksmithEntity.ReadEquippedHealth(saved, heroId);
    }

    /// <summary>Projects a display percentage without ever writing it back to health.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual owned identity.</param>
    /// <returns>Ceiling percentage for display, retaining zero for death.</returns>
    public static int ReadHealthPercent(HomeVillageSave saved, int heroId)
    {
        long current = ReadHealth(saved, heroId, out long maximum);

        return DisplayHealthPercent(current, maximum);
    }

    /// <summary>Migrates each missing owner once and caps actual health after equipment changes.</summary>
    /// <param name="next">Detached transaction or initial loaded aggregate.</param>
    /// <returns>Whether a health entry was created or capped.</returns>
    internal static bool MigrateHealth(HomeVillageSave next)
    {
        if (next.healthPoints == null)
            next.healthPoints = new Dictionary<int, long>();

        bool changed = false;
        foreach (int id in next.recruit.heroes)
            if (id > 0)
                changed |= ReconcileHealth(id);

        if (next.heroId > 0 && !next.recruit.heroes.Contains(next.heroId))
            changed |= ReconcileHealth(next.heroId);

        return changed;

        bool ReconcileHealth(int id)
        {
            long actual = ReadHealth(next, id);
            if (next.healthPoints.TryGetValue(id, out long stored) && stored == actual)
                return false;

            next.healthPoints[id] = actual;

            return true;
        }
    }

    /// <summary>Applies a frozen medicine percentage to maximum original-unit health using ceiling.</summary>
    /// <param name="next">Detached candidate committed with payment and service receipts.</param>
    /// <param name="heroId">Actual living owner.</param>
    /// <param name="percent">Frozen positive medicine effect.</param>
    /// <returns>Actual original-unit health recovered after the maximum limit.</returns>
    internal static long RecoverHealth(HomeVillageSave next, int heroId, int percent)
    {
        long before = ReadHealth(next, heroId, out long maximum);
        if (before <= 0 || percent <= 0)
            return 0;

        long after = Math.Min(maximum, checked(before + (maximum * percent + 99) / 100));
        next.healthPoints[heroId] = after;

        return after - before;
    }

    /// <summary>Applies committed data while preserving the owned hero entity instance.</summary>
    /// <param name="saved">Committed transaction state.</param>
    /// <param name="heroId">Owned identity, or zero for the primary hero.</param>
    internal void Restore(HomeVillageSave saved, int heroId = 0)
    {
        configurationId = heroId == 0 ? saved.heroId : heroId;
        initialStar = configurationId == 0 ? 0 : Config.Excel.heroGrowthConfig[configurationId].InitStar;
        star = configurationId == 0 ? 0 : ReadStar(saved, configurationId);
        level = configurationId == 0 ? 0 : ReadLevel(saved, configurationId);
        health = ReadHealth(saved, configurationId, out long maximum);
        maxHealth = maximum;
        healthPercent = DisplayHealthPercent(health, maximum);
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

    /// <summary>Projects the original ceiling percentage from one coherent health read.</summary>
    /// <param name="current">Actual health.</param>
    /// <param name="maximum">Limit from the same input.</param>
    /// <returns>Rounded-up percentage, or zero when no health is available.</returns>
    private static int DisplayHealthPercent(long current, long maximum)
    {
        return maximum == 0 ? 0 : (int)((current * 100 + maximum - 1) / maximum);
    }
}
