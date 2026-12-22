using System;
using System.Collections.Generic;
using Config;
using Oathx.Entity;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>Original adventure event values at the exported configuration boundary.</summary>
public enum ExploreEventKind
{
    /// <summary>Original initial event.</summary>
    Start,
    /// <summary>Original hunting encounter.</summary>
    Hunting,
    /// <summary>Original mining event.</summary>
    Mining,
    /// <summary>Original fishing event.</summary>
    Fishing,
    /// <summary>Original herb-picking event.</summary>
    HerbPicking,
    /// <summary>Original battle event.</summary>
    Battle
}

/// <summary>Durable stages of a configured village excursion.</summary>
public enum ExplorePhase
{
    /// <summary>No excursion has started.</summary>
    None,
    /// <summary>The world actor is walking to the village exit.</summary>
    Leaving,
    /// <summary>The hero is traveling to the exploration event.</summary>
    Traveling,
    /// <summary>The hero is executing the configured event.</summary>
    Executing,
    /// <summary>The event has settled and the world actor is returning.</summary>
    Returning,
    /// <summary>The configured introductory excursion has finished.</summary>
    Completed
}

/// <summary>Saved excursion intent, independent of its current scene presentation.</summary>
public sealed class ExploreSave
{
    /// <summary>Exploration-owned selected region; zero is migrated to the first original region.</summary>
    public int currentAreaId
    { get; set; }

    /// <summary>Save creation day at Beijing midnight expressed as UTC ticks.</summary>
    public long createdDayTicks
    { get; set; }

    /// <summary>Unique durable unlocked-region set consumed by building requirements.</summary>
    public HashSet<int> unlockedAreas
    { get; set; } = new HashSet<int>();

    /// <summary>Regions whose selection has actually been acknowledged.</summary>
    public HashSet<int> viewedAreas
    { get; set; } = new HashSet<int>();

    /// <summary>Committed real selections per region; rejected and repeated current selections do not count.</summary>
    public Dictionary<int, long> areaSelections
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Accepted dispatch event receipts committed with materials, health and energy.</summary>
    public HashSet<string> eventReceipts
    { get; set; } = new HashSet<string>();

    /// <summary>Original area-level configuration identities, omitted by legacy archives.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<int, int> areaLevels
    { get; set; }

    /// <summary>Original horn recovery, daily purchases and committed purchase identities.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public ExploreHornSave horn
    { get; set; }

    /// <summary>Discovered event instances; legacy archives start with an empty collection.</summary>
    public Dictionary<string, ExploreRandomEventSave> randomEvents
    { get; set; } = new Dictionary<string, ExploreRandomEventSave>();

    /// <summary>The first eligible tick checks for a tutorial discovery and initializes the recurring calendar.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public ExploreSearchSave search
    { get; set; }

    /// <summary>Optional real per-hero dispatches; legacy saves omit this field until an accepted dispatch.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<int, ExploreDispatchSave> dispatches
    { get; set; }

    /// <summary>Configured excursion identity; zero means no excursion.</summary>
    public int journeyId
    { get; set; }

    /// <summary>Current durable business stage.</summary>
    public ExplorePhase phase
    { get; set; }

    /// <summary>UTC deadline for the currently executing timed stage.</summary>
    public long endTicks
    { get; set; }

    /// <summary>Completed event counts keyed by original event type.</summary>
    public Dictionary<int, long> counts
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Completed configured excursions that cannot be issued again.</summary>
    public HashSet<int> completed
    { get; set; } = new HashSet<int>();

    /// <summary>Whether the hero is unavailable for village services.</summary>
    /// <returns>Whether an excursion still owns the hero.</returns>
    public bool IsAway()
    {
        return phase != ExplorePhase.None && phase != ExplorePhase.Completed;
    }

    /// <summary>Checks whether the specific owned hero is occupied by an actual excursion or dispatch.</summary>
    /// <param name="heroId">Hero whose village service is being requested.</param>
    /// <returns>Whether that hero is currently unavailable for a village service.</returns>
    public bool IsAway(int heroId)
    {
        if (IsAway() && Config.Excel.exploreJourneyConfig[journeyId].HeroID == heroId)
            return true;

        return dispatches != null && dispatches.TryGetValue(heroId, out var hero)
            && hero.phase != ExploreDispatchPhase.Home;
    }

    /// <summary>Fork a transaction root while retaining immutable inputs.</summary>
    /// <returns>Unpublished copy. Mutable child collections must be detached before modification.</returns>
    internal ExploreSave Fork()
    {
        return (ExploreSave)MemberwiseClone();
    }
}

