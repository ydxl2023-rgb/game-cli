using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Result of an immediate deployed-roster transaction.</summary>
public enum BattleDeploymentStatus
{
    /// <summary>Changed candidate, requiring one aggregate commit.</summary>
    Applied,
    /// <summary>Requested membership already exists.</summary>
    Unchanged,
    /// <summary>Requested hero is not owned.</summary>
    MissingHero,
    /// <summary>Requested hero is currently unavailable.</summary>
    Ineligible,
    /// <summary>Village or lane capacity reached.</summary>
    Capacity,
    /// <summary>Identity or slot arrangement is invalid.</summary>
    InvalidFormation,
    /// <summary>A frozen battle currently owns the roster.</summary>
    Busy,
    /// <summary>Ownership exists but its actual battle resources are not ready.</summary>
    ResourceUnavailable
}

/// <summary>Durable owned identity; lane is one-based and slot is zero-based.</summary>
public sealed class BattleDeploymentSlot
{
    /// <summary>Identity in the authoritative owned collection.</summary>
    public int ownedHeroId { get; set; }

    /// <summary>One-based source lane number.</summary>
    public int lane { get; set; }

    /// <summary>Zero-based compact lane position.</summary>
    public int slot { get; set; }
}

/// <summary>Only durable customized deployment truth; null village field retains legacy defaults.</summary>
public sealed class BattleDeploymentSave
{
    /// <summary>Arrangement schema version.</summary>
    public int version { get; set; } = 1;

    /// <summary>Ordered owned identities, without a duplicated deployed list.</summary>
    public List<BattleDeploymentSlot> slots { get; set; } = new List<BattleDeploymentSlot>();
}

/// <summary>Validates durable deployment and owns one frozen match's remaining exchange actions.</summary>
public sealed class BattleDeploymentEntity
{
    /// <summary>Original UI capability adopted as the local lane maximum.</summary>
    public const int laneCapacity = 5;

    /// <summary>Independent source gathering teams.</summary>
    public const int laneCount = 3;

    /// <summary>Frozen members in lane and slot order.</summary>
    private FightParticipant[][] party;

    /// <summary>Captured stage identity.</summary>
    private readonly int stageId;

    /// <summary>Stable attempt identity.</summary>
    private readonly string attemptId;

    /// <summary>Captured calculation and playback inputs.</summary>
    private readonly FightRuleSnapshot inputs;

    /// <summary>Original outcome context captured for this same attempt, preserved across permitted exchanges.</summary>
    private readonly FightSettlementContext settlement;

    /// <summary>Unspent local match response actions.</summary>
    public int remainingActions { get; private set; }

    /// <summary>Copies every actual member from the frozen response.</summary>
    /// <param name="report">Initial local match response.</param>
    public BattleDeploymentEntity(FightReport report)
    {
        stageId = report.stageId;
        attemptId = report.attemptId;
        inputs = report.inputs;
        var frozen = report.Capture();
        settlement = frozen.settlement;
        party = frozen.formation.OrderBy(lane => lane.number)
            .Select(lane => lane.GetMembers()).ToArray();
        remainingActions = report.mode == FightMode.Random && inputs == null
            ? 0 : Config.Excel.battleEntryConfig[stageId].PartyActionCharges;
    }

    /// <summary>Captures explicit deployment or projects eligible legacy defaults without writing.</summary>
    /// <param name="saved">Current village snapshot.</param>
    /// <param name="roster">Authoritative owned collection.</param>
    /// <returns>A detached presentation or transaction candidate.</returns>
    public static BattleDeploymentSave Capture(HomeVillageSave saved, HeroCollectionEntity roster)
    {
        if (saved.deployment != null)
            return Copy(saved.deployment);

        var result = new BattleDeploymentSave();
        int stage = Config.Excel.battleEntryConfig.Values.First().ID;
        foreach (var lane in Config.Excel.fightLaneConfig.Values.Where(row => row.StageID == stage)
            .OrderBy(row => row.Lane))
        {
            if (IsEligible(saved, roster.Find(lane.HeroID)) && HasResources(lane.HeroID))
                result.slots.Add(new BattleDeploymentSlot { ownedHeroId = lane.HeroID, lane = lane.Lane });
        }

        return result;
    }

    /// <summary>Reads original capacity for the actual current settlement level.</summary>
    /// <param name="saved">Current village state.</param>
    /// <returns>Configured deployed count, or zero for an invalid level.</returns>
    public static int Capacity(HomeVillageSave saved)
    {
        return Config.Excel.homeSettlementConfig.TryGetValue(saved.settlementLevel, out var level)
            ? level.DeployHero : 0;
    }

