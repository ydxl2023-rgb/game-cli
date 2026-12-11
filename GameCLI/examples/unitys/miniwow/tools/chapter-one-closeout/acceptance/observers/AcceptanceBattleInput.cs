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

/// <summary>External historical-input harness. Not part of the product or candidate.</summary>
public static class AcceptanceBattleInput
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly List<Action> restore = new List<Action>();
    private static FightReport input;
    private static string inputJson;
    private static string normalizedInputJson;
    private static JObject mutation;
    private static string syntheticSource;

    private static T Read<T>(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);

        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }

    /// <summary>Use only from a selected stage with an active Home gathering context.</summary>
    public static string Start(string fixture, bool mutateCurrentConfig)
    {
        syntheticSource = null;
        return StartContents(File.ReadAllText(fixture), mutateCurrentConfig);
    }

    /// <summary>Explicit synthetic two-effect input; never claim it is an original combat report.</summary>
    public static string StartMultiTarget(string fixture, bool mutateCurrentConfig)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var party = new[] { home.village.heroes.Find(125), home.village.heroes.Find(129), home.village.heroes.Find(133) };
        syntheticSource = JsonConvert.SerializeObject(FightResolver.Resolve(101001, party));
        var candidate = JsonConvert.DeserializeObject<FightReport>(syntheticSource);
        var encounter = candidate.formation[0].encounters[0];
        var action = encounter.rounds[0].actions[0];
        var first = encounter.enemies[0];
        var second = encounter.enemies[1];
        action.effects.Clear();
        var damage = new FightEffect();
        damage.targets.Add(new FightTarget { instanceId = first.instanceId, delta = -3, health = first.health - 3 });
        damage.targets.Add(new FightTarget { instanceId = second.instanceId, delta = -4, health = second.health - 4 });
        var heal = new FightEffect();
        heal.targets.Add(new FightTarget { instanceId = first.instanceId, delta = 2, health = first.health - 1 });
        action.effects.Add(damage);
        action.effects.Add(heal);
        action.playback.HitTimes.Clear();
        action.playback.HitTimes.Add(0.45f);
        action.playback.HitTimes.Add(2.5f);
        action.playback.GetType().GetProperty("Duration").SetValue(action.playback, 3f);
        action.playback.GetType().GetProperty("AdditionalTime").SetValue(action.playback, 0.2f);
        return StartContents(JsonConvert.SerializeObject(candidate), mutateCurrentConfig);
    }

    /// <summary>Uses the inspected current eligibility fixture with89/71HP, reversed source ID array and destroyed source party.</summary>
    public static string StartSwapped(string unusedFixture, bool mutateCurrentConfig)
    {
        syntheticSource = null;
        var report = (FightReport)typeof(MiniwowBattleSessionProbe).GetMethod("Swapped",
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        return StartContents(JsonConvert.SerializeObject(report), mutateCurrentConfig);
    }

    private static string StartContents(string contents, bool mutateCurrentConfig)
    {
        if (restore.Count != 0) throw new InvalidOperationException("Previous config mutation not restored.");
        inputJson = contents;
        input = JsonConvert.DeserializeObject<FightReport>(inputJson);
        normalizedInputJson = JsonConvert.SerializeObject(input.CapturePlayback());
        if (input.stageId != 101001 || input.formation == null || input.formation.Count != 3)
            throw new InvalidOperationException("Historical format3 three-lane input required.");

        // Preserve the genuine Home-to-gathering event handoff, then replace its report before the next update.
        if (!MiniwowHospitalProbe.Click("GatherClick"))
            throw new InvalidOperationException("Select stage101001 through its real controls first.");
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime || runtime.IsReady()) throw new InvalidOperationException("Expected fresh pending gathering.");
        runtime.Prepare(input);
        mutation = new JObject();
        try
        {
            if (mutateCurrentConfig) Mutate();
            return Snapshot();
        }
        catch
        {
            Restore();
            throw;
        }
    }

    private static void Change(object config, string property, object changed)
    {
        var member = config.GetType().GetProperty(property);
        var original = member.GetValue(config);
        restore.Add(() => member.SetValue(config, original));
        member.SetValue(config, changed);
    }

    private static void Mutate()
    {
        var models = new JArray();
        var participants = input.formation.SelectMany(lane => new[] {lane.hero}
            .Concat(lane.encounters.SelectMany(encounter => encounter.enemies))).ToArray();
        foreach (int id in participants.Select(p => p.modelId).Distinct())
        {
            var model = Config.Excel.fightModelConfig[id];
            int column = model.Column;
            bool boss = model.IsBoss;
            bool elite = model.IsElite;
            Change(model, "Column", (column + 1) % 3);
            Change(model, "IsBoss", !boss);
            Change(model, "IsElite", !elite);
            models.Add(new JObject { ["model"] = id, ["oldColumn"] = column,
                ["newColumn"] = model.Column, ["oldBoss"] = boss, ["newBoss"] = model.IsBoss,
                ["oldElite"] = elite, ["newElite"] = model.IsElite });
        }
        var waves = new JArray();
        foreach (int id in input.formation.SelectMany(lane => lane.encounters).Select(e => e.waveId).Distinct())
        {
            var health = Config.Excel.fightWaveConfig[id].Health;
            var original = health.ToArray();
            restore.Add(() => {
                if (health.Count != original.Length) throw new InvalidOperationException("Wave collection size changed during isolated replay.");
                for (int slot = 0; slot < original.Length; slot++) health[slot] = original[slot];
            });
            for (int slot = 0; slot < health.Count; slot++) health[slot] += 999;
            waves.Add(new JObject { ["wave"] = id, ["oldHealth"] = JArray.FromObject(original),
                ["newHealth"] = JArray.FromObject(health) });
        }
        mutation["models"] = models;
        mutation["waves"] = waves;
    }

    public static string Snapshot()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var actual = runtime ? Read<FightReport>(runtime, "report") : null;
        return new JObject { ["attempt"] = input == null ? null : input.attemptId,
            ["syntheticOnly"] = syntheticSource != null,
            ["syntheticSource"] = syntheticSource == null ? null : JObject.Parse(syntheticSource),
            ["input"] = inputJson == null ? null : JObject.Parse(inputJson),
            ["normalizedInput"] = normalizedInputJson == null ? null : JObject.Parse(normalizedInputJson),
            ["reportUnchanged"] = input != null && actual != null &&
                JToken.DeepEquals(JToken.Parse(normalizedInputJson), JToken.Parse(JsonConvert.SerializeObject(actual))),
            ["configMutation"] = mutation == null ? null : mutation.DeepClone(),
            ["restoreActions"] = restore.Count,
            ["runtimeSpeed"] = runtime ? Read<int>(runtime, "speed") : 0,
            ["roomState"] = JObject.Parse(AcceptanceRoomFlow.Snapshot()) }.ToString();
    }

    /// <summary>Runner must call in finally before guard restoration and Stop.</summary>
    public static string Restore()
    {
        int count = restore.Count;
        for (int index = restore.Count - 1; index >= 0; index--) restore[index]();
        restore.Clear();
        return new JObject { ["restoredActions"] = count, ["pending"] = restore.Count }.ToString();
    }
}
