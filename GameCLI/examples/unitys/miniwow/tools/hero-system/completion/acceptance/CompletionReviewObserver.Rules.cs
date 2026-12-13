using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Production rules on explicit detached inputs; never commits a live village.</summary>
public static partial class CompletionReviewObserver
{
    /// <summary>One isolated attempt identity retained across failed tool calls instead of retrying random outcomes.</summary>
    private static string isolatedAttempt;

    /// <summary>Retains the first generated identity for each declared party without selecting a favorable outcome.</summary>
    private static readonly System.Collections.Generic.Dictionary<string, string> isolatedAttempts
        = new System.Collections.Generic.Dictionary<string, string>();


    /// <summary>Reads gate decisions and actual attributes for a declared fixture identity.</summary>
    /// <param name="path">Declared detached fixture.</param>
    /// <param name="heroId">Owned or unavailable identity.</param>
    /// <returns>Eligibility and resources independently, without granting anything.</returns>
    public static string Resources(string path, int heroId)
    {
        var saved = ReadInput(path);
        var roster = new HeroCollectionEntity(saved);
        var hero = new HeroEntity(saved, heroId);
        try
        {
            return JsonConvert.SerializeObject(new
            {
                heroId,
                owned = roster.Contains(heroId),
                eligible = BattleDeploymentEntity.IsEligible(saved, roster.Find(heroId)),
                battle = HeroResources.BattleReady(heroId),
                world = HeroResources.WorldReady(heroId),
                resources = BattleDeploymentEntity.HasResources(heroId),
                attributes = Attributes(saved, heroId),
                hero.health,
                hero.maxHealth,
                hero.level,
                hero.star,
                detached = true
            });
        }
        finally
        {
            hero.Destroy();
            roster.Destroy();
        }
    }

    /// <summary>Exercises detached growth re-evaluation, source building gates or new service requests.</summary>
    /// <param name="path">Explicit fixture.</param>
    /// <param name="operation">Advance, Building, Hospital or Inn.</param>
    /// <param name="heroId">Actual fixture owner.</param>
    /// <param name="argument">Detached row JSON for Building; empty otherwise.</param>
    /// <returns>Before, after, accepted result and unchanged live village.</returns>
    public static string GrowthOperation(string path, string operation, int heroId, string argument)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            throw new InvalidOperationException("Home is unavailable.");

        string live = JsonConvert.SerializeObject(home.village.Snapshot());
        var input = ReadInput(path);
        string before = JsonConvert.SerializeObject(input);
        bool accepted;
        if (operation == "Advance")
        {
            var method = typeof(HeroEntity).GetMethod("AdvanceEarnedExperience",
                BindingFlags.NonPublic | BindingFlags.Static);
            accepted = (bool)method.Invoke(null, new object[] { input });
        }
        else if (operation == "Building")
            accepted = HeroEntity.MeetsLevelBuilding(input, JsonConvert.DeserializeObject<Config.HeroLevel>(argument));
        else if (operation == "Hospital")
        {
            var method = typeof(HospitalEntity).GetMethod("Request", BindingFlags.NonPublic | BindingFlags.Static);
            accepted = (bool)method.Invoke(null, new object[] { input, heroId, false });
        }
        else if (operation == "Inn")
        {
            var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
            if (!inn)
                throw new InvalidOperationException("Inn is unavailable.");

            var method = typeof(InnEntity).GetMethod("Request", BindingFlags.NonPublic | BindingFlags.Instance);
            accepted = (bool)method.Invoke(inn, new object[] { input, heroId });
        }
        else
            throw new InvalidOperationException(operation);

