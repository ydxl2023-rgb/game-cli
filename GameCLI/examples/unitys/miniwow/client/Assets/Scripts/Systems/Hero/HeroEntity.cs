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
    public HeroEntity(HomeVillageSave saved)
    {
        Restore(saved);
    }

    /// <summary>Applies committed data while preserving the owned hero entity instance.</summary>
    /// <param name="saved">Committed transaction state.</param>
    internal void Restore(HomeVillageSave saved)
    {
        configurationId = saved.heroId;
        initialStar = configurationId == 0 ? 0 : Config.Excel.blacksmithHeroConfig[configurationId].InitialStar;
        healthPercent = saved.healthPercent;
        gold = saved.heroGold;
        recovery = saved.recovery;
        healingEndTicks = saved.healingEndTicks;
    }
}
