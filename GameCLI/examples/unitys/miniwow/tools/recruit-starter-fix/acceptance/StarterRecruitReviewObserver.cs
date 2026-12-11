using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Widget;
using UnityEditor;
using UnityEngine.UI;

/// <summary>Reads real recruitment projections and tests detached starter transactions only.</summary>
public static class StarterRecruitReviewObserver
{
    /// <summary>Reads the actual pool, saved receipt and native probability text without changing them.</summary>
    /// <returns>Detached authoritative state and current native controls.</returns>
    public static string Observe()
    {
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var recruit = manager.QueryEntity<RecruitEntity>();
        var step = Config.Excel.recruitStepConfig.Values.Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        var saved = home.village.Snapshot();
        bool opened = UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget);
        return JsonConvert.SerializeObject(new {
            saved,
            probabilities = Config.Excel.recruitHeroConfig.Values.Where(row => row.TaskID == step.ID)
                .Select(row => new { heroId = row.ID, fraction = recruit.GetCallProbability(saved, step, row.ID) }),
            pageOpen = opened,
            probabilityTexts = opened ? widget.GetComponentsInChildren<Text>(true)
                .Where(text => new[] { "FirstProbability", "SecondProbability", "ThirdProbability" }.Contains(text.name))
                .Select(text => new { text.name, text.text, active = text.gameObject.activeInHierarchy,
                    activeSelf = text.gameObject.activeSelf }).ToArray() : null,
            images = opened ? widget.GetComponentsInChildren<Image>(true)
                .Select(image => new { image.name, active = image.gameObject.activeInHierarchy,
                    activeSelf = image.gameObject.activeSelf,
                    parent = image.transform.parent == null ? string.Empty : image.transform.parent.name,
                    spritePath = image.sprite == null ? string.Empty : AssetDatabase.GetAssetPath(image.sprite),
                    spriteName = image.sprite == null ? string.Empty : image.sprite.name }).ToArray() : null,
            texts = opened ? widget.GetComponentsInChildren<Text>(true)
                .Select(text => new { text.name, text.text, active = text.gameObject.activeInHierarchy }).ToArray() : null
        });
    }

    /// <summary>Executes meaningful detached candidates without modifying or committing the live archive.</summary>
    /// <returns>Inputs, actual outputs and explicit scope limits.</returns>
    public static string CheckDetached()
    {
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var recruit = manager.QueryEntity<RecruitEntity>();
        var step = Config.Excel.recruitStepConfig.Values.Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        var tasks = new TaskCollectionEntity();
        var cases = new List<object>();
        try
        {
            tasks.Dispatch(step.RequiredTaskID);
            tasks.GetTask(step.RequiredTaskID).Restore(Config.Excel.taskConfig[step.RequiredTaskID].FinishValue, TaskStatus.Claimed);
            tasks.Dispatch(step.ID);
            foreach (uint seed in new[] { 0u, uint.MaxValue })
            {
                var candidate = Fixture(home.village.Snapshot(), step, 0, seed, new[] { 129, 133 });
                var draws = new List<object>();
                for (int index = 0; index < 3; index++)
                {
                    CheckProbabilities(recruit, candidate, step);
                    string identity = "detached-starter-" + seed + "-" + index;
                    var before = Copy(candidate);
                    Require(recruit.Call(candidate, step, tasks, identity), "Legal starter call rejected.");
                    CheckAtomic(before, candidate, step, identity);
                    Require(candidate.recruit.pendingCallNewHero && candidate.recruit.pendingCallFragments == 0,
                        "Starter roster produced a duplicate before completion.");
                    if (index == 0)
                        Require(candidate.recruit.pendingCall == 139, "Original first result changed.");
                    draws.Add(new { before = before.recruit, after = Copy(candidate).recruit });
                    CheckPendingAndRetry(recruit, candidate, step, tasks, identity);
                    ClearDetachedPresentation(candidate);
                    string afterAcknowledgement = JsonConvert.SerializeObject(candidate);
                    Require(!recruit.Call(candidate, step, tasks, identity)
                        && afterAcknowledgement == JsonConvert.SerializeObject(candidate), "Retired receipt redrew after acknowledgement.");
                }
                Require(candidate.recruit.heroes.SetEquals(new[] { 129, 133, 139, 143, 127 }), "Three calls did not complete the six-hero roster.");
                CheckProbabilities(recruit, candidate, step);
                var repeatBefore = Copy(candidate);
                string repeatId = "detached-repeat-" + seed;
                Require(recruit.Call(candidate, step, tasks, repeatId), "Complete pool rejected a normal repeat.");
                CheckAtomic(repeatBefore, candidate, step, repeatId);
                Require(!candidate.recruit.pendingCallNewHero && candidate.recruit.pendingCallFragments == 10,
                    "Complete roster changed the original duplicate conversion.");
                cases.Add(new { kind = "first-three-then-repeat", seed, draws, repeat = candidate.recruit });
            }

            foreach (long count in new[] { 3L, 19L })
            {
                var candidate = Fixture(home.village.Snapshot(), step, count, (uint)count,
                    new[] { 129, 133, 139, 143 });
                CheckProbabilities(recruit, candidate, step);
                var before = Copy(candidate);
                string identity = "detached-old-count-" + count;
                Require(recruit.Call(candidate, step, tasks, identity), "Old incomplete roster was rejected.");
                CheckAtomic(before, candidate, step, identity);
                Require(candidate.recruit.pendingCall == 127 && candidate.recruit.pendingCallNewHero
                    && candidate.recruit.pendingCallFragments == 0, "Historical call count bypassed missing127.");
                cases.Add(new { kind = "old-count-missing127", count, before = before.recruit, after = candidate.recruit });
            }

            var poor = Fixture(home.village.Snapshot(), step, 3, 71u, new[] { 129, 133, 139, 143 });
            poor.items[step.CostItemID] = step.CostCount - 1;
            RejectUnchanged(recruit, poor, step, tasks, "detached-insufficient");
            cases.Add(new { kind = "insufficient", unchanged = true });
            var maximum = Fixture(home.village.Snapshot(), step, long.MaxValue, 91u, new[] { 129, 133, 139, 143 });
            RejectUnchanged(recruit, maximum, step, tasks, "detached-max-count");
            cases.Add(new { kind = "max-count", unchanged = true });

            var oldPending = Fixture(home.village.Snapshot(), step, 3, 4u, new[] { 129, 133, 139, 143 });
            oldPending.recruit.pendingCall = 139;
            oldPending.recruit.pendingCallReceipt = string.Empty;
            oldPending.recruit.pendingCallNewHero = false;
            oldPending.recruit.pendingCallFragments = 10;
            oldPending.recruit.pendingCallRuleVersion = 1;
            string originalPending = JsonConvert.SerializeObject(oldPending);
            oldPending = Copy(oldPending);
            Require(originalPending == JsonConvert.SerializeObject(oldPending), "Legacy pending result changed during JSON roundtrip.");
            RejectUnchanged(recruit, oldPending, step, tasks, "detached-old-pending");
            cases.Add(new { kind = "legacy-rule1-empty-receipt", unchanged = true, result = oldPending.recruit });
            Require(liveBefore == JsonConvert.SerializeObject(home.village.Snapshot()), "Detached boundary modified the live village.");
            return JsonConvert.SerializeObject(new { assertionsPassed = true, productAcceptancePassed = false,
                scope = "synthetic detached transaction candidates only; no native pointer, deployment or natural-source claim",
                actualProductionAcknowledgementTested = false, liveArchiveUnchanged = true, cases });
        }
        finally
        {
            tasks.Destroy();
        }
    }

    /// <summary>Builds a declared detached candidate while preserving unrelated village data.</summary>
    private static HomeVillageSave Fixture(HomeVillageSave value, Config.RecruitStep step, long count, uint seed, int[] owned)
    {
        value.heroId = 125;
        value.recruit = new RecruitSave {
            heroes = new HashSet<int>(owned), regularCount = count, randomState = seed, randomInitialized = true
        };
        if (count > 0)
            value.recruit.completed.Add(step.ID);
        value.items[step.CostItemID] = step.CostCount * 5;
        foreach (int hero in new[] { 127, 139, 143 })
            value.items[Config.Excel.recruitResultConfig[hero].ChipID] = 17;
        return value;
    }

    /// <summary>Checks exact pool probabilities and purity using explicit independent expected fractions.</summary>
    private static void CheckProbabilities(RecruitEntity recruit, HomeVillageSave value, Config.RecruitStep step)
    {
        string before = JsonConvert.SerializeObject(value);
        var missing = new[] { 127, 139, 143 }.Where(hero => hero != value.heroId && !value.recruit.heroes.Contains(hero)).ToArray();
        foreach (int hero in new[] { 127, 139, 143, 138 })
        {
            double expected = value.recruit.regularCount == 0 ? (hero == 139 ? 1 : 0)
                : missing.Length > 0 ? (missing.Contains(hero) ? 1.0 / missing.Length : 0)
                : hero == 138 ? 0 : 1.0 / 3;
            Require(Math.Abs(recruit.GetCallProbability(value, step, hero) - expected) < .000001,
                "Actual probability differs from the approved effective pool.");
        }
        Require(before == JsonConvert.SerializeObject(value), "Probability query advanced stream or modified candidate.");
    }

    /// <summary>Checks the complete economic transaction with exactly one actual selected result.</summary>
    private static void CheckAtomic(HomeVillageSave before, HomeVillageSave after, Config.RecruitStep step, string identity)
    {
        int hero = after.recruit.pendingCall;
        Require(new[] { 127, 139, 143 }.Contains(hero), "Result escaped original starter pool.");
        bool owned = before.heroId == hero || before.recruit.heroes.Contains(hero);
        var expected = Copy(before);
        expected.items[step.CostItemID] -= step.CostCount;
        int fragments = owned ? Config.Excel.recruitResultConfig[hero].DuplicateFragments : 0;
        if (owned)
            expected.items[Config.Excel.recruitResultConfig[hero].ChipID] += fragments;
        else
            expected.recruit.heroes.Add(hero);
        expected.recruit.regularCount++;
        expected.recruit.pendingCall = hero;
        expected.recruit.pendingCallReceipt = identity;
        expected.recruit.pendingCallNewHero = !owned;
        expected.recruit.pendingCallFragments = fragments;
        expected.recruit.pendingCallRuleVersion = 2;
        expected.recruit.randomState = after.recruit.randomState;
        expected.recruit.randomInitialized = true;
        expected.recruit.callReceipts.Add(identity);
        expected.recruit.completed.Add(step.ID);
        Require(JToken.DeepEquals(JToken.FromObject(expected), JToken.FromObject(after)), "Transaction changed an unrelated field or missed an atomic effect.");
    }

    /// <summary>Verifies original pending and duplicate-intention rejection without clearing real data.</summary>
    private static void CheckPendingAndRetry(RecruitEntity recruit, HomeVillageSave value, Config.RecruitStep step,
        TaskCollectionEntity tasks, string identity)
    {
        RejectUnchanged(recruit, value, step, tasks, identity);
        RejectUnchanged(recruit, value, step, tasks, identity + "-while-pending");
    }

    /// <summary>Requires a rejected detached intention to preserve the complete candidate.</summary>
    private static void RejectUnchanged(RecruitEntity recruit, HomeVillageSave value, Config.RecruitStep step,
        TaskCollectionEntity tasks, string identity)
    {
        string before = JsonConvert.SerializeObject(value);
        Require(!recruit.Call(value, step, tasks, identity) && before == JsonConvert.SerializeObject(value),
            "Rejected call changed inventory, receipt, ownership or random state.");
    }

    /// <summary>Advances a declared fixture between draws, without claiming to test the production acknowledgement.</summary>
    private static void ClearDetachedPresentation(HomeVillageSave value)
    {
        value.recruit.pendingCall = 0;
        value.recruit.pendingCallReceipt = string.Empty;
        value.recruit.pendingCallNewHero = false;
        value.recruit.pendingCallFragments = 0;
        value.recruit.pendingCallRuleVersion = 0;
    }

    /// <summary>Copies production JSON through its actual serializer without committing.</summary>
    private static HomeVillageSave Copy(HomeVillageSave value)
    {
        return JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(value));
    }

    /// <summary>Stops a boundary immediately on an observed defect.</summary>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
