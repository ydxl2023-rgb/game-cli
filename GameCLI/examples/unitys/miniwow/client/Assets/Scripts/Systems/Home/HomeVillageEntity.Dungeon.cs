using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Random encounters and tax use the existing village transaction boundary.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Outstanding receipts in committed ledger order, including multiple bags per hero.</summary>
    private readonly List<HomeHeroTaxSave> pendingTaxes = new List<HomeHeroTaxSave>();

    /// <summary>Distinct heroes with at least one outstanding tax or material bag.</summary>
    private readonly HashSet<int> taxCarriers = new HashSet<int>();

    /// <summary>Unique carriers in the order of their first outstanding receipt.</summary>
    private readonly List<int> taxCarrierOrder = new List<int>();

    /// <summary>Unflushed elapsed time for the on-screen production counter.</summary>
    private IdleProductionSave previewIdle;

    /// <summary>Uses the committed window until the first elapsed second.</summary>
    private IdleProductionSave idleWindow
    { get { return previewIdle ?? state.idle; } }

    /// <summary>Active production stage in source order.</summary>
    public int idleStage
    { get { return idleWindow.stageId; } }

    /// <summary>Effective duration of the current production window.</summary>
    public long idleDuration
    { get { return idleWindow.elapsedMs; } }

    /// <summary>Whole pending gold before the minimum-time check.</summary>
    public long idleGold
    { get { return idleWindow.pending; } }

    /// <summary>Whether the original explore tab should display the full-window notification.</summary>
    public bool idleFull
    { get { return idleDuration >= IdleProduction.settings.MaxSeconds * 1000L; } }

    /// <summary>Whether a combined request would include production.</summary>
    public bool idleAvailable
    { get { return IdleProduction.Available(idleWindow); } }

    /// <summary>Delivered tax available to the original tax page.</summary>
    public long taxBalance
    { get { return state.tax.balance; } }

    /// <summary>Durable tax collection observation, distinct from assembly and victory.</summary>
    public long taxCollectionCount
    { get { return state.tax.collections; } }

    /// <summary>Gold already transferred from delivered tax to player currency.</summary>
    public long collectedTax
    { get { return state.tax.collectionReceipts.Values.Sum(); } }

    /// <summary>Counts committed victories without copying encounter formations.</summary>
    public long randomVictories
    { get { return state.explore.randomEvents.Values.Sum(item => item.victories); } }

    /// <summary>Enforces one paid formation even after the runtime has been released.</summary>
    /// <returns>Whether an existing encounter still owns deployment.</returns>
    public bool HasPaidRandomAssembly()
    {
        return state.explore.randomEvents.Values.Any(item => item.status == ExploreRandomEventStatus.Assembled);
    }

    /// <summary>Captures map-event instances without exposing live mutable save data.</summary>
    /// <returns>Detached exploration events in discovery order.</returns>
    public ExploreRandomEventSave[] CaptureRandomEvents()
    {
        return state.explore.randomEvents.Values.Select(VillageCopy.Copy).ToArray();
    }

    /// <summary>Reads one detached discovery using its actual instance identity.</summary>
    /// <param name="eventId">Discovery identity selected on the map.</param>
    /// <returns>The instance or null when no such discovery exists.</returns>
    public ExploreRandomEventSave ReadRandomEvent(string eventId)
    {
        if (string.IsNullOrEmpty(eventId) || !state.explore.randomEvents.TryGetValue(eventId, out var value))
            return null;

        var copy = VillageCopy.Copy(value);
        if (copy.status == ExploreRandomEventStatus.Assembled)
            copy.assembly = MiniwowStore.Report(copy.reportId);

        return copy;
    }

    /// <summary>Captures all committed hero income for the tax report.</summary>
    /// <returns>Detached conserved income and delivery records.</returns>
    public HomeHeroTaxSave[] CaptureTaxes()
    {
        return state.tax.entries.Values.Select(VillageCopy.Copy).ToArray();
    }

    /// <summary>Checks current tax ownership without copying the hero's deliveries.</summary>
    /// <param name="heroId">Hero whose world action is being considered.</param>
    /// <returns>Whether at least one committed bag still needs delivery.</returns>
    public bool HasPendingTax(int heroId)
    {
        return taxCarriers.Contains(heroId);
    }

    /// <summary>Captures only outstanding tax and material bags for actual village navigation.</summary>
    /// <returns>Detached pending hero deliveries.</returns>
    public HomeHeroTaxSave[] CapturePendingTaxes()
    {
        if (pendingTaxes.Count == 0)
            return Array.Empty<HomeHeroTaxSave>();

        var result = new HomeHeroTaxSave[pendingTaxes.Count];
        for (int index = 0; index < result.Length; index++)
            result[index] = VillageCopy.Copy(pendingTaxes[index]);

        return result;
    }

    /// <summary>Claims the original event reward separately from monster gold and tax.</summary>
    /// <param name="eventId">Victorious discovery instance selected on the original map.</param>
    /// <returns>Whether this one-time event claim committed.</returns>
    public bool ClaimRandomEvent(string eventId)
    {
        if (string.IsNullOrEmpty(eventId) || !state.explore.randomEvents.TryGetValue(eventId, out var current)
            || current.status != ExploreRandomEventStatus.Reward)
            return false;

        var definition = Config.Excel.exploreRandomEventConfig[current.defId];
        var next = Candidate(VillageWrite.Events);
        for (int index = 0; index < definition.RewardItemIDs.Count; index++)
            Add(next, definition.RewardItemIDs[index], definition.RewardAmounts[index]);

        next.explore.randomEvents[eventId].status = ExploreRandomEventStatus.Claimed;
        Commit(next);

        return true;
    }

    /// <summary>Abandons only the current paid attempt without refunding its cost or granting income.</summary>
    /// <param name="eventId">Discovery instance owned by the closing runtime.</param>
    /// <param name="attemptId">Exact paid attempt being interrupted.</param>
    /// <returns>Whether the active attempt was released.</returns>
    public bool CancelRandomAssembly(string eventId, string attemptId)
    {
        if (!state.explore.randomEvents.TryGetValue(eventId, out var current)
            || current.status != ExploreRandomEventStatus.Assembled || current.attemptId != attemptId)
            return false;

        var next = Candidate(VillageWrite.Events);
        next.explore.randomEvents[eventId].status = ExploreRandomEventStatus.Available;
        Commit(next);

        return true;
    }

    /// <summary>Checks both the introductory journey and current map dispatch for an income owner.</summary>
    /// <param name="heroId">Hero whose actual village presence is required.</param>
    /// <returns>Whether an excursion currently owns the actor.</returns>
    public bool IsTaxCarrierAway(int heroId)
    {
        return state.explore.IsAway(heroId);
    }

    /// <summary>Moves withheld tax to the village balance exactly once after real arrival.</summary>
    /// <param name="heroId">Actual hero at the original tax point.</param>
    /// <param name="receiptId">Income receipt carried by this route.</param>
    /// <returns>Whether this delivery committed.</returns>
    public bool SubmitHeroTax(int heroId, string receiptId)
    {
        if (!heroes.Contains(heroId) || heroes.Find(heroId).health <= 0 || IsTaxCarrierAway(heroId)
            || IsInnServing(heroId) || IsHospitalServing(heroId) || IsGraveyardVisiting(heroId))
            return false;

        var next = Candidate(VillageWrite.Tax);
        if (!TaxEntity.SubmitHeroTax(next, heroId, receiptId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reconciles the initial load or a real prerequisite claim with fixed wins.</summary>
    /// <param name="tasks">Current task receipts.</param>
    public void ReconcileIdle(TaskCollectionEntity tasks)
    {
        if (!tasks.IsClaimed(IdleProduction.settings.RequiredTaskID))
            return;

        var next = Candidate(VillageWrite.Idle);
        if (IdleProduction.Advance(next, true, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))
            Commit(next);
    }

    /// <summary>Updates whole seconds in memory, persisting the cap or a lifecycle boundary.</summary>
    /// <param name="save">Whether the session is being suspended or closed.</param>
    /// <returns>Whether the displayed second changed.</returns>
    public bool UpdateIdle(bool save)
    {
        if (idleStage == 0)
            return false;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long before = idleDuration / 1000;
        bool capped = idleFull;
        if (!save && (capped || now - idleWindow.throughMs < 1000 - idleDuration % 1000))
            return false;

        var window = idleWindow.Preview();
        IdleProduction.Accrue(window, now);
        if (save || window.elapsedMs >= IdleProduction.settings.MaxSeconds * 1000L)
        {
            if (window.throughMs != state.idle.throughMs)
            {
                var next = Candidate(VillageWrite.Core);
                next.idle = window;
                Commit(next);
            }
        }
        else
            previewIdle = window;

        return idleDuration / 1000 != before;
    }

    /// <summary>Preserves the original tax-only contract for previously frozen tax receipts.</summary>
    /// <param name="receiptId">Original tax request identity.</param>
    /// <param name="amount">Previously frozen tax balance.</param>
    /// <returns>Whether this tax-only request committed.</returns>
    public bool ReceiveTax(string receiptId, long amount)
    {
        if (string.IsNullOrEmpty(receiptId) || idleWindow.receipts.ContainsKey(receiptId))
            return false;

        var next = Candidate(VillageWrite.Tax);
        if (!TaxEntity.ReceiveTax(next, receiptId, amount, configuration.GoldID))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Collects both eligible sources at a single synchronous cutoff.</summary>
    /// <param name="receiptId">Unique request identity retained for repeated delivery.</param>
    /// <param name="amount">Balance frozen by the actual receive button.</param>
    /// <param name="total">Combined amount for the single reward presentation.</param>
    /// <returns>Whether the collection committed.</returns>
    public bool ReceiveIncome(string receiptId, long amount, out long total)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var next = Candidate(VillageWrite.Idle | VillageWrite.Tax);
        if (!IdleProduction.Receive(next, receiptId, amount, configuration.GoldID, now, out total))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reads detached map markers without copying historical room actions.</summary>
    /// <returns>Current discovery and reward status for each map instance.</returns>
    internal ExploreRandomEventSave[] CaptureMapEvents()
    {
        return state.explore.randomEvents.Values.Select(VillageCopy.Copy).ToArray();
    }

    /// <summary>Checks a dispatch input without applying a committed index to an independent candidate.</summary>
    /// <param name="saved">State used for this dispatch decision.</param>
    /// <param name="heroId">Potential explorer.</param>
    /// <param name="owner">Village supplying the state, or null for a detached rule call.</param>
    /// <returns>Whether the supplied state still has a delivery for this hero.</returns>
    internal static bool IsTaxCarrier(HomeVillageSave saved, int heroId, HomeVillageEntity owner)
    {
        if (owner && ReferenceEquals(owner.state.tax, saved.tax))
            return owner.HasPendingTax(heroId);

        foreach (var entry in saved.tax.entries.Values)
            if (entry.heroId == heroId && TaxEntity.IsPending(entry))
                return true;

        return false;
    }

    /// <summary>Freezes ownership for one service pass or a counter loop that can publish events.</summary>
    /// <param name="forge">Optional source of higher-priority counter reservations.</param>
    /// <returns>Distinct buyers followed by other carriers in first-receipt order.</returns>
    internal int[] CaptureBusyHeroes(BlacksmithEntity forge = null)
    {
        var buyers = forge ? forge.CapturePurchaseHeroes() : Array.Empty<int>();
        if (taxCarriers.Count == 0)
            return buyers;

        if (buyers.Length == 0)
            return taxCarrierOrder.ToArray();

        var reserved = new HashSet<int>(buyers);
        int count = buyers.Length + taxCarriers.Count;
        foreach (int buyer in buyers)
            if (taxCarriers.Contains(buyer))
                count--;

        var result = new int[count];
        buyers.CopyTo(result, 0);
        int index = buyers.Length;
        foreach (int carrier in taxCarrierOrder)
            if (!reserved.Contains(carrier))
                result[index++] = carrier;

        return result;
    }

    /// <summary>Rebuilds membership only on load and publication of an isolated tax domain.</summary>
    private void IndexTaxDeliveries()
    {
        pendingTaxes.Clear();
        taxCarriers.Clear();
        taxCarrierOrder.Clear();
        foreach (var entry in state.tax.entries.Values)
        {
            if (!TaxEntity.IsPending(entry))
                continue;

            pendingTaxes.Add(entry);
            if (taxCarriers.Add(entry.heroId))
                taxCarrierOrder.Add(entry.heroId);
        }
    }

    /// <summary>Commits the nonrefundable horn and frozen attempt at successful assembly.</summary>
    /// <param name="report">Current runtime-owned frozen formation.</param>
    /// <returns>Whether this exact event owns an accepted paid attempt.</returns>
    private bool RecordRandomAssembly(FightReport report)
    {
        if (string.IsNullOrEmpty(report.eventId) || string.IsNullOrEmpty(report.attemptId)
            || !state.explore.randomEvents.TryGetValue(report.eventId, out var current)
            || current.defId != report.defId || report.formation.Count != 3
            || report.formation.Any(lane => lane.GetMembers().Length == 0)
            || report.formation.SelectMany(lane => lane.GetMembers())
                .Any(member => !heroes.Contains(member.ownedHeroId)))
            return false;

        bool updating = current.status == ExploreRandomEventStatus.Assembled
            && current.attemptId == report.attemptId;
        if (!updating && (HasPaidRandomAssembly() || current.status != ExploreRandomEventStatus.Available
            || current.IsExpired(System.DateTime.UtcNow.Ticks)
            || current.assemblies.Contains(report.attemptId)))
            return false;

        var definition = Config.Excel.exploreRandomEventConfig[current.defId];
        if (definition.BattleID != report.stageId || !updating && (!definition.ConsumerAvailable
            || report.materialDrops == null || Count(definition.CostItemID) < definition.CostAmount))
            return false;

        var next = Candidate(VillageWrite.Events | VillageWrite.Daily | VillageWrite.Trial);
        var accepted = next.explore.randomEvents[report.eventId];
        if (!updating)
        {
            next.items[definition.CostItemID] -= definition.CostAmount;
            accepted.assemblies.Add(report.attemptId);
            next.ObserveGrowthTrial(Config.ETaskConditionType.AssembleRandomBossTimes);
            next.ObserveDaily(Config.ETaskConditionType.AssembleRandomBossTimes);
            accepted.attemptId = report.attemptId;
            accepted.status = ExploreRandomEventStatus.Assembled;
        }
        var previous = updating ? MiniwowStore.Report(current.reportId) : null;
        int rate = updating ? previous.taxRate
            : Config.Excel.homeSettlementConfig[state.settlementLevel].Tax;
        accepted.assembly = report.Capture();
        accepted.assembly.taxRate = rate;
        if (updating)
            accepted.assembly.materialDrops = previous.materialDrops;
        Commit(next);
        report.taxRate = rate;

        return true;
    }

    /// <summary>Conserves each victorious lane's killed gold with personal and pending-tax receipts.</summary>
    /// <param name="report">Exact terminal report accepted by the existing runtime.</param>
    /// <returns>Whether this current paid attempt settled for the first time.</returns>
    private bool SettleRandomFight(FightReport report)
    {
        if (string.IsNullOrEmpty(report.eventId) || state.fightReceipts.Contains(report.attemptId)
            || !state.explore.randomEvents.TryGetValue(report.eventId, out var current)
            || current.status != ExploreRandomEventStatus.Assembled || current.attemptId != report.attemptId)
            return false;

        var settled = MiniwowStore.Report(current.reportId);
        var next = Candidate(VillageWrite.Events | VillageWrite.Tax | VillageWrite.Clears);
        settled.rewardCount = 0;
        settled.grantedRewards = new List<FightReward>();
        TaxEntity.AccrueBattleIncome(next, settled);
        BattleSettlementEntity.CompleteRandom(next, settled);
        var randomEvent = next.explore.randomEvents[report.eventId];
        randomEvent.status = settled.won ? ExploreRandomEventStatus.Reward : ExploreRandomEventStatus.Available;
        if (settled.won)
            randomEvent.victories = checked(randomEvent.victories + 1);
        next.fightReceipts.Add(settled.attemptId);
        next.lastFight = settled;
        Commit(next);
        report.taxRate = settled.taxRate;
        report.rewardCount = 0;
        report.grantedRewards = settled.grantedRewards.Select(reward => new FightReward
        {
            itemId = reward.itemId,
            amount = reward.amount
        }).ToList();
        report.settlement = VillageCopy.Copy(settled.settlement);

        return true;
    }
}
