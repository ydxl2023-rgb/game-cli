using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

/// <summary>External acceptance-only renderer checks, loaded from tools and never imported into Assets.</summary>
public static class IndependentBossLegacy
{
    /// <summary>Private runtime fields and methods inspected for acceptance.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Renders old and explicit classifications and applies real health updates without persisting results.</summary>
    public static string Verify()
    {
        var method = typeof(MiniwowBattleSessionProbe).GetMethod("Swapped", BindingFlags.Static | BindingFlags.NonPublic);
        var report = (FightReport)method.Invoke(null, null);
        var template = report.formation[0];
        var results = new List<object>();
        results.Add(Check(template, false, null, false));
        results.Add(Check(template, true, null, false));
        results.Add(Check(template, true, null, true));
        results.Add(Check(template, true, false, false));
        var config = Config.Excel.fightModelConfig[50001];
        var property = config.GetType().GetProperty("IsBoss");
        bool original = config.IsBoss;
        try
        {
            property.SetValue(config, false, null);
            results.Add(Check(template, true, true, false));
        }
        finally
        {
            property.SetValue(config, original, null);
        }
        return JsonConvert.SerializeObject(new { results, configurationRestored = config.IsBoss == original });
    }

    /// <summary>Reads a private field from an actual room.</summary>
    private static T Field<T>(object host, string name)
    {
        return (T)host.GetType().GetField(name, flags).GetValue(host);
    }

    /// <summary>Instantiates the delivered room and verifies its initial and refreshed health presentation.</summary>
    private static object Check(FightLane template, bool bossWave, bool? explicitValue, bool legacy)
    {
        var path = JsonConvert.DeserializeObject<FightLane>(JsonConvert.SerializeObject(template));
        var encounter = bossWave ? path.encounters.Last() : path.encounters.First();
        path.encounters = new List<FightEncounter> { encounter };
        if (explicitValue.HasValue)
            foreach (var enemy in encounter.enemies) enemy.isBoss = explicitValue.Value;
        if (legacy)
        {
            var text = JObject.FromObject(path);
            foreach (var field in text.Descendants().OfType<JProperty>().Where(field => field.Name == "isBoss").ToArray()) field.Remove();
            path = JsonConvert.DeserializeObject<FightLane>(text.ToString());
            encounter = path.encounters[0];
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/BattleEntry/UIFight.prefab").GetComponent<UIFight>();
        var model = typeof(UIFight).GetMethod("FindModel", flags | BindingFlags.Public).Invoke(prefab, new object[] { path.hero.modelId });
        var room = Object.Instantiate(Field<BattleLaneView>(prefab, "room"));
        room.transform.position = new Vector3(9000, 9000, 0);
        try
        {
            typeof(BattleLaneView).GetMethod("Open").Invoke(room, new object[] { model, path, 0 });
            var bars = Field<List<Transform>>(room, "enemyBars");
            var before = bars.Count(bar => bar);
            var enemy = encounter.enemies[0];
            typeof(BattleLaneView).GetField("playing", flags).SetValue(room, encounter.rounds.SelectMany(turn => turn.actions).First(action => action.casterId == path.hero.instanceId));
            typeof(BattleLaneView).GetField("striker", flags).SetValue(room, Field<object>(room, "hero"));
            var apply = typeof(BattleLaneView).GetMethod("Apply", flags);
            apply.Invoke(room, new object[] { new FightTarget { instanceId = enemy.instanceId, health = enemy.health / 2, delta = -1 } });
            var half = bars.Count(bar => bar);
            float halfBoss = room.bossHealth;
            apply.Invoke(room, new object[] { new FightTarget { instanceId = enemy.instanceId, health = 0, delta = -1 } });
            var zero = bars.Count(bar => bar);
            var heroBar = Field<Transform>(room, "heroBar");
            bool expectedBoss = bossWave && explicitValue != false;
            if (room.bossPresent != expectedBoss || before != (expectedBoss ? 0 : encounter.enemies.Length) || before != half || half != zero || !heroBar.parent.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Unexpected actual room health-bar presentation");
            if (expectedBoss && (Mathf.Abs(halfBoss - .5f) > .02f || room.bossHealth != 0))
                throw new InvalidOperationException("Boss HUD health did not follow actual Apply");
            return new { bossWave, explicitValue, legacy, expectedBoss, room.bossPresent, before, half, zero, halfBoss, finalBoss = room.bossHealth, heroSmallBarActive = heroBar.parent.gameObject.activeInHierarchy, modelIds = encounter.enemies.Select(row => row.modelId), flagsMissing = encounter.enemies.All(row => !row.isBoss.HasValue) };
        }
        finally
        {
            Object.DestroyImmediate(room.gameObject);
        }
    }
}
