using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Independent scoped recruitment observations and explicitly isolated rule transactions.</summary>
public static class RecruitAutoDeployReview
{
    /// <summary>Temporary isolated preference key, never used by product systems.</summary>
    private const string fixtureKey = "acceptance.recruitautodeploy.fixture";

    /// <summary>Queries the live aggregate, its exact persistence and the default or customized roster.</summary>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        return JsonConvert.SerializeObject(new
        {
            save = saved,
            persisted = JObject.Parse(PlayerPrefs.GetString(key)),
            projected = BattleDeploymentEntity.Capture(saved, home.village.heroes),
            owned = home.village.heroes.GetHeroIds().Select(id => new
            {
                id,
                eligible = BattleDeploymentEntity.IsEligible(saved, home.village.heroes.Find(id)),
                health = home.village.heroes.Find(id).healthPercent
            })
        });
    }

    /// <summary>Sends a declared duplicate user intent through the actual recruitment System.</summary>
    public static string Duplicate(string transactionId)
    {
        XPluginUtility.FireEvent(new ReqRecruitCall { transactionId = transactionId });
        return Snapshot();
    }

    /// <summary>Runs real aggregate methods with a separate persisted key and detached fixtures.</summary>
    public static string DetachedCases(string source)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string liveKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string liveBefore = PlayerPrefs.GetString(liveKey);
        string liveEntityBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        if (PlayerPrefs.HasKey(fixtureKey))
            throw new InvalidOperationException("A prior isolated fixture key remains.");
        var results = new List<object>();
        foreach (string kind in new[] { "normal", "insufficient", "prerequisite", "already-owned", "full", "ineligible", "repeat-and-manual-remove" })
            results.Add(RunCase(source, kind));
        return JsonConvert.SerializeObject(new
        {
            declaration = "Detached rule fixtures; production HomeVillage ExecuteRecruitCall with an isolated temporary preference key. No live gameplay data or seed edited.",
            results,
            livePreferenceUnchanged = liveBefore == PlayerPrefs.GetString(liveKey),
            liveEntityUnchanged = liveEntityBefore == JsonConvert.SerializeObject(home.village.Snapshot()),
            temporaryKeyAbsent = !PlayerPrefs.HasKey(fixtureKey)
        });
    }

    /// <summary>Builds a detached source-backed fixture and releases every owned entity and key.</summary>
    private static object RunCase(string source, string kind)
    {
        var preferences = JObject.Parse(File.ReadAllText(source));
        var fixture = JsonConvert.DeserializeObject<HomeVillageSave>((string)preferences["home.homeentity.village"]);
        var taskSave = JsonConvert.DeserializeObject<TaskCollectionSave>((string)preferences["task.taskcollectionentity.chapterid"]);
        var step = Config.Excel.recruitStepConfig.Values.Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        var tasks = new TaskCollectionEntity();
        var recruit = new RecruitEntity();
        HomeVillageEntity village = null;
        var changes = new List<string>();
        try
        {
            tasks.OpenChapter(taskSave.chapterId);
            foreach (var receipt in taskSave.tasks)
            {
                tasks.Dispatch(receipt.id);
                tasks.GetTask(receipt.id).Restore(receipt.progress, receipt.status);
            }
            if (kind == "insufficient")
            {
                fixture.items[step.CostItemID] = 0;
                changes.Add("Cost inventory0");
            }
            if (kind == "prerequisite")
            {
                tasks.GetTask(step.RequiredTaskID).Restore(0, TaskStatus.Active);
                changes.Add("RequiredTask Active0 instead of Claimed");
            }
            if (kind == "already-owned")
            {
                fixture.recruit.heroes.Add(step.HeroID);
                changes.Add("First guaranteed hero already owned");
            }
            if (kind == "full")
            {
                fixture.recruit.heroes.Add(127);
                fixture.deployment = new BattleDeploymentSave();
                int[] ids = { 125, 129, 133, 127 };
                for (int index = 0; index < ids.Length; index++)
                    fixture.deployment.slots.Add(new BattleDeploymentSlot
                    {
                        ownedHeroId = ids[index], lane = index % 3 + 1, slot = index / 3
                    });
                changes.Add("Declared fourth owned127 and explicit valid capacity4 deployment");
            }
            if (kind == "ineligible")
            {
                fixture.recruit.health[step.HeroID] = 0;
                changes.Add("Declared health override0 for newly acquired hero");
            }
            if (kind == "repeat-and-manual-remove")
            {
                fixture.items[step.CostItemID] = 40;
                changes.Add("Declared inventory40 for bounded real-rule repeat coverage; no random seed selected");
            }
            // The normal constructor reads the already-normalized live save; then this
            // detached instance receives only isolated state/key/children before any call.
            string liveKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
            string liveBefore = PlayerPrefs.GetString(liveKey);
            village = new HomeVillageEntity(0);
            if (liveBefore != PlayerPrefs.GetString(liveKey))
                throw new InvalidOperationException("Detached construction unexpectedly normalized live data.");
            village.heroes.Destroy();
            village.buildings.Destroy();
            Set(village, "storageKey", fixtureKey);
            Set(village, "state", fixture);
            Set(village, "<heroes>k__BackingField", new HeroCollectionEntity(fixture));
            Set(village, "<buildings>k__BackingField", new BuildingEntity(fixture.buildings));
            var before = village.Snapshot();
            var beforeDeployment = BattleDeploymentEntity.Capture(before, village.heroes);
            string token = "independent-" + Guid.NewGuid().ToString("N");
            bool accepted = village.ExecuteRecruitCall(recruit, step, tasks, token);
            var committed = village.Snapshot();
            string persistedText = accepted ? PlayerPrefs.GetString(fixtureKey) : null;
            string snapshotText = JsonConvert.SerializeObject(committed);
            bool persistedEquals = !accepted || persistedText == snapshotText;
            bool duplicateAccepted = village.ExecuteRecruitCall(recruit, step, tasks, token);
            var afterDuplicate = village.Snapshot();
            var repeat = new List<object>();
            BattleDeploymentStatus? removed = null;
            BattleDeploymentSave removedDeployment = null;
            if (kind == "repeat-and-manual-remove")
            {
                removed = village.ExecuteDeployment(new BattleEntryEntity(), step.HeroID, false);
                removedDeployment = village.Snapshot().deployment;
                bool acknowledged = village.AcknowledgeRecruitCall(token);
                repeat.Add(new { acknowledged, after = village.Snapshot() });
                bool sawNew = false;
                bool sawDuplicate = false;
                for (int index = 0; index < 30 && (!sawNew || !sawDuplicate); index++)
                {
                    var repeatBefore = village.Snapshot();
                    string nextToken = "independent-repeat-" + Guid.NewGuid().ToString("N");
                    bool called = village.ExecuteRecruitCall(recruit, step, tasks, nextToken);
                    var next = village.Snapshot();
                    if (!called)
                        throw new InvalidOperationException("Declared legal repeat unexpectedly rejected.");
                    sawNew |= next.recruit.pendingCallNewHero;
                    sawDuplicate |= !next.recruit.pendingCallNewHero;
                    repeat.Add(new { before = repeatBefore, called, after = next });
                    village.AcknowledgeRecruitCall(nextToken);
                }
                if (!sawNew || !sawDuplicate)
                    throw new InvalidOperationException("Bounded actual random sequence did not cover both outputs; no seed selected.");
            }
            return new
            {
                kind, changes, before, beforeDeployment, accepted, committed, persistedEquals,
                persistedText, snapshotText,
                duplicateAccepted, afterDuplicate, removed, removedDeployment, repeat,
                final = village.Snapshot()
            };
        }
        finally
        {
            village?.Destroy();
            recruit.Destroy();
            tasks.Destroy();
            PlayerPrefs.DeleteKey(fixtureKey);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Assigns only private fields of an explicitly isolated acceptance instance.</summary>
    private static void Set(object owner, string name, object value)
    {
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
    }
}
