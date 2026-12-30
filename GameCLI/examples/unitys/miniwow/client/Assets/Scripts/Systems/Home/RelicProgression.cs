using System.Collections.Generic;

/// <summary>One configured star transition in an ordered selection.</summary>
internal sealed class RelicStarStep
{
    /// <summary>Owned relic identity.</summary>
    internal int id
    { get; set; }

    /// <summary>Star count before this transition.</summary>
    internal int expectedStar
    { get; set; }

    /// <summary>Configured limit for this relic.</summary>
    internal int maxStar
    { get; set; }

    /// <summary>Exact inventory requirements for this transition.</summary>
    internal IReadOnlyDictionary<int, long> cost
    { get; set; }
}

/// <summary>Apply configured progression to the detached village candidate.</summary>
public sealed partial class RelicDrawSave
{
    /// <summary>Consume a complete fragment recipe for first ownership.</summary>
    /// <param name="items">Candidate balances.</param>
    /// <param name="expectedRevision">Displayed progression sequence.</param>
    /// <param name="id">Configured relic.</param>
    /// <param name="quality">Definition quality, including zero.</param>
    /// <param name="cost">Required fragment amounts.</param>
    /// <returns>Whether ownership was added.</returns>
    internal bool TrySynthesize(Dictionary<int, long> items, long expectedRevision, int id, int quality,
        IReadOnlyDictionary<int, long> cost)
    {
        if (!CanProgress(expectedRevision) || id <= 0 || quality < 0 || owned.ContainsKey(id)
            || !TryExchange(items, cost))
            return false;

        owned.Add(id, new OwnedRelic { quality = quality, isNew = true });
        progressRevision++;

        return true;
    }

    /// <summary>Purchase one resonance level after checking the reached map.</summary>
    /// <param name="items">Candidate balances.</param>
    /// <param name="expectedRevision">Displayed progression sequence.</param>
    /// <param name="id">Owned relic.</param>
    /// <param name="expectedLevel">Level targeted by the selected cost row.</param>
    /// <param name="maxLevel">Definition limit.</param>
    /// <param name="unlocked">Currently unlocked map identities.</param>
    /// <param name="requiredMap">Configured minimum map.</param>
    /// <param name="cost">Next level materials.</param>
    /// <returns>Whether exactly one level was purchased.</returns>
    internal bool TryLevelUp(Dictionary<int, long> items, long expectedRevision, int id, int expectedLevel,
        int maxLevel, HashSet<int> unlocked, int requiredMap, IReadOnlyDictionary<int, long> cost)
    {
        if (!CanProgress(expectedRevision) || id <= 0 || !owned.TryGetValue(id, out var relic)
            || expectedLevel < 0 || expectedLevel != relic.level || expectedLevel >= maxLevel
            || requiredMap < 1 || unlocked == null || !unlocked.Contains(requiredMap)
            || !TryExchange(items, cost))
            return false;

        relic.level++;
        progressRevision++;

        return true;
    }

    /// <summary>Purchase one star using the same checks as an ordered batch.</summary>
    /// <param name="items">Candidate balances.</param>
    /// <param name="expectedRevision">Displayed progression sequence.</param>
    /// <param name="id">Owned relic.</param>
    /// <param name="expectedStar">Current star count.</param>
    /// <param name="maxStar">Definition limit.</param>
    /// <param name="cost">Next star materials.</param>
    /// <returns>Whether the selected star was purchased.</returns>
    internal bool TryStarUp(Dictionary<int, long> items, long expectedRevision, int id, int expectedStar,
        int maxStar, IReadOnlyDictionary<int, long> cost)
    {
        var step = new RelicStarStep {
            id = id, expectedStar = expectedStar, maxStar = maxStar, cost = cost
        };

        return TryStarBatch(items, expectedRevision, new[] { step });
    }

    /// <summary>Stage all star counts and cumulative costs before publishing any change.</summary>
    /// <param name="items">Candidate balances.</param>
    /// <param name="expectedRevision">Displayed progression sequence.</param>
    /// <param name="steps">One transition per configured star, in purchase order.</param>
    /// <returns>Whether every transition could be funded in order.</returns>
    internal bool TryStarBatch(Dictionary<int, long> items, long expectedRevision, IReadOnlyList<RelicStarStep> steps)
    {
        if (!CanProgress(expectedRevision) || steps == null || steps.Count == 0)
            return false;

        var stars = new Dictionary<int, int>();
        var balances = new Dictionary<int, long>();
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            if (step == null || step.id <= 0 || !owned.TryGetValue(step.id, out var relic))
                return false;

            if (!stars.TryGetValue(step.id, out int current))
                current = relic.star;
            if (current < 0 || current != step.expectedStar || current >= step.maxStar
                || !StageCost(items, balances, step.cost))
                return false;

            stars[step.id] = current + 1;
        }