    /// <summary>Validates ownership, uniqueness, compact slots, capacity and optional current qualification.</summary>
    /// <param name="saved">Village providing capacity and away state.</param>
    /// <param name="roster">Single owned collection.</param>
    /// <param name="deployment">Arrangement to check.</param>
    /// <param name="eligible">Whether gathering qualification is required.</param>
    /// <returns>Unchanged for valid input, otherwise an explicit rejection.</returns>
    public static BattleDeploymentStatus Validate(HomeVillageSave saved, HeroCollectionEntity roster,
        BattleDeploymentSave deployment, bool eligible)
    {
        if (deployment.version != 1 || deployment.slots == null || Capacity(saved) <= 0
            || deployment.slots.Any(row => row == null || row.ownedHeroId <= 0 || row.lane < 1
                || row.lane > laneCount || row.slot < 0 || row.slot >= laneCapacity)
            || deployment.slots.Select(row => row.ownedHeroId).Distinct().Count() != deployment.slots.Count)
            return BattleDeploymentStatus.InvalidFormation;

        if (deployment.slots.Count > Capacity(saved))
            return BattleDeploymentStatus.Capacity;

        foreach (var group in deployment.slots.GroupBy(row => row.lane))
        {
            if (!group.OrderBy(row => row.slot).Select(row => row.slot)
                .SequenceEqual(Enumerable.Range(0, group.Count())))
                return BattleDeploymentStatus.InvalidFormation;
        }

        foreach (var row in deployment.slots)
        {
            if (!roster.Contains(row.ownedHeroId))
                return BattleDeploymentStatus.MissingHero;

            if (eligible && !IsEligible(saved, roster.Find(row.ownedHeroId)))
                return BattleDeploymentStatus.Ineligible;

            if (eligible && !HasResources(row.ownedHeroId))
                return BattleDeploymentStatus.ResourceUnavailable;
        }

        return BattleDeploymentStatus.Unchanged;
    }

    /// <summary>Applies original immediate deploy or undeploy semantics to a detached village.</summary>
    /// <param name="saved">Aggregate transaction candidate.</param>
    /// <param name="roster">Authoritative owned collection.</param>
    /// <param name="heroId">Clicked owned hero identity.</param>
    /// <param name="deploy">True to deploy, false to remove.</param>
    /// <param name="automatic">Recruitment fills the shortest lane without moving current members.</param>
    /// <returns>Applied only when the caller must commit once.</returns>
    public static BattleDeploymentStatus Execute(HomeVillageSave saved, HeroCollectionEntity roster,
        int heroId, bool deploy, bool automatic = false)
    {
        if (!roster.Contains(heroId))
            return BattleDeploymentStatus.MissingHero;

        var candidate = Capture(saved, roster);
        var valid = Validate(saved, roster, candidate, false);
        if (valid != BattleDeploymentStatus.Unchanged)
            return valid;

        var existing = candidate.slots.FirstOrDefault(row => row.ownedHeroId == heroId);
        if ((existing != null) == deploy)
            return BattleDeploymentStatus.Unchanged;

        if (deploy)
        {
            if (!IsEligible(saved, roster.Find(heroId)))
                return BattleDeploymentStatus.Ineligible;

            if (!HasResources(heroId))
                return BattleDeploymentStatus.ResourceUnavailable;

            if (candidate.slots.Count >= Capacity(saved))
                return BattleDeploymentStatus.Capacity;

            var lanes = Enumerable.Range(1, laneCount);
            if (automatic)
                lanes = lanes.OrderBy(number => candidate.slots.Count(row => row.lane == number));

            int lane = lanes.FirstOrDefault(number => candidate.slots.Count(row => row.lane == number) < laneCapacity);
            if (lane == 0)
                return BattleDeploymentStatus.Capacity;

            candidate.slots.Add(new BattleDeploymentSlot {
                ownedHeroId = heroId,
                lane = lane,
                slot = candidate.slots.Count(row => row.lane == lane)
            });
        }
        else
        {
            candidate.slots.Remove(existing);
            int slot = 0;
            foreach (var row in candidate.slots.Where(row => row.lane == existing.lane).OrderBy(row => row.slot))
                row.slot = slot++;
        }

        saved.deployment = candidate;

        return BattleDeploymentStatus.Applied;
    }

    /// <summary>Builds one immediate fast-deploy transaction from actual eligible owned heroes.</summary>
    /// <param name="saved">Detached village candidate.</param>
    /// <param name="roster">Single authoritative owned collection.</param>
    /// <returns>Applied only for a changed valid arrangement.</returns>
    public static BattleDeploymentStatus FastDeploy(HomeVillageSave saved, HeroCollectionEntity roster)
    {
        int capacity = Capacity(saved);
        if (capacity <= 0)
            return BattleDeploymentStatus.InvalidFormation;

        var ids = roster.GetHeroIds().Where(id => IsEligible(saved, roster.Find(id)) && HasResources(id))
            .OrderByDescending(id => BlacksmithEntity.CaptureAttributes(saved, id).power).ThenBy(id => id)
            .Take(Math.Min(capacity, laneCount * laneCapacity)).ToArray();
        var candidate = new BattleDeploymentSave();
        for (int index = 0; index < ids.Length; index++)
            candidate.slots.Add(new BattleDeploymentSlot {
                ownedHeroId = ids[index], lane = index % laneCount + 1, slot = index / laneCount
            });

        if (Same(Capture(saved, roster), candidate))
            return BattleDeploymentStatus.Unchanged;

        saved.deployment = candidate;

        return BattleDeploymentStatus.Applied;
    }

