using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>One hero's conserved share of a completed random-battle lane.</summary>
public sealed class HomeHeroTaxSave
{
    /// <summary>Unique attempt and owned-hero income receipt.</summary>
    public string receiptId
    { get; set; }

    /// <summary>Discovery instance that produced this share.</summary>
    public string eventId
    { get; set; }

    /// <summary>Paid battle attempt that produced this share.</summary>
    public string attemptId
    { get; set; }

    /// <summary>Actual participating owned hero.</summary>
    public int heroId
    { get; set; }

    /// <summary>Frozen lane identity.</summary>
    public int lane
    { get; set; }

    /// <summary>Frozen slot used to allocate the division remainder.</summary>
    public int slot
    { get; set; }

    /// <summary>Gross gold allocated from unique killed enemy instances.</summary>
    public long gross
    { get; set; }

    /// <summary>Net gold already committed to the personal hero wallet.</summary>
    public long net
    { get; set; }

    /// <summary>Frozen floor-rounded tax withheld from gross gold.</summary>
    public long tax
    { get; set; }

    /// <summary>Whether a real village tax-point arrival delivered this tax.</summary>
    public bool submitted
    { get; set; }
}

/// <summary>Tax ledger owned by the existing atomic village save.</summary>
public sealed class HomeTaxSave
{
    /// <summary>Delivered tax available for manual collection.</summary>
    public long balance
    { get; set; }

    /// <summary>Number of successful nonempty manual tax collections.</summary>
    public long collections
    { get; set; }

    /// <summary>Individual conserved income and delivery receipts.</summary>
    public Dictionary<string, HomeHeroTaxSave> entries
    { get; set; } = new Dictionary<string, HomeHeroTaxSave>();

    /// <summary>Manual collection receipts that prevent repeated credits.</summary>
    public Dictionary<string, long> collectionReceipts
    { get; set; } = new Dictionary<string, long>();
}

