using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Kind = Config.ETaskConditionType;

/// <summary>Retained GrowthReviewObserver.Navigation with production progress and day-boundary observations.</summary>
public static class CompletionObserver
{
    public static string Navigation(int buildingId)
    {
        var result = JObject.Parse(PartyReviewObserver.Navigation(buildingId));
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var residents = (HomeNpcSelection[])typeof(HomeScene).GetField("npcSelections", flags).GetValue(scene);
        var resident = residents.Single(value => value.Matches(buildingId));
        var destination = resident.GetNavigationPosition();
        if (!NavMesh.SamplePosition(destination, out var ground, 3f, NavMesh.AllAreas))
            throw new InvalidOperationException("Actual resident guide has no sampled native ground.");
        var camera = (Camera)typeof(HomeScene).GetField("sceneCamera", flags).GetValue(scene);
        var screen = camera.WorldToScreenPoint(destination);
        result["legacyVolumeDiagnosticTarget"] = result["target"].DeepClone();
        result["target"] = JArray.FromObject(new[] { ground.position.x, ground.position.y, ground.position.z });
        result["targetScreen"] = JArray.FromObject(new[] { screen.x, screen.y, screen.z });
        result["route"] = JArray.FromObject(scene.CalculateResidentRoute(buildingId)
            .Select(point => new[] { point.x, point.y, point.z }));
        result["navigationSource"] = "HomeNpcSelection.GetNavigationPosition / HomeScene.CalculateResidentRoute";
        return result.ToString();
    }

    public static string Scroll()
    {
        var view = UnityEngine.Object.FindObjectOfType<UIHomeTaxReport>();
        var scroll = view ? view.GetComponentInChildren<ScrollRect>() : null;
        if (!scroll || !scroll.content || scroll.content.rect.height <= ((RectTransform)scroll.transform).rect.height)
            return "null";
        var value = scroll.verticalNormalizedPosition;
        var pointer = new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0,-18) };
        ExecuteEvents.Execute(scroll.gameObject,pointer,ExecuteEvents.scrollHandler);
        return JsonConvert.SerializeObject(new { before=value, after=scroll.verticalNormalizedPosition });
    }

    public static string Progress()
    {
        var tasks = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().QuerySystem<TaskSystem>();
        var published = new List<TaskProgressReported>();
        var token = tasks.Subscribe<TaskProgressReported>(item => {
            if (item.condition == Kind.TaxTime || item.condition == Kind.AssembleRandomBossTimes ||
                item.condition == Kind.CumulativeExpeditionRefreshTimes || item.condition == Kind.AssembleAreaQualityRandomBoss)
                published.Add(item);
        });
        try
        {
            XPluginUtility.FireEvent(new HomeVillageChanged());
        }
        finally
        {
            tasks.Unsubscribe<TaskProgressReported>(token);
        }
        var matches = Config.Excel.taskConfig.Values.Where(t => t.ID >= 60000 && t.ID < 70000 &&
            (t.TaskConditionType == Kind.TaxTime || t.TaskConditionType == Kind.AssembleRandomBossTimes ||
             t.TaskConditionType == Kind.CumulativeExpeditionRefreshTimes || t.TaskConditionType == Kind.AssembleAreaQualityRandomBoss))
            .Select(t => {
                var task = new TaskEntity(t);
                foreach (var item in published)
                    task.Apply(item);
                return new { id=t.ID, task.progress, t.FinishValue };
            }).ToArray();
        return JsonConvert.SerializeObject(new { published, matches });
    }

    public static string Missing()
    {
        string expected = CommonText.Get(Config.Excel.TEXT_EXPLORE_CONSUMER_UNAVAILABLE);
        return JsonConvert.SerializeObject(new { expected, visible = UnityEngine.Object.FindObjectsOfType<Text>()
            .Any(t => !string.IsNullOrEmpty(expected) && t.text == expected) });
    }

    public static string Economy()
    {
        var village = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village;
        var snapshot = village.Snapshot();
        var prior = snapshot.tax.entries.Values.First(e => e.submitted && e.tax > 0);
        long boundary = new DateTime(2026,12,14,16,0,0,DateTimeKind.Utc).Ticks;
        var oldDay = TaxEntity.ReportDay(boundary-1);
        var newDay = TaxEntity.ReportDay(boundary);
        var entries = new[] {
            new HomeHeroTaxSave { tax=9, submitted=true, submittedUtcTicks=boundary-1 },
            new HomeHeroTaxSave { tax=4, submitted=true, submittedUtcTicks=boundary },
            new HomeHeroTaxSave { tax=6, submitted=false, submittedUtcTicks=0 },
            new HomeHeroTaxSave { tax=42, submitted=true, submittedUtcTicks=0 }
        };
        var balance = snapshot.tax.balance;
        var repeat = village.SubmitHeroTax(prior.heroId, prior.receiptId);
        var collection = snapshot.tax.collectionReceipts.First();
        bool duplicate = village.ReceiveTax(collection.Key,collection.Value);
        var before = village.Snapshot();
        bool empty = village.ClaimRandomEvent("declared-empty");
        bool emptyRepeat = village.ClaimRandomEvent("declared-empty");
        var after = village.Snapshot();
        return JsonConvert.SerializeObject(new { oldDay, newDay, earlier=TaxEntity.DailyTax(entries,oldDay),
            later=TaxEntity.DailyTax(entries,newDay), balance, retained=after.tax.balance,
            repeat,duplicate,empty,emptyRepeat,unchanged=before.items.OrderBy(x=>x.Key).SequenceEqual(after.items.OrderBy(x=>x.Key)) });
    }
}