        foreach (var pair in balances)
            items[pair.Key] = pair.Value;
        foreach (var pair in stars)
            owned[pair.Key].star = pair.Value;
        progressRevision++;

        return true;
    }

    /// <summary>Charge the reset fee before crediting configured returns and clearing resonance.</summary>
    /// <param name="items">Candidate balances.</param>
    /// <param name="expectedRevision">Displayed progression sequence.</param>
    /// <param name="id">Owned relic.</param>
    /// <param name="expectedLevel">Level used to determine the refund.</param>
    /// <param name="nowUtc">Current Unix time in seconds.</param>
    /// <param name="cooldownSeconds">Configured cooldown in seconds.</param>
    /// <param name="cost">Reset fee.</param>
    /// <param name="refund">Configured returns through the current level.</param>
    /// <returns>Whether the level was reset while preserving stars.</returns>
    internal bool TryReset(Dictionary<int, long> items, long expectedRevision, int id, int expectedLevel,
        long nowUtc, long cooldownSeconds, IReadOnlyDictionary<int, long> cost, IReadOnlyDictionary<int, long> refund)
    {
        if (!CanProgress(expectedRevision) || id <= 0 || !owned.TryGetValue(id, out var relic)
            || expectedLevel <= 0 || relic.level != expectedLevel || nowUtc <= 0 || lastResetUtc < 0
            || cooldownSeconds < 0 || nowUtc < lastResetUtc
            || (lastResetUtc > 0 && nowUtc - lastResetUtc < cooldownSeconds)
            || refund == null || refund.Count == 0 || !TryExchange(items, cost, refund))
            return false;

        relic.level = 0;
        lastResetUtc = nowUtc;
        progressRevision++;

        return true;
    }

    /// <summary>Exchange one eligible, fully priced selection of fragments.</summary>
    /// <param name="items">Candidate balances.</param>
    /// <param name="expectedRevision">Displayed progression sequence.</param>
    /// <param name="cost">Selected input quantities from validated recipes.</param>
    /// <param name="reward">Corresponding configured outputs.</param>
    /// <returns>Whether all costs and outputs were settled.</returns>
    internal bool TryConvert(Dictionary<int, long> items, long expectedRevision,
        IReadOnlyDictionary<int, long> cost, IReadOnlyDictionary<int, long> reward)
    {
        if (!CanProgress(expectedRevision) || reward == null || reward.Count == 0 || !TryExchange(items, cost, reward))
            return false;

        progressRevision++;

        return true;
    }

    /// <summary>Reject stale actions and protect results awaiting acknowledgement.</summary>
    /// <param name="expectedRevision">Progress sequence used to prepare the operation.</param>
    /// <returns>Whether one operation can advance the sequence.</returns>
    private bool CanProgress(long expectedRevision)
    {
        return pending == null && progressRevision == expectedRevision
            && expectedRevision >= 0 && expectedRevision < long.MaxValue;
    }

    /// <summary>Reserve only affected balances and prevent a reward from paying its own fee.</summary>
    /// <param name="items">Candidate inventory before payment.</param>
    /// <param name="balances">Unpublished remaining balances from this operation.</param>
    /// <param name="cost">Positive quantities to consume.</param>
    /// <returns>Whether all debits were reserved.</returns>
    private static bool StageCost(Dictionary<int, long> items, Dictionary<int, long> balances,
        IReadOnlyDictionary<int, long> cost)
    {
        if (cost == null || cost.Count == 0)
            return false;

        foreach (var pair in cost)
        {
            if (!balances.TryGetValue(pair.Key, out long current))
                items.TryGetValue(pair.Key, out current);
            if (pair.Key <= 0 || pair.Value <= 0 || current < pair.Value)
                return false;

            balances[pair.Key] = current - pair.Value;
        }

        return true;
    }

    /// <summary>Validate all resulting balances before writing to the candidate.</summary>
    /// <param name="items">Candidate inventory.</param>
    /// <param name="cost">Required payment.</param>
    /// <param name="grants">Optional returns or conversion products.</param>
    /// <returns>Whether the entire exchange fit the inventory.</returns>
    private static bool TryExchange(Dictionary<int, long> items, IReadOnlyDictionary<int, long> cost,
        IReadOnlyDictionary<int, long> grants = null)
    {
        var balances = new Dictionary<int, long>();
        if (!StageCost(items, balances, cost))
            return false;

        if (grants != null)
        {
            foreach (var pair in grants)
            {
                if (!balances.TryGetValue(pair.Key, out long current))
                    items.TryGetValue(pair.Key, out current);
                if (pair.Key <= 0 || pair.Value <= 0 || current < 0 || current > long.MaxValue - pair.Value)
                    return false;

                balances[pair.Key] = current + pair.Value;
            }
        }

        foreach (var pair in balances)
            items[pair.Key] = pair.Value;

        return true;
    }
}
