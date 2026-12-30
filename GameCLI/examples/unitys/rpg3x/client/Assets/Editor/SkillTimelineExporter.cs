using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Render;
using UnityEditor;
using UnityEngine;

/// <summary>Converts the original Boy01 weapon skill events into detached timeline data.</summary>
public static class SkillTimelineExporter
{
    /// <summary>Read-only legacy Unity resource root.</summary>
    private const string sourceRoot = "D:/Works/rpg3x/master/v0/client/client/Assets";

    /// <summary>Export configured Boy01 weapon skills without changing source animations.</summary>
    [MenuItem("Rpg3x/Skills/Export Legacy Boy01 Weapon Timelines")]
    public static void Export()
    {
        var config = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SkillConfig.bytes"));
        var characters = Newtonsoft.Json.Linq.JObject.Parse(
            File.ReadAllText("Assets/Data/Jsons/Excels/CharacterConfig.bytes"));
        var items = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/ItemConfig.bytes"))["data"];
        var profiles = ((JObject)characters["data"]).Properties().Select(value => (JObject)value.Value)
            .Where(value => (int)value["Type"] == 1)
            .OrderBy(value => (int)value["ID"]).ToArray();
        var profileControllers = profiles.ToDictionary(value => (int)value["ID"], value =>
        {
            string resolved = (string)value["OverrideController"];
            foreach (var item in value["Equips"].Values<int>()
                .Select(id => items[id.ToString(CultureInfo.InvariantCulture)])
                .OrderBy(item => (int)item["PartType"]))
            {
                int part = (int)item["PartType"];
                if ((part == UnitEquipmentParts.weapon || part == UnitEquipmentParts.assistant)
                    && !string.IsNullOrEmpty((string)item["OverrideController"]))
                    resolved = (string)item["OverrideController"];
            }

            return resolved;
        });
        var index = new Dictionary<string, string>();
        foreach (var file in Directory.GetFiles(sourceRoot, "*.meta", SearchOption.AllDirectories))
        {
            var guid = Regex.Match(File.ReadAllText(file), @"(?m)^guid: (\w+)").Groups[1].Value;
            index[guid] = file.Substring(0, file.Length - 5);
        }

        var catalog = new SkillPresentationCatalog();
        var audits = new List<object>();
        var controllerPaths = Directory.GetFiles("Assets/Data/Heros/Boy01/animatoroverridecontroller",
            "*.OverrideController").OrderBy(value => value, StringComparer.Ordinal);
        foreach (var controllerFile in controllerPaths)
        {
            var controllerPath = controllerFile.Replace('\\', '/');
            var profile = profiles.FirstOrDefault(value => string.Equals(profileControllers[(int)value["ID"]],
                controllerPath, StringComparison.OrdinalIgnoreCase)) ?? profiles[0];
            var skillIds = profile["SkillList"].Values<int>();
            var animations = skillIds.Select(id =>
                (string)config["data"][id.ToString(CultureInfo.InvariantCulture)]["Clip"])
                .Where(value => !string.IsNullOrEmpty(value)).Distinct();
            audits.Add(new { controllerPath, skillCharacterId = (int)profile["ID"],
                skillIds = skillIds.ToArray(), status = "Configured weapon skill profile" });
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(controllerPath);
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            controller.GetOverrides(overrides);

            foreach (var animation in animations)
            {
                var pair = overrides.FirstOrDefault(value => value.Key.name == animation
                    || value.Key.name.EndsWith("@" + animation, StringComparison.Ordinal));
                var clip = pair.Value;
                if (clip == null)
                {
                    audits.Add(new { controllerPath, animation,
                        status = "No authored replacement clip; not substituted" });
                    continue;
                }

                var currentPath = AssetDatabase.GetAssetPath(clip);
                var relativeClip = currentPath.Substring("Assets/Data/".Length);
                var sourcePath = sourceRoot + "/" + relativeClip + ".meta";
                var source = File.ReadAllText(sourcePath);
                var match = Regex.Match(source, @"(?ms)^      events:(.*?)(?=^      transformMask:)");
                var block = match.Groups[1].Value;

                var definition = new SkillPresentationDefinition
                {
                    controllerPath = controllerPath,
                    animation = animation,
                    duration = clip.length
                };

                var sourceEvents = new List<object>();
                int id = 0;
                foreach (Match entry in Regex.Matches(block,
                    @"(?ms)^      - time: (.*?)\r?\n(.*?)(?=^      - time:|\z)"))
                {
                    var body = entry.Groups[2].Value;
                    var function = Value(body, "functionName");
                    double normalized = double.Parse(entry.Groups[1].Value, CultureInfo.InvariantCulture);
                    var guid = Regex.Match(body, @"guid: (\w+)").Groups[1].Value;
                    var parameter = !string.IsNullOrEmpty(guid) && index.TryGetValue(guid, out var parameterPath)
                        ? File.ReadAllText(parameterPath) : null;
                    sourceEvents.Add(new
                    {
                        function, normalized, guid, parameters = body, referencedConfiguration = parameter,
                        status = function == "OnAnimationAttackStart" && parameter == null
                            ? "No attack frame object; legacy receiver ignores this event"
                            : function == "OnAnimationEvent"
                            ? "Legacy generic event has no receiver; preserved in audit only"
                            : function == "OnAnimationAttackEnd" ? "Editor-only DrawSectorEnd; no gameplay event"
                            : !string.IsNullOrEmpty(guid) && parameter == null
                                ? "Missing original object reference" : "Exported"
                    });
                    if (!string.IsNullOrEmpty(guid) && parameter == null)
                        continue;
                    int dataId = ++id;
                    SkillEventKind kind;
                    var checkType = SkillAttackCheckType.Normal;
                    switch (function)
                    {
                        case "OnAnimationAttackStart":
                            if (parameter == null)
                                continue;

                            kind = SkillEventKind.Hit;
                            var authoredCheckType = Value(parameter, "checkType");
                            if (!string.IsNullOrEmpty(authoredCheckType))
                                checkType = (SkillAttackCheckType)int.Parse(authoredCheckType,
                                    CultureInfo.InvariantCulture);

                            var reactions = Regex.Match(parameter ?? string.Empty,
                                @"(?ms)^    hitEffects:(.*?)(?=^    \w+:|\z)").Groups[1].Value;
                            foreach (Match reaction in Regex.Matches(reactions, @"guid: (\w+)"))
                            {
                                var effect = File.ReadAllText(index[reaction.Groups[1].Value]);
                                var effectPath = Regex.Match(effect, @"(?m)^  - (.+)$").Groups[1].Value.Trim();
                                var effectFile = index.Values.Single(path => path.Replace('\\', '/').EndsWith(
                                    "/Resources/" + effectPath + ".prefab", StringComparison.OrdinalIgnoreCase));
                                definition.hitEffects.Add(new SkillEffectDefinition
                                {
                                    id = dataId,
                                    path = "Assets/Data/"
                                        + effectFile.Substring(sourceRoot.Length + 1).Replace('\\', '/'),
                                    bone = Value(effect, "linkBone"),
                                    follow = int.Parse(Value(effect, "follow"), CultureInfo.InvariantCulture),
                                    duration = 0f
                                });
                            }

                            break;
                        case "OnAnimationAttackWarnStart":
                            kind = SkillEventKind.WarningStart;
                            break;
                        case "OnAnimationAttackWarnEnd":
                            kind = SkillEventKind.WarningEnd;
                            break;
                        case "OnAnimationEffect":
                            kind = SkillEventKind.Effect;
                            var paths = Regex.Matches(parameter, @"(?m)^  - (.+)$");
                            foreach (Match pathEntry in paths)
                            {
                                var effectPath = pathEntry.Groups[1].Value.Trim();
                                var effectFile = index.Values.Single(path => path.Replace('\\', '/').EndsWith(
                                    "/Resources/" + effectPath + ".prefab", StringComparison.OrdinalIgnoreCase));
                                var effectId = ++id;
                                definition.effects.Add(new SkillEffectDefinition
                                {
                                    id = effectId,
                                    path = "Assets/Data/"
                                    + effectFile.Substring(sourceRoot.Length + 1).Replace('\\', '/'),
                                    bone = Value(parameter, "linkBone"),
                                    follow = int.Parse(Value(parameter, "follow"), CultureInfo.InvariantCulture),
                                    duration = float.Parse(Value(body, "floatParameter"), CultureInfo.InvariantCulture)
                                });
                                definition.events.Add(new SkillPresentationEvent
                                {
                                    time = normalized * clip.length,
                                    kind = kind,
                                    dataId = effectId
                                });
                            }

                            continue;
                        case "OnAnimationSound":
                            kind = SkillEventKind.Sound;
                            var audioGuid = Regex.Match(parameter, @"clip:.*?guid: (\w+)").Groups[1].Value;
                            if (!index.TryGetValue(audioGuid, out var audioFile))
                            {
                                sourceEvents.Add(new
                                {
                                    function, audioGuid, status = "Missing original audio clip; not substituted"
                                });
                                continue;
                            }

                            definition.sounds.Add(new SkillSoundDefinition
                            {
                                id = dataId,
                                path = "Assets/Data/" + audioFile.Substring(sourceRoot.Length + 1).Replace('\\', '/'),
                                loop = Value(parameter, "loop") == "1"
                            });
                            break;
                        case "OnAnimationAttackEnd":
                        case "OnAnimationEvent":
                            continue;
                        default:
                            throw new InvalidOperationException("Unsupported original event: " + function);
                    }

                    definition.events.Add(new SkillPresentationEvent
                    {
                        time = normalized * clip.length,
                        kind = kind,
                        dataId = dataId,
                        checkType = checkType
                    });
                }

                catalog.skills.Add(definition);
                audits.Add(new { controllerPath, animation, relativeClip, currentPath,
                    duration = clip.length, events = sourceEvents });
            }
        }

        var constants = Newtonsoft.Json.Linq.JObject.Parse(
            File.ReadAllText("Assets/Data/Jsons/Excels/ConstConfig.bytes"));
        var key = Config.Excel.CONST_SKILL_TIMELINE_CATALOG.ToString(CultureInfo.InvariantCulture);
        var catalogPath = (string)constants["data"][key]["Value"];
        if (File.Exists(catalogPath))
        {
            var existing = JsonConvert.DeserializeObject<SkillPresentationCatalog>(File.ReadAllText(catalogPath));
            catalog.battlePresentation = existing.battlePresentation;
            catalog.skills.AddRange(existing.skills.Where(value =>
                value.controllerPath.StartsWith("Assets/Data/Monsters/", StringComparison.OrdinalIgnoreCase)));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(catalogPath));
        File.WriteAllText(catalogPath, JsonConvert.SerializeObject(catalog, Formatting.Indented));
        Directory.CreateDirectory("../runs/20261209-weapon-switch");
        File.WriteAllText("../runs/20261209-weapon-switch/all-weapons-source-events.json",
            JsonConvert.SerializeObject(
                audits, Formatting.Indented));
        AssetDatabase.Refresh();
        Debug.Log("Exported original Boy01 weapon timelines: " + catalog.skills.Count);
    }

    /// <summary>Read one scalar from the serialized source data.</summary>
    /// <param name="source">Source serialized text.</param>
    /// <param name="field">Exact scalar field.</param>
    /// <returns>The source scalar value.</returns>
    private static string Value(string source, string field)
    {
        return Regex.Match(source, @"(?m)^\s*" + Regex.Escape(field) + @": (.*?)\r?$").Groups[1].Value.Trim();
    }
}
