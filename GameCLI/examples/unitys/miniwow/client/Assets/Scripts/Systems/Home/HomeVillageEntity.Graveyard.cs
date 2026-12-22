using System.Linq;
using System;

/// <summary>Commits the explicit sanctuary dependency through the existing village aggregate.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Captures detached original death recovery visits for world and UI projection.</summary>
    /// <returns>Visit copies with no mutable alias to authoritative state.</returns>
    public GraveyardVisitSave[] CaptureGraveyardVisits()
    {
        return state.graveyard.visits.Values.Select(VillageCopy.Copy).ToArray();
    }

    /// <summary>Reads whether death recovery still owns one actual hero.</summary>
    /// <param name="heroId">Actual owned identity.</param>
    /// <returns>Whether the sanctuary visit remains unfinished.</returns>
    public bool IsGraveyardVisiting(int heroId)
    {
        return GraveyardEntity.IsVisiting(state, heroId);
    }

    /// <summary>Advances actual death routes, queue capacity and persistent deadlines in one transaction.</summary>
    /// <param name="graveyard">Sanctuary rule owner.</param>
    /// <param name="tasks">Authoritative feature prerequisites.</param>
    /// <returns>Whether a real state change committed.</returns>
    public bool AdvanceGraveyard(GraveyardEntity graveyard, TaskCollectionEntity tasks)
    {
        long now = DateTime.UtcNow.Ticks;
        if (!graveyard.NeedsUpdate(state, now))
            return false;

        var next = Candidate(VillageWrite.Graveyard);
        if (!graveyard.Advance(next, this, tasks, now))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits only the current native route's authenticated world arrival.</summary>
    /// <param name="graveyard">Sanctuary rule owner.</param>
    /// <param name="arrival">Actual route identity and stage.</param>
    /// <returns>Whether this exact visit advanced.</returns>
    public bool ArriveGraveyard(GraveyardEntity graveyard, GraveyardHeroArrived arrival)
    {
        var next = Candidate(VillageWrite.Graveyard);
        if (!graveyard.Arrive(next, arrival))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits original construction costs only when the sanctuary feature is genuinely open.</summary>
    /// <param name="graveyard">Sanctuary identity owner.</param>
    /// <param name="tasks">Authoritative task prerequisites.</param>
    /// <returns>Whether construction was paid and saved once.</returns>
    public bool ConstructGraveyard(GraveyardEntity graveyard, TaskCollectionEntity tasks)
    {
        if (!buildings.IsAvailable(graveyard.buildingId, tasks))
            return false;

        var next = Candidate(VillageWrite.Graveyard);
        if (!buildings.Construct(next, graveyard.buildingId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Accelerates the displayed actual visit with player gold and completion in the same commit.</summary>
    /// <param name="graveyard">Sanctuary rule owner.</param>
    /// <param name="heroId">Actual dead hero identity.</param>
    /// <param name="visitId">Displayed current visit identity.</param>
    /// <returns>Actual transaction result without any charge on rejection or duplicate completion.</returns>
    public GraveyardSpeedStatus SpeedUpGraveyard(GraveyardEntity graveyard, int heroId, string visitId)
    {
        var next = Candidate(VillageWrite.Graveyard);
        var result = graveyard.SpeedUp(next, heroId, visitId, DateTime.UtcNow.Ticks);
        if (result == GraveyardSpeedStatus.Applied || result == GraveyardSpeedStatus.DueCompleted)
            Commit(next);

        return result;
    }
}
