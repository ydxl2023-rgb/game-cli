using Oathx.Entity;
using System.Linq;
using System.Collections.Generic;

/// <summary>Validates and applies tax receipts inside the unique village transaction.</summary>
public sealed class TaxEntity : XEntity
{
    /// <summary>Moves withheld tax to the village balance exactly once after real arrival.</summary>
    /// <param name="next">Detached atomic village candidate.</param>
    /// <param name="heroId">Actual hero at the original tax point.</param>
    /// <param name="receiptId">Income receipt carried by this route.</param>
    /// <returns>Whether this delivery committed.</returns>
    internal static bool SubmitHeroTax(HomeVillageSave next, int heroId, string receiptId)
    {
        if (string.IsNullOrEmpty(receiptId) || !next.tax.entries.TryGetValue(receiptId, out var entry)
            || entry.heroId != heroId || entry.submitted || entry.tax <= 0)
            return false;

        next.tax.entries[receiptId].submitted = true;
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
                    next.heroGoldById[member.ownedHeroId]
                        = checked(HomeVillageEntity.ReadHeroGold(next, member.ownedHeroId) + net);
            }
        }
    }
}