    /// <summary>Persists an accepted frozen arrangement without recapturing battle attributes.</summary>
    /// <param name="saved">Detached village candidate.</param>
    /// <param name="roster">Current ownership.</param>
    /// <param name="report">Accepted runtime response.</param>
    /// <returns>Whether a valid changed arrangement was applied.</returns>
    public static bool Save(HomeVillageSave saved, HeroCollectionEntity roster, FightReport report)
    {
        var candidate = new BattleDeploymentSave();
        foreach (var lane in report.formation.OrderBy(row => row.number))
        {
            foreach (var member in lane.GetMembers())
                candidate.slots.Add(new BattleDeploymentSlot {
                    ownedHeroId = member.ownedHeroId, lane = lane.number, slot = member.slot - 1
                });
        }

        if (Validate(saved, roster, candidate, false) != BattleDeploymentStatus.Unchanged
            || Same(Capture(saved, roster), candidate))
            return false;

        saved.deployment = candidate;

        return true;
    }

    /// <summary>Exchanges an owned member with the next occupied source-order position.</summary>
    /// <param name="heroId">Owned identity selected in the gathering popup.</param>
    /// <returns>Same-attempt report, or null without spending actions or changing deployment.</returns>
    public FightReport Swap(int heroId)
    {
        var positions = party.SelectMany((lane, index) => lane.Select((member, slot) =>
            new { lane = index, slot = slot, member = member })).ToArray();
        int source = Array.FindIndex(positions, position => position.member.ownedHeroId == heroId);
        if (remainingActions <= 0 || source < 0 || positions.Length < 2 || inputs == null)
            return null;

        var target = positions[(source + 1) % positions.Length];
        var origin = positions[source];
        var reordered = party.Select(lane => lane.ToArray()).ToArray();
        reordered[origin.lane][origin.slot] = target.member;
        reordered[target.lane][target.slot] = origin.member;
        var result = FightResolver.Resolve(stageId, reordered, inputs, attemptId);
        result.attemptId = attemptId;
        result.settlement = JsonConvert.DeserializeObject<FightSettlementContext>(
            JsonConvert.SerializeObject(settlement));
        party = result.Capture().formation.OrderBy(lane => lane.number)
            .Select(lane => lane.GetMembers()).ToArray();
        remainingActions--;

        return result;
    }

    /// <summary>Checks living, recovery and explicit journey ownership; passive dispatch yields to gathering.</summary>
    /// <param name="saved">Current away and rest operations.</param>
    /// <param name="hero">Actual owned hero, or null when absent.</param>
    /// <returns>Whether this hero may newly deploy or gather.</returns>
    public static bool IsEligible(HomeVillageSave saved, HeroEntity hero)
    {
        return hero != null && hero.configurationId > 0 && HeroEntity.ReadHealth(saved, hero.configurationId) > 0
            && !GraveyardEntity.IsVisiting(saved, hero.configurationId)
            && !HospitalEntity.IsServing(saved, hero.configurationId)
            && !(saved.explore.IsAway()
                && Config.Excel.exploreJourneyConfig[saved.explore.journeyId].HeroID == hero.configurationId)
            && !InnEntity.IsServing(saved, hero.configurationId);
    }

    /// <summary>Checks the separately authored resource contract without changing ownership or health eligibility.</summary>
    /// <param name="heroId">Actual hero identity.</param>
    /// <returns>Whether its exact resources and combat configuration have been integrated.</returns>
    public static bool HasResources(int heroId)
    {
        return HeroResources.BattleReady(heroId);
    }

    /// <summary>Copies only durable schema fields.</summary>
    /// <param name="saved">Explicit persisted arrangement.</param>
    /// <returns>An independent candidate.</returns>
    private static BattleDeploymentSave Copy(BattleDeploymentSave saved)
    {
        return new BattleDeploymentSave {
            version = saved.version,
            slots = saved.slots == null ? null : saved.slots.Select(row => row == null ? null
                : new BattleDeploymentSlot { ownedHeroId = row.ownedHeroId, lane = row.lane, slot = row.slot }).ToList()
        };
    }

    /// <summary>Compares identities and positions independently of insertion order.</summary>
    /// <param name="left">Existing projection.</param>
    /// <param name="right">Requested projection.</param>
    /// <returns>Whether both arrangements have exactly the same members and positions.</returns>
    private static bool Same(BattleDeploymentSave left, BattleDeploymentSave right)
    {
        return left.version == right.version && left.slots != null && right.slots != null
            && left.slots.OrderBy(row => row.lane).ThenBy(row => row.slot)
                .Select(row => (row.ownedHeroId, row.lane, row.slot))
                .SequenceEqual(right.slots.OrderBy(row => row.lane).ThenBy(row => row.slot)
                    .Select(row => (row.ownedHeroId, row.lane, row.slot)));
    }
}
