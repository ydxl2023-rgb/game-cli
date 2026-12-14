using Oathx.Entity;
using System.Linq;
using System.Collections.Generic;

/// <summary>Validates and applies tax receipts inside the unique village transaction.</summary>
public sealed class TaxEntity : XEntity
{
    /// <summary>Maps a real deposit to the Beijing calendar, preserving undated legacy receipts.</summary>
    /// <param name="utcTicks">UTC timestamp from the village clock, or zero.</param>
    /// <returns>Calendar day in Beijing, or the minimum date for historical entries.</returns>
    public static System.DateTime ReportDay(long utcTicks)
    {
        return utcTicks == 0 ? System.DateTime.MinValue
            : new System.DateTime(utcTicks, System.DateTimeKind.Utc).AddHours(8).Date;
    }

    /// <summary>Totals only tax actually deposited on the supplied Beijing day.</summary>
    /// <param name="entries">Committed receipts independent of later manual collection.</param>
    /// <param name="day">Beijing calendar day to report.</param>
    /// <returns>Submitted gold for this day without undated history or pending bags.</returns>
    public static long DailyTax(IEnumerable<HomeHeroTaxSave> entries, System.DateTime day)
    {
        return entries.Where(entry => entry.submitted && entry.submittedUtcTicks > 0
            && ReportDay(entry.submittedUtcTicks) == day).Sum(entry => entry.tax);
    }

    /// <summary>Checks both contents of the hero bag, including deliveries with no tax.</summary>
    /// <param name="entry">Income receipt for one participating hero.</param>
    /// <returns>Whether this hero must visit the tax office.</returns>
    internal static bool IsPending(HomeHeroTaxSave entry)
    {
        return !entry.submitted && (entry.tax > 0 || entry.materials.Count > 0);
    }

    /// <summary>Moves withheld tax to the village balance exactly once after real arrival.</summary>
    /// <param name="next">Detached atomic village candidate.</param>
    /// <param name="heroId">Actual hero at the original tax point.</param>
    /// <param name="receiptId">Income receipt carried by this route.</param>
    /// <returns>Whether this delivery committed.</returns>
    internal static bool SubmitHeroTax(HomeVillageSave next, int heroId, string receiptId)
    {
        if (string.IsNullOrEmpty(receiptId) || !next.tax.entries.TryGetValue(receiptId, out var entry)
            || entry.heroId != heroId || entry.receiptId != receiptId || !IsPending(entry))
            return false;

        foreach (var item in entry.materials)
            HomeVillageEntity.Add(next, item.itemId, item.amount);

        entry.submitted = true;
        entry.submittedUtcTicks = System.DateTime.UtcNow.Ticks;
        next.tax.balance = checked(next.tax.balance + entry.tax);

        return true;
    }

    /// <summary>Collects delivered tax with a separate nonempty collection receipt.</summary>
    /// <param name="next">Detached atomic village candidate.</param>
    /// <param name="goldId">Configured player currency identity.</param>
    /// <param name="receiptId">Unique request identity retained for repeated delivery.</param>
    /// <param name="amount">Balance frozen by the actual receive button.</param>
    /// <returns>Whether player gold and the collection observation committed.</returns>
    internal static bool ReceiveTax(HomeVillageSave next, string receiptId, long amount, int goldId)
    {
        if (string.IsNullOrEmpty(receiptId) || next.tax.collectionReceipts.ContainsKey(receiptId)
            || amount <= 0 || amount > next.tax.balance)
            return false;

        next.tax.balance -= amount;
        next.tax.collections = checked(next.tax.collections + 1);
        next.tax.collectionReceipts.Add(receiptId, amount);
        next.items.TryGetValue(goldId, out long current);
        next.items[goldId] = checked(current + amount);

        return true;
    }

    /// <summary>Applies original conserved lane income and withheld tax inside the same battle candidate.</summary>
    /// <param name="next">Village candidate committed with battle progress and receipts.</param>
    /// <param name="settled">Frozen terminal report carrying the accepted tax rate and participant identities.</param>
    internal static void AccrueBattleIncome(HomeVillageSave next, FightReport settled)
    {
        foreach (var lane in settled.formation)
        {
            var killed = new HashSet<int>(lane.encounters.SelectMany(room => room.rounds)
                .SelectMany(round => round.actions).SelectMany(action => action.effects)
                .SelectMany(effect => effect.targets).Where(target => target.health == 0)
                .Select(target => target.instanceId));
            long gross = lane.won == true ? lane.encounters.SelectMany(room => room.enemies)
                .Where(enemy => killed.Contains(enemy.instanceId)).GroupBy(enemy => enemy.instanceId)
                .Sum(group => group.First().gold) : 0;
            var members = lane.GetMembers().OrderBy(member => member.slot).ToArray();
            for (int index = 0; index < members.Length; index++)
            {
                var member = members[index];
                var materials = FightMaterialDrops.Assign(settled, lane, member.ownedHeroId);
                if (lane.won != true && materials.Count == 0)
                    continue;

                long share = gross / members.Length + (index < gross % members.Length ? 1 : 0);
                long tax = checked(share * settled.taxRate) / 100;
                long net = share - tax;
                string receipt = settled.attemptId + ":" + member.ownedHeroId;

                var entry = new HomeHeroTaxSave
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
                    materials = materials,
                    submitted = tax == 0 && materials.Count == 0
                };

                next.tax.entries.Add(receipt, entry);
                if (net == 0)
                    continue;

                if (member.ownedHeroId == next.heroId)
                    next.heroGold = checked(next.heroGold + net);
                else
                    next.heroGoldById[member.ownedHeroId]
                        = checked(HomeVillageEntity.ReadHeroGold(next, member.ownedHeroId) + net);
            }
        }
    }
}
