using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Independent hero activation observations and explicitly detached rule transactions.</summary>
public static class HeroActivationReviewObserver
{
    /// <summary>Temporary isolated persistence key, never a live business key.</summary>
    private const string fixtureKey = "acceptance.heroactivation.fixture";

    /// <summary>Observes actual obtained-page clickable geometry after native layout and safe-area updates.</summary>
    /// <returns>Real topmost native button hit tests and screen bounds.</returns>
    public static string Geometry()
    {
        return JsonConvert.SerializeObject(UnityEngine.Object.FindObjectsOfType<UIHeroReward>().Select(page => new
        {
            width = Screen.width,
            height = Screen.height,
            buttons = page.GetComponentsInChildren<Button>().Select(button =>
            {
                var rect = (RectTransform)button.transform;
                var canvas = button.GetComponentInParent<Canvas>();
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
                var pointer = new PointerEventData(EventSystem.current) { position = center };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);

                return new
                {
                    button.name,
                    active = button.IsActive(),
                    interactable = button.IsInteractable(),
                    minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
                    maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) },
                    hitOwnsCenter = hits.Count > 0
                        && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject
                };
            })
        }));
    }

    /// <summary>Reads real ownership, pending receipts, tasks and native obtained-hero presentation.</summary>
    /// <returns>Detached actual values without changing gameplay.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var smith = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var saved = home.village.Snapshot();

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            save = saved,
            persisted = JObject.Parse(PlayerPrefs.GetString(StorageKey.For<HomeSystem, HomeEntity>(e => e.village))),
            owned = home.village.heroes.GetHeroIds(),
            initialStars = home.village.heroes.GetHeroIds().Select(id => new
            {
                id,
                star = home.village.heroes.Find(id).initialStar
            }),
            equippedHeroes = smith.CountEquippedHeroes(home.village),
            capacity = BattleDeploymentEntity.Capacity(saved),
            deployment = BattleDeploymentEntity.Capture(saved, home.village.heroes),
            tasks = tasks.GetTasks().Select(task => new
            {
                id = task.configuration.ID,
                status = task.status.ToString(),
                task.progress
            }),
            pages = UnityEngine.Object.FindObjectsOfType<UIHeroReward>().Select(page => new
            {
                instance = page.GetInstanceID(),
                texts = page.GetComponentsInChildren<Text>(true).Select(text => new
                {
                    text.name,
                    text.text,
                    active = text.isActiveAndEnabled
                }),
                images = page.GetComponentsInChildren<Image>(true).Select(image => new
                {
                    image.name,
                    active = image.isActiveAndEnabled,
                    source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
                }),
                skeletons = page.GetComponentsInChildren<SkeletonGraphic>(true).Select(skeleton => new
                {
                    skeleton.name,
                    active = skeleton.isActiveAndEnabled,
                    source = AssetDatabase.GetAssetPath(skeleton.skeletonDataAsset),
                    scale = new[] { skeleton.transform.localScale.x, skeleton.transform.localScale.y,
                        skeleton.transform.localScale.z },
                    shader = skeleton.material ? skeleton.material.shader.name : null
                })
            })
        });
    }

    /// <summary>Runs production TaskEntity.Claim and HomeVillage.Grant with two source activation parameters.</summary>
    /// <param name="source">Explicitly supplied retained typed checkpoint used only to build detached cases.</param>
    /// <returns>Actual transaction results and exact live/persistence isolation checks.</returns>
    public static string DetachedCases(string source)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string liveKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string liveBefore = PlayerPrefs.GetString(liveKey);
        string entityBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        if (PlayerPrefs.HasKey(fixtureKey))
            throw new InvalidOperationException("Preserve the unresolved activation fixture key.");

        var results = new List<object>();
        foreach (int heroId in new[] { 127, 138 })
        {
            foreach (string kind in new[] { "new", "new-with-extra-copy", "already-owned",
                "overflow-fragments", "overflow-later-item", "overflow-quest" })
                results.Add(RunCase(source, heroId, kind));
        }

        return JsonConvert.SerializeObject(new
        {
            declaration = "Detached rule fixtures only. Task60753 source definition is parameterized to30127 or30138; production TaskEntity.Claim/Grant/acknowledgement execute against a temporary key. No live task, inventory, owner or RNG is changed.",
            results,
            livePreferenceUnchanged = liveBefore == PlayerPrefs.GetString(liveKey),
            liveEntityUnchanged = entityBefore == JsonConvert.SerializeObject(home.village.Snapshot()),
            temporaryKeyAbsent = !PlayerPrefs.HasKey(fixtureKey)
        });
    }

    /// <summary>Recomputes one real gathered attempt twice without replacing its report or settling rewards.</summary>
    /// <returns>Same-attempt target-order equality and exact live-state isolation evidence.</returns>
    public static string RepeatCapturedResolution()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = (FightReport)typeof(FightRuntime).GetField("report",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(runtime);
        object inputs = typeof(FightReport).GetProperty("inputs",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(report);
        var party = report.formation.OrderBy(lane => lane.number).Select(lane => lane.GetMembers()).ToArray();
        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string reportBefore = JsonConvert.SerializeObject(report);
        Type resolver = typeof(FightReport).Assembly.GetType("FightResolver");
        var method = resolver.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).Single(candidate =>
            candidate.Name == "Resolve" && candidate.GetParameters().Length == 4);
        var first = (FightReport)method.Invoke(null, new object[] { report.stageId, party, inputs, report.attemptId });
        var second = (FightReport)method.Invoke(null, new object[] { report.stageId, party, inputs, report.attemptId });

        return JsonConvert.SerializeObject(new
        {
            declaration = "Production resolution of the actual captured party/inputs/attempt twice; does not replace the runtime report or submit a result. No caller-selected seed or live state change.",
            first,
            second,
            sameAttempt = first.attemptId == report.attemptId && second.attemptId == report.attemptId,
            exactReportEquality = JsonConvert.SerializeObject(first) == JsonConvert.SerializeObject(second),
            runtimeReportUnchanged = reportBefore == JsonConvert.SerializeObject(report),
            liveEntityUnchanged = liveBefore == JsonConvert.SerializeObject(home.village.Snapshot())
        });
    }

    /// <summary>Exercises distinct random subsets on a detached five-enemy calculation parameter fixture.</summary>
    /// <param name="targetCount">Declared generic selection maximum, one or three.</param>
    /// <returns>Two actual resolutions of cloned inputs with no runtime/report/asset/save changes.</returns>
    public static string DetachedFiveEnemyTargets(int targetCount)
    {
        if (targetCount != 1 && targetCount != 3)
            throw new InvalidOperationException("Use the declared representative target counts1 or3.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = (FightReport)typeof(FightRuntime).GetField("report",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(runtime);
        object original = typeof(FightReport).GetProperty("inputs",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(report);
        object inputs = original.GetType().GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(original, null);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var models = ((IReadOnlyDictionary<int, Config.FightModel>)inputs.GetType().GetProperty("models", flags)
            .GetValue(inputs)).ToDictionary(pair => pair.Key, pair => pair.Value);
        var waves = (Config.FightWave[])inputs.GetType().GetProperty("waves", flags).GetValue(inputs);
        int enemyId = waves[0].Monsters[0];
        var enemy = JObject.FromObject(models[enemyId]);
        enemy["EnemyHealth"] = 576000;
        enemy["EnemyAttack"] = 1;
        enemy["EnemyArmor"] = 0;
        enemy["SkillPlayID"] = 0;
        enemy["SkillRounds"] = 0;
        models[enemyId] = enemy.ToObject<Config.FightModel>();
        var hero = JObject.FromObject(models[138]);
        hero["SkillTargetCount"] = targetCount;
        hero["SkillRandomTargets"] = true;
        models[138] = hero.ToObject<Config.FightModel>();
        inputs.GetType().GetProperty("models", flags).SetValue(inputs, models);
        var wave = JObject.FromObject(waves[0]);
        foreach (string field in new[] { "Monsters", "MiddleMonsters", "LowerMonsters" })
            wave[field] = new JArray(Enumerable.Repeat(enemyId, 5));
        wave["Health"] = new JArray(Enumerable.Repeat(100000, 5));
        inputs.GetType().GetProperty("waves", flags).SetValue(inputs, new[] { wave.ToObject<Config.FightWave>() });
        var rule = JObject.FromObject(inputs.GetType().GetProperty("rule", flags).GetValue(inputs));
        rule["MaxRounds"] = 1;
        inputs.GetType().GetProperty("rule", flags).SetValue(inputs, rule.ToObject<Config.FightRule>());
        var party = report.formation.OrderBy(lane => lane.number).Select(lane => lane.GetMembers()).ToArray();
        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string reportBefore = JsonConvert.SerializeObject(report);
        Type resolver = typeof(FightReport).Assembly.GetType("FightResolver");
        var method = resolver.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).Single(candidate =>
            candidate.Name == "Resolve" && candidate.GetParameters().Length == 4);
        var first = (FightReport)method.Invoke(null, new object[] { report.stageId, party, inputs, report.attemptId });
        var second = (FightReport)method.Invoke(null, new object[] { report.stageId, party, inputs, report.attemptId });

        return JsonConvert.SerializeObject(new
        {
            declaration = "Detached generic selection fixture only: one source enemy model repeated5, detached HP100000/attack1/armor0/no skill, MaxRounds1, hero138 target maximum parameter1 or3. Original live configuration, wave arrays, report, RNG and save remain unchanged; not natural battle or original138 target1 behavior.",
            targetCount,
            first,
            second,
            sameAttempt = first.attemptId == report.attemptId && second.attemptId == report.attemptId,
            exactReportEquality = JsonConvert.SerializeObject(first) == JsonConvert.SerializeObject(second),
            runtimeReportUnchanged = reportBefore == JsonConvert.SerializeObject(report),
            liveEntityUnchanged = liveBefore == JsonConvert.SerializeObject(home.village.Snapshot())
        });
    }

    /// <summary>Executes one isolated activation grant and cleans every child entity and temporary preference.</summary>
    /// <param name="source">Retained typed source checkpoint.</param>
    /// <param name="heroId">Original supported activation parameter.</param>
    /// <param name="kind">Explicit boundary mutation.</param>
    /// <returns>Full before/after snapshots and exact result data.</returns>
    private static object RunCase(string source, int heroId, string kind)
    {
        var typed = JObject.Parse(File.ReadAllText(source));
        var old = JObject.Parse((string)typed["home.homeentity.village"]);
        ((JObject)old["recruit"]).Remove("pendingRewards");
        var fixture = old.ToObject<HomeVillageSave>();
        bool oldPendingDefaultEmpty = fixture.recruit.pendingRewards != null
            && fixture.recruit.pendingRewards.Count == 0;
        var result = Config.Excel.recruitResultConfig[heroId];
        fixture.recruit.heroes.Remove(heroId);
        fixture.heroGoldById.Remove(heroId);
        bool existing = kind == "already-owned" || kind == "overflow-fragments";
        if (existing)
            fixture.recruit.heroes.Add(heroId);

        var definitionData = JObject.FromObject(Config.Excel.taskConfig[60753]);
        definitionData["Rewards"] = new JArray(
            new JObject { ["Id"] = 70001, ["Num"] = 10 },
            new JObject { ["Id"] = result.AutoUseItemID, ["Num"] = kind == "new-with-extra-copy" ? 2 : 1 });
        if (kind == "overflow-fragments")
            fixture.items[result.ChipID] = long.MaxValue;
        if (kind == "overflow-later-item")
            definitionData["Rewards"] = new JArray(
                new JObject { ["Id"] = result.AutoUseItemID, ["Num"] = 1 },
                new JObject { ["Id"] = 70001, ["Num"] = long.MaxValue });
        if (kind == "overflow-quest")
        {
            fixture.questValue = long.MaxValue;
            definitionData["QuestValue"] = 1;
        }
        fixture.receipts.Remove(60753);
        var definition = definitionData.ToObject<Config.Task>();
        var task = new TaskEntity(definition);
        task.Restore(definition.FinishValue, TaskStatus.Completed);
        HomeVillageEntity village = null;
        try
        {
            string liveKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
            string liveBefore = PlayerPrefs.GetString(liveKey);
            village = new HomeVillageEntity(0);
            if (liveBefore != PlayerPrefs.GetString(liveKey))
                throw new InvalidOperationException("Detached construction changed live preferences.");
            village.heroes.Destroy();
            village.buildings.Destroy();
            Set(village, "storageKey", fixtureKey);
            Set(village, "state", fixture);
            Set(village, "<heroes>k__BackingField", new HeroCollectionEntity(fixture));
            Set(village, "<buildings>k__BackingField", new BuildingEntity(fixture.buildings));
            var before = village.Snapshot();
            string beforeText = JsonConvert.SerializeObject(before);
            string error = null;
            TaskClaimResult? claim = null;
            try
            {
                claim = task.Claim(village);
            }
            catch (OverflowException exception)
            {
                error = exception.GetType().Name;
            }
            var after = village.Snapshot();
            string afterText = JsonConvert.SerializeObject(after);
            string persistedText = PlayerPrefs.HasKey(fixtureKey) ? PlayerPrefs.GetString(fixtureKey) : null;
            bool directDuplicate = error == null && village.Grant(definition);
            string duplicateText = JsonConvert.SerializeObject(village.Snapshot());
            TaskClaimResult? duplicateClaim = error == null ? task.Claim(village) : (TaskClaimResult?)null;
            bool wrongAck = village.AcknowledgeHeroReward(60753, -1);
            bool ack = error == null && village.AcknowledgeHeroReward(60753, result.AutoUseItemID);
            bool repeatedAck = error == null && village.AcknowledgeHeroReward(60753, result.AutoUseItemID);

            return new
            {
                heroId,
                itemId = result.AutoUseItemID,
                kind,
                oldPendingDefaultEmpty,
                definition = definitionData,
                before,
                after,
                error,
                claim = claim?.ToString(),
                taskStatus = task.status.ToString(),
                exactNoCommitOnError = error == null || beforeText == afterText && persistedText == null,
                persistedEquals = error != null || persistedText == afterText,
                beforeText,
                afterText,
                persistedText,
                directDuplicate,
                duplicateUnchanged = afterText == duplicateText,
                duplicateClaim = duplicateClaim?.ToString(),
                wrongAck,
                ack,
                repeatedAck,
                final = village.Snapshot()
            };
        }
        finally
        {
            village?.Destroy();
            task.Destroy();
            PlayerPrefs.DeleteKey(fixtureKey);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Assigns only private fields of the explicitly detached acceptance aggregate.</summary>
    /// <param name="owner">Detached aggregate.</param>
    /// <param name="name">Existing private storage/state/projection field.</param>
    /// <param name="value">Declared isolated value.</param>
    private static void Set(object owner, string name, object value)
    {
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
    }
}
