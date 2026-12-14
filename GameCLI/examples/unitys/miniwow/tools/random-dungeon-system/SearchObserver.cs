using System;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using Kind = Config.ETaskConditionType;

/// <summary>MW-072 read-only search observations and detached time fixtures.</summary>
public static class SearchObserver
{
    /// <summary>Uses detached task instances only. No task registration, reward, receipt or live event dispatch.</summary>
    public static string TaskCases()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var rows = Config.Excel.taskConfig.Values.Where(t => t.ID >= 60000 && t.ID < 70000 &&
            (t.TaskConditionType == Kind.AssembleRandomBossTimes || t.TaskConditionType == Kind.TaxTime ||
             t.TaskConditionType == Kind.AssembleAreaQualityRandomBoss ||
             t.TaskConditionType == Kind.CumulativeExpeditionRefreshTimes));
        var results = rows.OrderBy(t => t.ID).Select(t =>
        {
            var task = new TaskEntity(t);
            bool grouped = t.TaskConditionType == Kind.AssembleAreaQualityRandomBoss;
            var positive = new TaskProgressReported { condition = t.TaskConditionType };
            int definition = 0;
            if (grouped)
            {
                var source = Config.Excel.exploreRandomEventConfig.Values.First(x =>
                    x.AreaID == t.Param1 && x.Quality == t.Param2);
                definition = source.ID;
                var fixtures = Enumerable.Range(0, t.FinishValue).Select(i => new ExploreRandomEventSave
                {
                    eventId = "detached-" + t.ID + "-" + i, defId = source.ID,
                    areaId = source.AreaID, victories = 1, status = ExploreRandomEventStatus.Reward
                });
                var group = fixtures.GroupBy(e => new
                {
                    e.areaId, Config.Excel.exploreRandomEventConfig[e.defId].Quality
                }).Single();
                positive.param1 = group.Key.areaId;
                positive.param2 = group.Key.Quality;
                positive.value = group.Sum(e => e.victories);
            }
            else if (t.TaskConditionType == Kind.TaxTime)
                positive.value = home.village.taxCollectionCount;
            else if (t.TaskConditionType == Kind.CumulativeExpeditionRefreshTimes)
                positive.value = saved.explore.search.purchases.Count;
            else
                positive.value = saved.explore.randomEvents.Values.Sum(e => e.victories);

            bool wrongKind = task.Apply(new TaskProgressReported
            {
                condition = Kind.AssembleTargetFixBossTimes, value = t.FinishValue,
                param1 = positive.param1, param2 = positive.param2
            });
            bool wrongTask = task.Apply(new TaskProgressReported
            {
                taskId = t.ID + 1, condition = positive.condition, value = t.FinishValue,
                param1 = positive.param1, param2 = positive.param2
            });
            bool wrongArea = grouped && task.Apply(new TaskProgressReported
            {
                condition = positive.condition, value = t.FinishValue,
                param1 = saved.explore.currentAreaId, param2 = positive.param2
            });
            bool wrongQuality = grouped && task.Apply(new TaskProgressReported
            {
                condition = positive.condition, value = t.FinishValue,
                param1 = positive.param1, param2 = (positive.param2 + 1) % 5
            });
            bool zero = task.Apply(new TaskProgressReported
            {
                condition = positive.condition, value = 0, param1 = positive.param1, param2 = positive.param2
            });
            long before = task.progress;
            long partialProgress = 0;
            bool partialReplay = false;
            if (t.FinishValue > 1)
            {
                var first = new TaskProgressReported
                {
                    condition = positive.condition, value = 1, param1 = positive.param1, param2 = positive.param2
                };
                task.Apply(first);
                partialReplay = task.Apply(first);
                partialProgress = task.progress;
            }
            bool applied = task.Apply(positive);
            bool repeated = task.Apply(positive);

            return new { id = t.ID, sourceType = t.SourceConditionType, target = t.FinishValue,
                declaredAreaWins = grouped, definition, positive.param1, positive.param2, positive.value,
                wrongKind, wrongTask, wrongArea, wrongQuality, zero, before, partialProgress, partialReplay,
                applied, repeated, task.progress, status = task.status.ToString() };
        }).ToArray();

