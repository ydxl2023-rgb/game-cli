using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Config;

/// <summary>External observer. All positive combat checks run on detached objects without a live unlock.</summary>
public static class ArenaObservation
{
    /// <summary>Apply optional preview insets to the live arena and read back its rendered controls.</summary>
    public static string Presentation(bool inset)
    {
        var arena = UnityEngine.Object.FindObjectsOfType<UIArena>().Single();
        var safe = arena.GetComponentInChildren<ViewportSafeArea>();
        if (inset)
        {
            safe.Apply(new Rect(0, 64f / Screen.height, 1, 1 - 160f / Screen.height));
            Canvas.ForceUpdateCanvases();
        }

        var rect = (RectTransform)safe.transform;
        object Field(string name) => typeof(UIArena).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(arena);
        string[] Art(string name) => ((Image[])Field(name)).Select(image => image.sprite.name).ToArray();

        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        object Bounds(RectTransform node)
        {
            var corners = new Vector3[4];
            node.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);

            return new { node.name, parent = node.parent.name, left = min.x, right = max.x, bottom = min.y, top = max.y };
        }

        object[] Active(string name) => ((RectTransform[])Field(name))
            .Where(node => node.gameObject.activeInHierarchy).Select(Bounds).ToArray();

        return JsonConvert.SerializeObject(new {
            backdrops = Active("backdrops"), headers = Active("headers"), footers = Active("footers"),
            masks = arena.GetComponentsInChildren<RectMask2D>().Select(mask => Bounds((RectTransform)mask.transform)),
            rows = arena.GetComponentsInChildren<UIArenaRank>().Where(row => row.vm)
                .Select(row => new { row.vm.Position, row.vm.Player, bounds = Bounds((RectTransform)row.transform) }),
            Screen.width, Screen.height, bottom = rect.anchorMin.y * Screen.height,
            top = (1 - rect.anchorMax.y) * Screen.height,
            backgrounds = ((GameObject[])Field("statBackgrounds")).Select(node => node.activeInHierarchy),
            badges = Art("statBadges"), fills = Art("totalBars"),
            notice = ((ArenaNotice)Field("notice")).gameObject.activeInHierarchy
        });
    }

    /// <summary>Read the actual imported objects without creating a player, opening a widget or changing assets.</summary>
    public static string Native()
    {
        var fields = new Dictionary<string, int>();
        var errors = new List<string>();
        var paths = new[] { "UIArena", "UIArenaRecord", "UIArenaHero", "UIArenaRank", "ArenaBattleScene" }
            .Select(n => "Assets/Data/Widgets/Arena/" + n + ".prefab").ToArray();
        foreach (var path in paths)
        {
            var root = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(root, path);
            foreach (var item in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!item)
                {
                    errors.Add(path + " script");
                    continue;
                }
                if (!(item is UIArena || item is UIArenaHero || item is ArenaBattlePlayback || item is ArenaNotice))
                    continue;
                foreach (var field in item.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
                {
                    if (!field.IsDefined(typeof(SerializeField)))
                        continue;
                    var name = item.GetType().Name + "." + field.Name;
                    var value = field.GetValue(item);
                    var values = value as Array ?? new object[] { value };
                    fields[name] = values.Length;
                    for (int i = 0; i < values.Length; i++)
                        if (values.GetValue(i) == null || (values.GetValue(i) is UnityEngine.Object obj && !obj))
                            errors.Add(name + "[" + i + "]");
                }
            }
        }
        var materials = UnityEditor.AssetDatabase.GetDependencies(paths, true)
            .Where(p => p.EndsWith(".mat")).Select(p => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(p)).ToArray();
        var shaders = new HashSet<string>();
        foreach (var mat in materials)
            if (!mat || !mat.shader || !mat.shader.isSupported || mat.shader.name.Contains("ErrorShader"))
                errors.Add(mat ? mat.name : "null material");
            else
                shaders.Add(mat.shader.name);
        return JsonConvert.SerializeObject(new { fields, errors, shaders, count = materials.Length, paths });
    }

    /// <summary>Captures the actual current gate and native display.</summary>
    public static string Gate()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var rule = Excel.arenaSettingConfig[1];
        var entries = UnityEngine.Object.FindObjectsOfType<UIHomeEntry>();
        var entry = entries.Single(e => e.vm.entryId == 404);
        var rect = (RectTransform)entry.transform;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var bounds = corners.Select(v => RectTransformUtility.WorldToScreenPoint(camera, v))
            .Select(v => new { v.x, v.y });
        var feedback = UnityEngine.Object.FindObjectsOfType<Text>().Any(t => t.text == CommonText.Get(Excel.TEXT_ARENA_LOCK));

        return JsonConvert.SerializeObject(new {
            frame = Time.frameCount, stamp = DateTime.UtcNow.Ticks, Screen.width, Screen.height, bounds, feedback,
            tasks.chapterId, village.arenaUnlocked, receipt = village.HasTaskReceipt(rule.UnlockTaskID),
            claimed = tasks.IsClaimed(rule.UnlockTaskID), tickets = village.Count(rule.TicketItemID),
            tokens = village.Count(rule.TokenItemID), open = UISystem.GetSingleton().TryGetWidget<UIArena>(out _),
            route = home.RequestEntry(404, out var route).ToString(), destination = route.ToString()
        });
    }

    /// <summary>Invokes the product's internal candidate functions without installing any test state.</summary>
    private static object Candidate(object target, string name, params object[] args)
    {
        return target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    }

    /// <summary>Stops a failed isolated check before its result can be counted as a pass.</summary>
    private static void Require(bool ok, string reason)
    {
        if (!ok)
            throw new InvalidOperationException(reason);
    }

    /// <summary>Runs original battles with real current owners, exercising only local in-memory candidates.</summary>
    public static string Rules()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var rule = Excel.arenaSettingConfig[1];
        var ids = village.heroes.GetHeroIds().Where(HeroResources.BattleReady).Take(rule.TeamSize).ToArray();
        Require(ids.Length == rule.TeamSize && !village.arenaUnlocked, "natural roster or lock");
        var original = JsonConvert.SerializeObject(village.Snapshot());
        Require(village.ReadArena() == null && !village.BuyArenaTicket(0) && !village.RefreshArena(0)
            && !village.ExchangeArena(0, Excel.arenaShopConfig.Keys.First(), 1)
            && !village.SetArenaDefense(0, ids) && !village.ChallengeArena(0, 1, ids, out _), "lock");
        var smith = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var equipped = ids.Select(id => smith.CaptureAttributes(village, id)).ToArray();
        var saved = new HomeVillageSave();
        var data = new ArenaSave { points = rule.InitialPoints, day = 6 };
        saved.arena = data;
        Candidate(data, "Match");
        Require(data.opponents.Length == 5 && data.opponents.Distinct().Count() == 5
            && data.opponents.All(uid => uid > int.MaxValue) && !data.Ranking().Contains(0L), "identity");
        var scopes = data.opponents.Select(uid => Excel.arenaRobotConfig[ArenaSave.RobotId(uid)].Scope).ToArray();
        Require(scopes.Count(x => x > data.points) == 2 && scopes.Count(x => x < data.points) == 3, "match");
        Require(scopes.Last() < scopes[3], "easier last opponent");
        var old = data.opponents;
        Candidate(data, "Match");
        Require(!old.Intersect(data.opponents).Any(), "refresh");
        var summaries = new List<object>();
        var relative = new TaskEntity(Excel.taskConfig[64226]);
        var active = new List<TaskEntity>();
        for (int i = 1; i <= 7; i++)
        {
            if (i == 5)
                active.Add(relative);
            long uid = data.opponents[i % data.opponents.Length];
            int guard = ArenaSave.RobotId(uid);
            var team = ids.Take(i % 2 == 0 ? ids.Length : 1).ToArray();
            var report = FightResolver.ResolveArena("arena:" + i, team.Select(village.heroes.Find).ToArray(),
                equipped.Take(team.Length).ToArray(), guard);
            Require(report != null && report.formation.Single().encounters.Single().rounds.Any(), "resolution");
            var record = new ArenaRecord { id = i, uid = uid, report = report };
            var revision = data.revision;
            bool Submit() => (bool)Candidate(saved, "SettleArena", revision, record, team, active);
            Require(!Submit(), "empty balance");
            saved.items[rule.TicketItemID] = 1;
            Require(Submit() && !Submit() && data.pending == i && data.participation == i, "receipt");
            Require(data.points == record.pointsBefore + (report.won ? 30 : -2)
                && data.Ranking().TakeWhile(key => key != 0).Count() + 1 == data.rank, "placement");
            Require(record.rewards[70042] == (report.won ? 30 : 20) && record.rewards[190003] == (report.won ? 6 : 4)
                && saved.items[rule.TicketItemID] == 0, "economy");
            var restored = JsonConvert.DeserializeObject<ArenaSave>(JsonConvert.SerializeObject(data));
            var replay = restored.records[0].report.CapturePlayback();
            Require(replay.attemptId == report.attemptId && data.pending == restored.pending, "replay");
            summaries.Add(new { i, guard, owners = team.Length, report.won, data.rank, data.points,
                record.history, record.rewards, rounds = replay.formation.Single().encounters.Single().rounds.Count });
            data.pending = 0;
        }

        Require(data.activeCounts[relative.configuration.ID] == 3 && data.participation == 7, "activation");
        var before = data.revision;
        Require((bool)Candidate(saved, "AdvanceArena", 21L) && !(bool)Candidate(saved, "AdvanceArena", 21L)
            && !(bool)Candidate(saved, "AdvanceArena", 20L) && saved.items[rule.TicketItemID] == rule.Limit
            && data.periods.Count == 2 && data.revision == before + 1, "calendar");
        Require(original == JsonConvert.SerializeObject(village.Snapshot()), "live village modified");

        return JsonConvert.SerializeObject(new { scopes, summaries, data.activeCounts, data.periods, data.participation });
    }
}