        return JsonConvert.SerializeObject(new
        {
            accepted,
            before = JObject.Parse(before),
            after = input,
            liveUnchanged = live == JsonConvert.SerializeObject(home.village.Snapshot()),
            detached = true
        });
    }

    /// <summary>Creates a real production hunting response on one detached input.</summary>
    /// <param name="path">Explicit fixture.</param>
    /// <param name="heroId">Actual fixture owner.</param>
    /// <param name="eventId">Actual authored monster event.</param>
    /// <param name="receipt">One fixed declared event identity, never retried for a better outcome.</param>
    /// <returns>Frozen hunting input and output; no reward is emitted.</returns>
    public static string Hunting(string path, int heroId, int eventId, string receipt)
    {
        var method = typeof(FightResolver).GetMethod("ResolveHunting", BindingFlags.NonPublic | BindingFlags.Static);
        var result = method.Invoke(null,
            new object[] { ReadInput(path), heroId, Config.Excel.exploreDispatchEventConfig[eventId], receipt });

        return JsonConvert.SerializeObject(result);
    }

    /// <summary>Settles a due detached event using its real production boundary, not a positive live arrival.</summary>
    /// <param name="path">Explicit frozen dispatch fixture.</param>
    /// <param name="now">Isolated UTC ticks.</param>
    /// <returns>Actual production decisions and unchanged live aggregate.</returns>
    public static string DispatchOperation(string path, long now)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            throw new InvalidOperationException("Home is unavailable.");

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (!explore)
            throw new InvalidOperationException("Explore is unavailable.");

        var input = ReadInput(path);
        string before = JsonConvert.SerializeObject(input);
        string live = JsonConvert.SerializeObject(home.village.Snapshot());
        bool accepted = explore.AdvanceDispatches(input, false, now);

        return JsonConvert.SerializeObject(new
        {
            accepted,
            before = JObject.Parse(before),
            after = input,
            detached = true,
            liveUnchanged = live == JsonConvert.SerializeObject(home.village.Snapshot())
        });
    }

    /// <summary>Replays an archived report without consulting current participant growth.</summary>
    /// <param name="path">Declared report or village fixture.</param>
    /// <returns>Serialized and playback captures from the existing compatibility path.</returns>
    public static string Archive(string path)
    {
        var raw = JObject.Parse(System.IO.File.ReadAllText(path));
        var report = raw["formation"] != null ? raw.ToObject<FightReport>() : ReadInput(path).lastFight;

        return JsonConvert.SerializeObject(new { captured = report.Capture(), playback = report.CapturePlayback() });
    }

    /// <summary>Calculates a declared party through the actual public resolver on current frozen inputs.</summary>
    /// <param name="path">Explicit ownership/growth boundary fixture.</param>
    /// <param name="stage">Actual stage.</param>
    /// <param name="ids">JSON lane arrays, without duplicate owned identities.</param>
    /// <returns>Detached real report and actual original attribute inputs.</returns>
    public static string Combat(string path, int stage, string ids)
    {
        var saved = ReadInput(path);
        var identities = JsonConvert.DeserializeObject<int[][]>(ids);
        var party = identities.Select(lane => lane.Select(id => new HeroEntity(saved, id)).ToArray()).ToArray();
        try
        {
            var inputs = identities.SelectMany(lane => lane).Select(id => Attributes(saved, id)).ToArray();
            var report = FightResolver.Resolve(stage, party, inputs);

            return JsonConvert.SerializeObject(new { report = report.Capture(), attributes = inputs, detached = true });
        }
        finally
        {
            foreach (var hero in party.SelectMany(lane => lane))
                hero.Destroy();
        }
    }

    /// <summary>Produces a declared six-round playback fixture with real original model/skill identities.</summary>
    /// <param name="path">Explicit isolated ownership and stars, not natural acquisition.</param>
    /// <param name="ids">Three exact original hero lane arrays.</param>
    /// <returns>Actual solver output with all scalar fixture differences recorded.</returns>
    public static string MechanismCombat(string path, string ids)
    {
        try
        {
            return MechanismCombatCore(path, ids);
        }
        catch (Exception error)
        {
            throw new InvalidOperationException("Isolated attempt " + isolatedAttempt + ": " + error);
        }
    }

    /// <summary>Runs the exact frozen production resolver and retains its inner exception without changing it.</summary>
    /// <param name="path">Declared fixture.</param>
    /// <param name="ids">Original model lane identities.</param>
    /// <returns>The actual report without a user-state commit.</returns>
    private static string MechanismCombatCore(string path, string ids)
    {
        var saved = ReadInput(path);
        var identities = JsonConvert.DeserializeObject<int[][]>(ids);
        var attributes = identities.SelectMany(lane => lane).Select(id => Attributes(saved, id)).ToArray();
        var snapshotType = typeof(FightResolver).Assembly.GetType("FightRuleSnapshot", true);
        var constructor = snapshotType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(int), typeof(BlacksmithAttributes[]) }, null);
        var inputs = constructor.Invoke(new object[] { 101005, attributes });
        var ruleProperty = snapshotType.GetProperty("rule", BindingFlags.Instance | BindingFlags.NonPublic);
        var ruleJson = JObject.FromObject(ruleProperty.GetValue(inputs));
        ruleJson["MaxRounds"] = 6;
        ruleProperty.SetValue(inputs, ruleJson.ToObject<Config.FightRule>());
        var models = (System.Collections.Generic.Dictionary<int, Config.FightModel>)snapshotType
            .GetProperty("models", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(inputs);
        foreach (int id in models.Keys.ToArray())
        {
            if (id < 1000)
                continue;

            var model = JObject.FromObject(models[id]);
            model["EnemyHealth"] = checked(10000 * (int)ruleJson["HealthInput"] / (int)ruleJson["HealthOutput"]);
            models[id] = model.ToObject<Config.FightModel>();
        }

        int instance = 0;
        var party = identities.Select(lane => lane.Select(id => new FightParticipant
        {
            instanceId = ++instance,
            ownedHeroId = id,
            modelId = id,
            health = 5000,
            maxHealth = 10000,
            attack = 100,
            armor = 20
        }).ToArray()).ToArray();
        var resolve = typeof(FightResolver).GetMethod("Resolve", BindingFlags.Static | BindingFlags.NonPublic,
            null, new[] { typeof(int), typeof(FightParticipant[][]), snapshotType, typeof(string) }, null);
        if (!isolatedAttempts.TryGetValue(ids, out isolatedAttempt))
        {
            isolatedAttempt = Guid.NewGuid().ToString("N");
            isolatedAttempts.Add(ids, isolatedAttempt);
        }
        var report = (FightReport)resolve.Invoke(null, new[] { (object)101005, party, inputs, isolatedAttempt });

        return JsonConvert.SerializeObject(new
        {
            report = report.Capture(),
            detached = true,
            originalHeroModelAndSkillIdentities = identities,
            declaredDifferences = new
            {
                maximumRounds = 6,
                alliedHealth = 5000,
                alliedMaximumHealth = 10000,
                alliedAttack = 100,
                alliedArmor = 20,
                normalizedEnemyMaximumHealth = 10000,
                ownershipAndStars = "Explicit fixture input only"
            },
            gameplayQualificationBypassed = true,
            naturalAcquisitionOrVictoryClaimed = false,
            productConfigurationWritten = false
        });
    }

    /// <summary>Captures one owned hero's real attribute projection.</summary>
    /// <param name="saved">Detached village.</param>
    /// <param name="hero">Owned hero.</param>
    /// <returns>The same attributes consumed by production battles.</returns>
    private static BlacksmithAttributes Attributes(HomeVillageSave saved, int hero)
    {
        var method = typeof(BlacksmithEntity).GetMethod("CaptureAttributes",
            BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(HomeVillageSave), typeof(int) }, null);

        return (BlacksmithAttributes)method.Invoke(null, new object[] { saved, hero });
    }
}