/// <summary>Random encounters and tax use the existing village transaction boundary.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Delivered tax available to the original tax page.</summary>
    public long taxBalance
    { get { return state.tax.balance; } }

    /// <summary>Durable tax collection observation, distinct from assembly and victory.</summary>
    public long taxCollectionCount
    { get { return state.tax.collections; } }

    /// <summary>Captures map-event instances without exposing live mutable save data.</summary>
    /// <returns>Detached exploration events in discovery order.</returns>
    public ExploreRandomEventSave[] CaptureRandomEvents()
    {
        return JsonConvert.DeserializeObject<ExploreRandomEventSave[]>(
            JsonConvert.SerializeObject(state.explore.randomEvents.Values));
    }

    /// <summary>Reads one detached discovery using its actual instance identity.</summary>
    /// <param name="eventId">Discovery identity selected on the map.</param>
    /// <returns>The instance or null when no such discovery exists.</returns>
    public ExploreRandomEventSave ReadRandomEvent(string eventId)
    {
        if (string.IsNullOrEmpty(eventId) || !state.explore.randomEvents.TryGetValue(eventId, out var value))
            return null;

        return JsonConvert.DeserializeObject<ExploreRandomEventSave>(JsonConvert.SerializeObject(value));
    }

    /// <summary>Captures all committed hero income for the tax report.</summary>
    /// <returns>Detached conserved income and delivery records.</returns>
    public HomeHeroTaxSave[] CaptureTaxes()
    {
        return JsonConvert.DeserializeObject<HomeHeroTaxSave[]>(JsonConvert.SerializeObject(state.tax.entries.Values));
    }

    /// <summary>Captures only withheld tax that still requires actual village navigation.</summary>
    /// <returns>Detached pending hero deliveries.</returns>
    public HomeHeroTaxSave[] CapturePendingTaxes()
    {
        return CaptureTaxes().Where(entry => !entry.submitted && entry.tax > 0).ToArray();
    }

    /// <summary>Moves withheld tax to the village balance exactly once after real arrival.</summary>
    /// <param name="heroId">Actual hero at the original tax point.</param>
    /// <param name="receiptId">Income receipt carried by this route.</param>
    /// <returns>Whether this delivery committed.</returns>
    public bool SubmitHeroTax(int heroId, string receiptId)
    {
        if (string.IsNullOrEmpty(receiptId) || !state.tax.entries.TryGetValue(receiptId, out var entry)
            || entry.heroId != heroId || entry.submitted || entry.tax <= 0)
            return false;

        var next = Snapshot();
        next.tax.entries[receiptId].submitted = true;
        next.tax.balance = checked(next.tax.balance + entry.tax);
        Commit(next);

        return true;
    }

    /// <summary>Collects delivered tax with a separate nonempty collection receipt.</summary>
    /// <param name="receiptId">Unique request identity retained for repeated delivery.</param>
    /// <param name="amount">Balance frozen by the actual receive button.</param>
    /// <returns>Whether player gold and the collection observation committed.</returns>
    public bool ReceiveTax(string receiptId, long amount)
    {
        if (string.IsNullOrEmpty(receiptId) || state.tax.collectionReceipts.ContainsKey(receiptId)
            || amount <= 0 || amount > state.tax.balance)
            return false;

        var next = Snapshot();
        next.tax.balance -= amount;
        next.tax.collections = checked(next.tax.collections + 1);
        next.tax.collectionReceipts.Add(receiptId, amount);
        Add(next, configuration.GoldID, amount);
        Commit(next);

        return true;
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
        var next = Snapshot();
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

        var next = Snapshot();
        next.explore.randomEvents[eventId].status = ExploreRandomEventStatus.Available;
        Commit(next);

        return true;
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
        if (!updating && (current.status != ExploreRandomEventStatus.Available
            || current.assemblies.Contains(report.attemptId)))
            return false;

        var definition = Config.Excel.exploreRandomEventConfig[current.defId];
        if (definition.BattleID != report.stageId || !updating && Count(definition.CostItemID) < definition.CostAmount)
            return false;

        var next = Snapshot();
        var accepted = next.explore.randomEvents[report.eventId];
        if (!updating)
        {
            next.items[definition.CostItemID] -= definition.CostAmount;
            accepted.assemblies.Add(report.attemptId);
            accepted.attemptId = report.attemptId;
            accepted.status = ExploreRandomEventStatus.Assembled;
        }
        report.taxRate = updating ? current.assembly.taxRate
            : Config.Excel.homeSettlementConfig[state.settlementLevel].Tax;
        accepted.assembly = report.Capture();
        Commit(next);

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

        var settled = current.assembly.Capture();
        var next = Snapshot();
        settled.rewardCount = 0;
        settled.grantedRewards = new List<FightReward>();
        foreach (var lane in settled.formation.Where(lane => lane.won == true))
        {
            var killed = new HashSet<int>(lane.encounters.SelectMany(room => room.rounds)
                .SelectMany(round => round.actions).SelectMany(action => action.effects)
                .SelectMany(effect => effect.targets).Where(target => target.health == 0)
                .Select(target => target.instanceId));
            long gross = lane.encounters.SelectMany(room => room.enemies)
                .Where(enemy => killed.Contains(enemy.instanceId)).GroupBy(enemy => enemy.instanceId)
                .Sum(group => group.First().gold);
            var members = lane.GetMembers().OrderBy(member => member.slot).ToArray();
            for (int index = 0; index < members.Length; index++)
            {
                var member = members[index];
                long share = gross / members.Length + (index < gross % members.Length ? 1 : 0);
                long tax = checked(share * settled.taxRate) / 100;
                long net = share - tax;
                string receipt = settled.attemptId + ":" + member.ownedHeroId;
                next.tax.entries.Add(receipt, new HomeHeroTaxSave
                {
                    receiptId = receipt,
                    eventId = settled.eventId,
                    attemptId = settled.attemptId,
                    heroId = member.ownedHeroId,
                    lane = lane.id,
                    slot = member.slot,
                    gross = share,
                    net = net,
                    tax = tax,
                    submitted = tax == 0
                });
                if (member.ownedHeroId == next.heroId)
                    next.heroGold = checked(next.heroGold + net);
                else
                    next.heroGoldById[member.ownedHeroId] = checked(ReadHeroGold(next, member.ownedHeroId) + net);
            }
        }
        var randomEvent = next.explore.randomEvents[report.eventId];
        randomEvent.status = settled.won ? ExploreRandomEventStatus.Reward : ExploreRandomEventStatus.Available;
        if (settled.won)
            randomEvent.victories = checked(randomEvent.victories + 1);
        next.fightReceipts.Add(settled.attemptId);
        next.lastFight = settled;
        Commit(next);
        report.taxRate = settled.taxRate;
        report.rewardCount = 0;
        report.grantedRewards = settled.grantedRewards;

        return true;
    }
}