        return JsonConvert.SerializeObject(results);
    }

    public static string Insets(bool enabled)
    {
        var area = enabled ? new Rect(0, 64f / Screen.height, 1, 1 - 160f / Screen.height) : new Rect(0, 0, 1, 1);
        var layouts = UnityEngine.Object.FindObjectsOfType<SafeAreaLayout>();
        var views = UnityEngine.Object.FindObjectsOfType<ViewportSafeArea>();
        foreach (var layout in layouts)
            layout.Apply(area);
        foreach (var view in views)
        {
            var rect = (RectTransform)view.transform;
            rect.anchorMin = area.min;
            rect.anchorMax = area.max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        Canvas.ForceUpdateCanvases();

        return JsonConvert.SerializeObject(new { enabled, layouts = layouts.Length, views = views.Length,
            bounds = new[] { area.x, area.y, area.width, area.height } });
    }

    public static string Inspect()
    {
        var widget = UnityEngine.Object.FindObjectOfType<UIBattleEntry>();
        if (!widget)
            return "null";

        var modal = widget.transform.Find("BattleSearchPage");
        var map = modal.Find("Source/SmallMap");
        var controls = widget.GetComponentsInChildren<Button>()
            .Where(b => b.name == "MapMotion_SearchBtn" || b.name == "SearchBtn" || b.name == "CloseBtn")
            .Select(b => Bounds((RectTransform)b.transform)).ToArray();
        var markers = map.Cast<Transform>().Where(t => t.name.StartsWith("RandomBattleCom") && t.gameObject.activeSelf)
            .Select(t => new { name = t.name, x = ((RectTransform)t).anchoredPosition.x,
                y = ((RectTransform)t).anchoredPosition.y, icon = t.Find("Icon").GetComponent<Image>().sprite.name,
                quality = t.Find("n0").GetComponent<Image>().sprite.name }).ToArray();
        var labels = modal.GetComponentsInChildren<Text>().ToDictionary(t => t.name, t => t.text);

        return JsonConvert.SerializeObject(new { width = Screen.width, height = Screen.height, ticks = DateTime.UtcNow.Ticks,
            area = widget.DisplayedArea(), open = modal.gameObject.activeSelf, controls, markers, labels,
            background = map.Find("Background").GetComponent<Image>().sprite?.name });
    }

    private static object Bounds(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var points = corners.Select(p => RectTransformUtility.WorldToScreenPoint(camera, p)).ToArray();

        return new { name = rect.name, left = points.Min(p => p.x), right = points.Max(p => p.x),
            bottom = points.Min(p => p.y), top = points.Max(p => p.y) };
    }

    public static string Boundaries()
    {
        var rules = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var events = saved.explore;
        long now = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc).Ticks - 1;
        events.search = null;
        events.randomEvents.Clear();
        events.currentAreaId = 1;
        events.unlockedAreas.Add(2);
        saved.items[83009] = 3;
        rules.AdvanceEvents(saved, now);
        var first = rules.SearchEvents(saved, 1, "declared", now);
        var original = events.randomEvents.Values.ToArray();
        var repeat = rules.SearchEvents(saved, 1, "declared", now);
        bool unchanged = events.randomEvents.Keys.SequenceEqual(original.Select(x => x.eventId));
        var wrong = rules.SearchEvents(saved, 2, "wrong", now);
        original[0].expiresTicks = 0;
        original[1].status = ExploreRandomEventStatus.Assembled;
        original[2].status = ExploreRandomEventStatus.Reward;
        var busy = rules.SearchEvents(saved, 1, "busy", now);
        long deadline = events.search.nextRefreshTicks;
        bool early = rules.NeedsEventUpdate(saved, now);
        bool due = rules.NeedsEventUpdate(saved, now + 1);
        long later = now + 1 + 10 * TimeSpan.TicksPerDay;
        rules.AdvanceEvents(saved, later);
        bool protectedAll = original.All(x => events.randomEvents.ContainsKey(x.eventId));
        original[1].status = ExploreRandomEventStatus.Reward;
        var full = rules.SearchEvents(saved, 1, "full", later);
        var area2 = events.randomEvents.Values.Where(x => x.areaId == 2).ToArray();
        long day = new DateTime(2026, 12, 24, 16, 0, 0, DateTimeKind.Utc).Ticks;
        long[] hours = new long[] { 0, 8, 10, 12, 14, 16, 18, 20, 22 };
        var stages = hours.Select(h =>
        {
            long tick = day + h * TimeSpan.TicksPerHour;
            rules.AdvanceEvents(saved, tick);

            return new { hour = h, tick, actual = events.search.lastRefreshTicks, next = events.search.nextRefreshTicks };
        }).ToArray();

        return JsonConvert.SerializeObject(new { first = first.ToString(), repeat = repeat.ToString(), unchanged,
            wrong = wrong.ToString(), busy = busy.ToString(), full = full.ToString(), protectedAll,
            now, deadline, early, due, later, stages, balance = saved.items[83009], payments = events.search.purchases.Count,
            area2 = area2.Select(e => new { e.areaId, e.eventId, e.defId, e.expiresTicks, e.x, e.y }) });
    }
}
