using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Observes live normal-call receipts and explicitly exercises detached transaction boundaries.</summary>
public static class MiniwowRecruitTransactionProbe
{
    /// <summary>Reads actual ownership, cost, random state and result without mutating gameplay.</summary>
    /// <returns>A detached snapshot suitable for independent before-and-after comparison.</returns>
    public static string Observe()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var saved = home.village.Snapshot();

        return JsonConvert.SerializeObject(new {
            saved.recruit,
            items = saved.items,
            ownedHeroes = home.village.heroes.GetHeroIds(),
            recruit.selectedStep,
            mainPageOpen = UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out _)
        });
    }

    /// <summary>Replays one identified business intention for idempotency checks on a protected live fixture.</summary>
    /// <param name="transactionId">Exact accepted or deliberately new operation identity.</param>
    /// <returns>Live state after dispatch; this injection is not evidence of a pointer click.</returns>
    public static string RetryOperation(string transactionId)
    {
        XPluginUtility.FireEvent(new ReqRecruitCall {
            sourceKey = nameof(UIRecruitCall),
            transactionId = transactionId
        });

        return Observe();
    }

    /// <summary>Replays a result acknowledgement identity to check that stale acknowledgements are ignored.</summary>
    /// <param name="transactionId">The previously displayed pending result identity.</param>
    /// <returns>Live state after the explicit boundary injection.</returns>
    public static string RetryAcknowledgement(string transactionId)
    {
        XPluginUtility.FireEvent(new ReqRecruitCallResultClose {
            sourceKey = nameof(UIRecruitCall),
            transactionId = transactionId
        });

        return Observe();
    }

    /// <summary>Runs deterministic business cases on synthetic detached candidates without changing the live archive.</summary>
    /// <returns>Inputs, actual results and assertions; no UI or natural player flow is claimed.</returns>
    public static string CheckDetached()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var step = Config.Excel.recruitStepConfig.Values
            .Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        string archiveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        var inputs = new[] {
            new { seed = 4u, expected = 127, alreadyOwned = false },
            new { seed = 8u, expected = 139, alreadyOwned = true }
        };

        var cases = new List<object>();
        foreach (var input in inputs)
        {
            var candidate = home.village.Snapshot();
            candidate.heroId = 125;
            candidate.recruit.heroes = new HashSet<int> { 129, 133, 139 };
            if (input.alreadyOwned)
            {
                candidate.recruit.heroes.Add(127);
                candidate.recruit.heroes.Add(143);
            }

            candidate.recruit.regularCount = 1;
            candidate.recruit.completed.Add(step.ID);
            candidate.recruit.pendingCall = 0;
            candidate.recruit.pendingCallReceipt = string.Empty;
            candidate.recruit.randomInitialized = true;
            candidate.recruit.randomState = input.seed;
            candidate.items[step.CostItemID] = step.CostCount;
            candidate.items[Config.Excel.recruitResultConfig[input.expected].ChipID] = 0;
            string identity = "detached-recruit-" + input.seed;
            candidate.recruit.callReceipts.Remove(identity);
            if (!recruit.Call(candidate, step, tasks, identity))
                throw new InvalidOperationException("A legal detached normal call was rejected.");

            int expectedFragments = input.alreadyOwned
                ? Config.Excel.recruitResultConfig[input.expected].DuplicateFragments : 0;
            if (candidate.recruit.pendingCall != input.expected
                || candidate.recruit.pendingCallFragments != expectedFragments
                || candidate.recruit.regularCount != 2 || candidate.items[step.CostItemID] != 0
                || candidate.recruit.pendingCallNewHero == input.alreadyOwned)
                throw new InvalidOperationException("Detached result, ownership, cost or count did not match.");

            string committed = JsonConvert.SerializeObject(candidate);
            if (recruit.Call(candidate, step, tasks, identity)
                || recruit.Call(candidate, step, tasks, identity + "-while-pending")
                || JsonConvert.SerializeObject(candidate) != committed)
                throw new InvalidOperationException("A pending result accepted an additional normal call.");

            candidate = JsonConvert.DeserializeObject<HomeVillageSave>(committed);
            if (JsonConvert.SerializeObject(candidate) != committed)
                throw new InvalidOperationException("Detached result did not survive a serialization roundtrip.");

            cases.Add(new {
                input,
                expectedFragments,
                candidate.recruit,
                candidate.items
            });
        }

        if (archiveBefore != JsonConvert.SerializeObject(home.village.Snapshot()))
            throw new InvalidOperationException("Detached transaction checks modified the live village archive.");

        return JsonConvert.SerializeObject(new { passed = true, source = "synthetic detached candidates", cases });
    }
}