/// <summary>Computes excursion transitions on detached village transactions.</summary>
[Initialize(InstallType.Startup, true)]
public sealed partial class ExploreEntity : XEntity
{
    /// <summary>Projects the actual introductory excursion only after its world-arrival transaction.</summary>
    /// <param name="saved">Detached committed village state.</param>
    /// <param name="now">Current UTC time used by the configured journey.</param>
    /// <returns>Detached explorers, excluding owned heroes who have not reached the exit.</returns>
    public ExploreMapHeroSnapshot[] CaptureMapHeroes(HomeVillageSave saved, long now)
    {
        var actual = CaptureDispatchHeroes(saved, now);
        if (actual.Length > 0)
            return actual;

        var journey = saved.explore;
        if (journey.phase != ExplorePhase.Traveling && journey.phase != ExplorePhase.Executing)
            return Array.Empty<ExploreMapHeroSnapshot>();

        var definition = Config.Excel.exploreJourneyConfig[journey.journeyId];
        long travelEnd = journey.phase == ExplorePhase.Traveling ? journey.endTicks
            : journey.endTicks - (long)(definition.ExecuteSeconds * TimeSpan.TicksPerSecond);
        long started = travelEnd - (long)(definition.TravelSeconds * TimeSpan.TicksPerSecond);
        float progress = Mathf.Clamp01((float)((now - started)
            / (definition.TravelSeconds * TimeSpan.TicksPerSecond)));
        var random = new System.Random(unchecked((int)started ^ (int)(started >> 32) ^ journey.journeyId));
        float angle = (float)random.NextDouble() * Mathf.PI * 2;
        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float distance = 75 + (float)random.NextDouble() * 60;
        var origin = new Vector2(345, 698);
        var destination = origin + direction * distance;
        if (destination.x < 48 || destination.x > 671)
            direction.x = -direction.x;

        if (destination.y < 293 || destination.y > 913)
            direction.y = -direction.y;

        destination = origin + direction * distance;
        destination.x = Mathf.Clamp(destination.x, 48, 671);
        destination.y = Mathf.Clamp(destination.y, 293, 913);
        var cross = Vector3.Cross(new Vector3(direction.x, 0, direction.y), Vector3.up);
        var control = origin + direction * (distance / 2)
            + new Vector2(cross.x, cross.y) * (distance / 2 + random.Next(-50, 50));
        var position = (1 - progress) * (1 - progress) * origin
            + 2 * (1 - progress) * progress * control + progress * progress * destination;
        var state = journey.phase == ExplorePhase.Traveling ? ExploreMapHeroState.Move
            : EventState(definition.EventType);

        return new[]
        {
            new ExploreMapHeroSnapshot
            {
                heroId = definition.HeroID,
                areaId = definition.AreaID,
                position = position,
                state = state,
                stamina = saved.energyPercent,
                staminaCapacity = 100
            }
        };
    }

    /// <summary>Starts a configured introductory excursion after its prerequisite receipt.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="definition">Excursion configuration.</param>
    /// <returns>Whether the departure intent was accepted.</returns>
    public bool Begin(HomeVillageSave next, ExploreJourney definition)
    {
        if (next.explore.IsAway() || next.explore.completed.Contains(definition.ID)
            || next.heroId != definition.HeroID
            || !next.receipts.Contains(definition.RequiredTaskID)
            || next.recovery != HeroRecoveryPhase.Complete || InnEntity.IsVisiting(next, next.heroId)
            || HospitalEntity.IsVisiting(next, next.heroId))
            return false;

        next.explore.journeyId = definition.ID;
        next.explore.phase = ExplorePhase.Leaving;

        return true;
    }

    /// <summary>Accepts actual world arrival, never a UI click or an elapsed travel estimate.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="definition">Current excursion definition.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether the arrival advanced the saved excursion.</returns>
    public bool Arrive(HomeVillageSave next, ExploreJourney definition, long now)
    {
        if (next.explore.journeyId != definition.ID)
            return false;

        if (next.explore.phase == ExplorePhase.Leaving)
        {
            next.explore.phase = ExplorePhase.Traveling;
            next.explore.endTicks = now + (long)(definition.TravelSeconds * TimeSpan.TicksPerSecond);

            return true;
        }

        if (next.explore.phase != ExplorePhase.Returning)
            return false;

        next.explore.phase = ExplorePhase.Completed;
        next.explore.completed.Add(definition.ID);
        next.explore.endTicks = 0;

        return true;
    }

    /// <summary>Settles elapsed stages once, preserving their original deadlines across reloads.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="definition">Current excursion definition.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether a timed stage changed.</returns>
    public bool Advance(HomeVillageSave next, ExploreJourney definition, long now)
    {
        var saved = next.explore;
        if (saved.journeyId != definition.ID || now < saved.endTicks)
            return false;

        bool changed = false;
        if (saved.phase == ExplorePhase.Traveling)
        {
            saved.phase = ExplorePhase.Executing;
            saved.endTicks += (long)(definition.ExecuteSeconds * TimeSpan.TicksPerSecond);
            changed = true;
        }

        if (saved.phase == ExplorePhase.Executing && now >= saved.endTicks)
        {
            saved.counts.TryGetValue(definition.EventType, out long count);
            saved.counts[definition.EventType] = checked(count + 1);
            DiscoverRandomEvent(next, definition.AreaID, now);
            saved.phase = ExplorePhase.Returning;
            saved.endTicks = 0;
            changed = true;
        }

        return changed;
    }

    /// <summary>Maps the original configured event type into its native map controller.</summary>
    /// <param name="eventType">Original adventure event type.</param>
    /// <returns>Native marker activity.</returns>
    private static ExploreMapHeroState EventState(int eventType)
    {
        if (!Enum.IsDefined(typeof(ExploreEventKind), eventType))
            throw new InvalidOperationException("Unknown configured adventure event type.");

        switch ((ExploreEventKind)eventType)
        {
            case ExploreEventKind.HerbPicking: return ExploreMapHeroState.Herb;
            case ExploreEventKind.Fishing: return ExploreMapHeroState.Fishing;
            case ExploreEventKind.Mining: return ExploreMapHeroState.Mining;
            case ExploreEventKind.Hunting:
            case ExploreEventKind.Battle: return ExploreMapHeroState.Battle;
            default: throw new InvalidOperationException("Unsupported configured exploration marker event.");
        }
    }
}
