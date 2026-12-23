using System;
using System.Linq;

/// <summary>Hospital operations persist through the existing village save owner.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Reads actual service ownership without cloning inventory or reports.</summary>
    /// <param name="heroId">Actual owned hero.</param>
    /// <returns>Whether hospital treatment or its completion feedback currently owns this hero.</returns>
    public bool IsHospitalServing(int heroId)
    {
        return HospitalEntity.IsServing(state, heroId);
    }

    /// <summary>Captures only current visits for the world and UI.</summary>
    /// <returns>Detached visits without exposing mutable transaction data.</returns>
    public HospitalVisitSave[] CaptureHospitalVisits()
    {
        var visits = state.hospital.visits;
        if (visits.Count == 0)
            return Array.Empty<HospitalVisitSave>();

        var result = new HospitalVisitSave[visits.Count];
        int index = 0;
        foreach (var visit in visits.Values)
            result[index++] = VillageCopy.Copy(visit);

        return result;
    }

    /// <summary>Matches a route to its exact visit without projecting the whole queue.</summary>
    /// <param name="heroId">Hero currently assigned to the route.</param>
    /// <param name="visitId">Receipt captured when movement began.</param>
    /// <param name="phase">Stage that owns the movement.</param>
    /// <returns>Whether the visit still owns this route.</returns>
    public bool MatchesHospitalRoute(int heroId, string visitId, HospitalVisitPhase phase)
    {
        return state.hospital.visits.TryGetValue(heroId, out var visit)
            && visit.visitId == visitId && visit.phase == phase;
    }

    /// <summary>Reads a visit's clock without exposing the mutable service record.</summary>
    /// <param name="heroId">Actual visitor identity.</param>
    /// <param name="phase">Current visit stage.</param>
    /// <param name="startTicks">Frozen paid start time.</param>
    /// <param name="endTicks">Frozen paid deadline.</param>
    /// <returns>Whether the hero has a visit record.</returns>
    public bool TryGetHospitalVisitTiming(int heroId, out HospitalVisitPhase phase,
        out long startTicks, out long endTicks)
    {
        phase = HospitalVisitPhase.Complete;
        startTicks = 0;
        endTicks = 0;
        if (!state.hospital.visits.TryGetValue(heroId, out var visit))
            return false;

        phase = visit.phase;
        startTicks = visit.startTicks;
        endTicks = visit.endTicks;

        return true;
    }

    /// <summary>Commits actual paid deadlines and online work without involving an open page.</summary>
    /// <param name="hospital">Hospital business rule owner.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="busyHeroes">Actual higher-priority action owners.</param>
    /// <param name="paused">Whether the world is owned by gathering or combat.</param>
    /// <param name="firstTreatment">Original first-treatment exception for the primary hero.</param>
    /// <param name="producedProductId">Successfully saved batch output, or zero when none was produced.</param>
    /// <returns>Whether a real state transition committed.</returns>
    public bool AdvanceHospital(HospitalEntity hospital, TaskCollectionEntity tasks, int[] busyHeroes, bool paused,
        bool firstTreatment, out int producedProductId)
    {
        producedProductId = 0;
        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        if (!hospital.Advance(next, this, tasks, DateTime.UtcNow.Ticks, busyHeroes, paused,
            firstTreatment, out int productId))
            return false;

        Commit(next);
        producedProductId = productId;

        return true;
    }

    /// <summary>Commits only the current route's real hospital arrival.</summary>
    /// <param name="hospital">Hospital rule owner.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="arrival">World movement identity.</param>
    /// <returns>Whether the route advanced or a treatment was atomically paid.</returns>
    public bool ArriveHospital(HospitalEntity hospital, TaskCollectionEntity tasks, HospitalHeroArrived arrival)
    {
        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        if (!hospital.Arrive(next, this, tasks, arrival, DateTime.UtcNow.Ticks))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Changes the persistent production switch through the same save owner.</summary>
    /// <param name="hospital">Hospital rule owner.</param>
    /// <param name="enabled">Desired production switch.</param>
    /// <param name="tasks">Current building feature prerequisites.</param>
    /// <returns>Whether the switch changed.</returns>
    public bool SetHospitalAutomatic(HospitalEntity hospital, bool enabled, TaskCollectionEntity tasks)
    {
        if (buildings.Level(hospital.buildingId) <= 0 || !buildings.IsAvailable(hospital.buildingId, tasks))
            return false;

        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        if (!hospital.SetAutomatic(next, enabled))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Discards only uncommitted online work at attachment boundaries.</summary>
    /// <returns>Whether a previous work deadline was cleared.</returns>
    public bool ResetHospitalOnlineWork()
    {
        if (state.hospital.workId == null)
            return false;

        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        next.hospital.workId = null;
        next.hospital.workProductId = 0;
        next.hospital.workEndTicks = 0;

        Commit(next);

        return true;
    }

    /// <summary>Releases an unpaid visit without cancelling paid recovery.</summary>
    /// <param name="hospital">Hospital rule owner.</param>
    /// <param name="heroId">Actual visitor.</param>
    /// <returns>Whether unpaid ownership changed.</returns>
    public bool CancelHospital(HospitalEntity hospital, int heroId)
    {
        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        if (!hospital.Cancel(next, heroId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Releases unpaid ownership when the owning hospital system detaches.</summary>
    /// <param name="hospital">Hospital visit rule owner.</param>
    /// <returns>Whether unpaid visits changed; paid services retain their deadline and receipt.</returns>
    public bool ReleaseUnpaidHospital(HospitalEntity hospital)
    {
        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        if (!hospital.ReleaseUnpaid(next))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits an unlocked hospital operation in the existing inventory and wallet transaction.</summary>
    /// <param name="hospital">Hospital rule owner.</param>
    /// <param name="action">Actual operation.</param>
    /// <param name="tasks">Authoritative feature prerequisites.</param>
    /// <param name="productId">Stable medicine identity.</param>
    /// <param name="heroId">Actual patient identity.</param>
    /// <param name="firstTreatment">Original introductory exception.</param>
    /// <returns>Whether a valid change committed.</returns>
    public bool ExecuteHospital(HospitalEntity hospital, HospitalAction action, TaskCollectionEntity tasks,
        int productId = 0, int heroId = 0, bool firstTreatment = false)
    {
        var next = Candidate(VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily);
        if (!hospital.Execute(action, next, this, tasks, productId, heroId, firstTreatment))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reads the hospital controls and active patient order from one committed state.</summary>
    /// <param name="automatic">Whether automatic production is enabled.</param>
    /// <returns>Hero identities currently receiving treatment.</returns>
    internal int[] CaptureHealingPatients(out bool automatic)
    {
        var hospital = state.hospital;
        automatic = hospital.automatic;

        return hospital.visits.Values.Where(visit => visit.phase == HospitalVisitPhase.Healing)
            .Select(visit => visit.heroId).ToArray();
    }
}
