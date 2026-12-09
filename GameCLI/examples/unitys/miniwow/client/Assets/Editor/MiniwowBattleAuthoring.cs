using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Writes the fixed battle presentation owners used by the existing Miniwow production chain.</summary>
public sealed class MiniwowBattleAuthoring
{
    /// <summary>Existing passage or lane whose original authoring entry is being rebuilt.</summary>
    private readonly Component source;

    /// <summary>Native serialized objects retained for this single authoring operation.</summary>
    private readonly Dictionary<Type, SerializedObject> targets = new Dictionary<Type, SerializedObject>();

    /// <summary>Exact shared source-art mappings copied to each concrete projection after authoring.</summary>
    private static readonly Dictionary<string, Type[]> passageFields = CreatePassageFields();

    /// <summary>Exact effects formerly authored on the report component.</summary>
    private static readonly HashSet<string> effectFields = new HashSet<string> {
        "sourceEffectKeys", "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects",
        "effectKeys", "castEffects", "hitEffects", "projectilePrefab", "bossFinish", "defeatDebris", "comboIcon"
    };

    /// <summary>Creates the concrete composition when rebuilding its original passage or room.</summary>
    /// <param name="owner">Explicit original authoring component.</param>
    /// <param name="authoring">Whether missing concrete components may be created by this production operation.</param>
    public MiniwowBattleAuthoring(Object owner, bool authoring = true)
    {
        source = owner as Component;
        if (!(source is BattlePassageView) && !(source is BattleLaneView) && !(source is UIFight))
            throw new InvalidOperationException("Battle authoring requires the explicit passage or lane component.");

        targets.Add(source.GetType(), new SerializedObject(source));
        if (source is BattlePassageView)
        {
            Add<BattleGatheringView>("gathering", authoring);
            Add<BattleFightHud>("fightHud", authoring);
            Add<BattleOutcomeView>("outcomeView", authoring);
        }
        else if (source is BattleLaneView)
            Add<BattleLaneEffects>("effects", authoring);
    }

    /// <summary>Reads the exact native property on its concrete owner.</summary>
    /// <param name="field">Existing production-chain field identity.</param>
    /// <returns>The native serialized property belonging to the actual runtime component.</returns>
    public SerializedProperty FindProperty(string field)
    {
        Type type = source.GetType();
        if (source is BattlePassageView && passageFields.TryGetValue(field, out var owners))
            type = owners[0];
        else if (source is BattleLaneView && effectFields.Contains(field))
            type = typeof(BattleLaneEffects);

        var property = targets[type].FindProperty(field);
        if (property == null)
            throw new InvalidOperationException("Unknown battle authoring field: " + type.Name + "." + field);

        return property;
    }

    /// <summary>Commits concrete component bindings and projects shared art to all of its real consumers.</summary>
    /// <returns>Whether any component binding changed.</returns>
    public bool ApplyModifiedPropertiesWithoutUndo()
    {
        bool changed = false;
        foreach (var target in targets.Values)
            changed |= target.ApplyModifiedPropertiesWithoutUndo();
        if (source is BattlePassageView)
        {
            foreach (var field in passageFields)
            {
                var original = targets[field.Value[0]].FindProperty(field.Key);
                for (int index = 1; index < field.Value.Length; index++)
                {
                    var target = targets[field.Value[index]];
                    target.CopyFromSerializedProperty(original);
                    changed |= target.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        return changed;
    }

    /// <summary>Uses the same concrete-owner commit for existing undo-aware production callers.</summary>
    /// <returns>Whether a component binding changed.</returns>
    public bool ApplyModifiedProperties()
    {
        return ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads historical production evidence with the explicit Battle directory rename applied in memory.</summary>
    /// <param name="path">Immutable source-evidence JSON consumed by the current battle production tool.</param>
    /// <returns>The parsed evidence with current native destination paths and unchanged provenance hashes.</returns>
    public static JToken ReadSource(string path)
    {
        var source = JToken.Parse(File.ReadAllText(path));
        foreach (var value in ((JContainer)source).DescendantsAndSelf().OfType<JValue>())
            if (value.Type == JTokenType.String)
                value.Value = ((string)value).Replace("Assets/Data/Widgets/BattleEntry/",
                    "Assets/Data/Widgets/Battle/");

        return source;
    }

    /// <summary>Resolves a probe's fixed moved field to its actual concrete owner without fallback discovery.</summary>
    /// <param name="host">Explicit original passage, lane or Home scene inspected by the probe.</param>
    /// <param name="field">Existing known observation field.</param>
    /// <returns>The exact owner of that observation.</returns>
    public static object ResolveProbeOwner(object host, string field)
    {
        if (host is BattlePassageView passage)
        {
            if (passageFields.TryGetValue(field, out var owners))
                return passage.GetComponent(owners[0]);

            switch (field)
            {
                case "marchers":
                case "mage":
                case "portalLeadIn":
                case "portalEffect":
                case "gatheringRoster":
                case "gatheringLanes":
                case "gatheringSlots":
                case "gatherTime":
                case "arrived":
                case "ready":
                case "departing":
                case "departureRunning":
                case "departureFinished":
                case "deployedReport":
                case "partyActions":
                case "nativeHealth":
                case "nativeGathering":
                    return passage.GetComponent<BattleGatheringView>();
                case "questCompleted":
                case "outcomeTime":
                    return passage.GetComponent<BattleOutcomeView>();
                case "bossTime":
                case "bossStartUi":
                case "laneOutcomeStarted":
                case "laneOutcomeTime":
                case "laneOutcomeStartUi":
                case "detailTime":
                case "detailManual":
                    return passage.GetComponent<BattleFightHud>();
            }
        }
        if (host is BattleLaneView lane && (effectFields.Contains(field) || field == "liveEffects"
            || field == "sourceProjectiles" || field == "projectile" || field == "comboStatus"))
            return lane.GetComponent<BattleLaneEffects>();

        if (host is HomeScene home && (field == "gestureActive" || field == "pressed" || field == "inputEnabled"
            || field == "pressPosition" || field == "pointerId" || field == "joystick"))
            return home.GetComponent<HomeSceneInput>();

        return host;
    }

    /// <summary>Adds or reuses one required stage component and binds the explicit composition owner.</summary>
    /// <param name="field">Exact composition reference on the original authoring owner.</param>
    /// <param name="authoring">Whether this production operation may create the missing component.</param>
    private void Add<T>(string field, bool authoring) where T : Component
    {
        var component = source.GetComponent<T>();
        if (!component && authoring)
            component = source.gameObject.AddComponent<T>();
        if (!component)
            throw new InvalidOperationException("Missing concrete battle binding owner: " + typeof(T).Name);
        targets.Add(typeof(T), new SerializedObject(component));
        if (authoring)
            targets[source.GetType()].FindProperty(field).objectReferenceValue = component;
    }

    /// <summary>Returns only this product's fixed battle presentation ownership.</summary>
    /// <returns>The fixed source-property ownership map for this production migration.</returns>
    private static Dictionary<string, Type[]> CreatePassageFields()
    {
        return new Dictionary<string, Type[]> {
            { "gather", new[] { typeof(BattleGatheringView) } },
            { "panel", new[] { typeof(BattleGatheringView) } },
            { "portal", new[] { typeof(BattleGatheringView) } },
            { "depart", new[] { typeof(BattleGatheringView) } },
            { "back", new[] { typeof(BattleGatheringView) } },
            { "members", new[] { typeof(BattleGatheringView) } },
            { "gatheringHeads", new[] { typeof(BattleGatheringView) } },
            { "gatheringEmptyHeads", new[] { typeof(BattleGatheringView) } },
            { "gatheringLevelShields", new[] { typeof(BattleGatheringView) } },
            { "status", new[] { typeof(BattleGatheringView) } },
            { "gatheringStatusEase", new[] { typeof(BattleGatheringView) } },
            { "teams", new[] { typeof(BattleGatheringView) } },
            { "stats", new[] { typeof(BattleGatheringView) } },
            { "gatheringPowerIcons", new[] { typeof(BattleGatheringView) } },
            { "gatheringCards", new[] { typeof(BattleGatheringView) } },
            { "gatheringProfessionTexts", new[] { typeof(BattleGatheringView) } },
            { "gatheringProfessionButtons", new[] { typeof(BattleGatheringView) } },
            { "gatheringHeaders", new[] { typeof(BattleGatheringView) } },
            { "gatheringProfessionCells", new[] { typeof(BattleGatheringView) } },
            { "emptyProfession", new[] { typeof(BattleGatheringView) } },
            { "activeProfession", new[] { typeof(BattleGatheringView) } },
            { "portalName", new[] { typeof(BattleGatheringView) } },
            { "portalPrefab", new[] { typeof(BattleGatheringView) } },
            { "mageModel", new[] { typeof(BattleGatheringView) } },
            { "gatheringGroups", new[] { typeof(BattleGatheringView) } },
            { "gatheringLevels", new[] { typeof(BattleGatheringView) } },
            { "gatheringHealthTemplate", new[] { typeof(BattleGatheringView) } },
            { "gatheringModelScale", new[] { typeof(BattleGatheringView) } },
            { "gatheringPartScales", new[] { typeof(BattleGatheringView) } },
            { "gatheringMoveSpeed", new[] { typeof(BattleGatheringView) } },
            { "gatheringTransferSlots", new[] { typeof(BattleGatheringView) } },
            { "gatheringTransferSpread", new[] { typeof(BattleGatheringView) } },
            { "gatheringCircles", new[] { typeof(BattleGatheringView) } },
            { "portalLabelBacking", new[] { typeof(BattleGatheringView) } },
            { "heroOperation", new[] { typeof(BattleGatheringView) } },
            { "heroOperationClose", new[] { typeof(BattleGatheringView) } },
            { "heroSwap", new[] { typeof(BattleGatheringView) } },
            { "heroReplace", new[] { typeof(BattleGatheringView) } },
            { "operatedPortrait", new[] { typeof(BattleGatheringView) } },
            { "operatedLabels", new[] { typeof(BattleGatheringView) } },
            { "partyHeads", new[] { typeof(BattleGatheringView) } },
            { "partyFrames", new[] { typeof(BattleGatheringView) } },
            { "partyIconGroups", new[] { typeof(BattleGatheringView) } },
            { "partyShields", new[] { typeof(BattleGatheringView) } },
            { "partyLevels", new[] { typeof(BattleGatheringView) } },
            { "partyControls", new[] { typeof(BattleGatheringView) } },
            { "portraits", new[] { typeof(BattleGatheringView), typeof(BattleOutcomeView) } },
            { "portraitFrames", new[] { typeof(BattleGatheringView), typeof(BattleOutcomeView) } },
            { "portraitKeys", new[] { typeof(BattleGatheringView), typeof(BattleFightHud),
                typeof(BattleOutcomeView) } },
            { "lanes", new[] { typeof(BattleFightHud) } },
            { "warnings", new[] { typeof(BattleFightHud) } },
            { "warningText", new[] { typeof(BattleFightHud) } },
            { "bossNames", new[] { typeof(BattleFightHud) } },
            { "bossAnnouncement", new[] { typeof(BattleFightHud) } },
            { "bossAnnouncementCanvasScale", new[] { typeof(BattleFightHud) } },
            { "spineMaterial", new[] { typeof(BattleFightHud) } },
            { "bossBars", new[] { typeof(BattleFightHud) } },
            { "bossMeters", new[] { typeof(BattleFightHud) } },
            { "bossTitles", new[] { typeof(BattleFightHud) } },
            { "laneEnds", new[] { typeof(BattleFightHud) } },
            { "seals", new[] { typeof(BattleFightHud) } },
            { "laneOutcomeClips", new[] { typeof(BattleFightHud) } },
            { "bossRevealClip", new[] { typeof(BattleFightHud) } },
            { "winSealSize", new[] { typeof(BattleFightHud) } },
            { "lossSealSize", new[] { typeof(BattleFightHud) } },
            { "winSealOffset", new[] { typeof(BattleFightHud) } },
            { "lossSealOffset", new[] { typeof(BattleFightHud) } },
            { "defeat", new[] { typeof(BattleFightHud), typeof(BattleOutcomeView) } },
            { "routeDetails", new[] { typeof(BattleFightHud) } },
            { "routeMembers", new[] { typeof(BattleFightHud) } },
            { "routeHeadings", new[] { typeof(BattleFightHud) } },
            { "detailToggle", new[] { typeof(BattleFightHud) } },
            { "bodyPortraits", new[] { typeof(BattleFightHud), typeof(BattleOutcomeView) } },
            { "bodySizes", new[] { typeof(BattleFightHud), typeof(BattleOutcomeView) } },
            { "outcome", new[] { typeof(BattleOutcomeView) } },
            { "resultStage", new[] { typeof(BattleOutcomeView) } },
            { "groupSeal", new[] { typeof(BattleOutcomeView) } },
            { "groupDefeat", new[] { typeof(BattleOutcomeView) } },
            { "overviewPortraits", new[] { typeof(BattleOutcomeView) } },
            { "cardSeals", new[] { typeof(BattleOutcomeView) } },
            { "resultTeams", new[] { typeof(BattleOutcomeView) } },
            { "resultStats", new[] { typeof(BattleOutcomeView) } },
            { "settlementPowerIcons", new[] { typeof(BattleOutcomeView) } },
            { "settlementFrames", new[] { typeof(BattleOutcomeView) } },
            { "settlementShields", new[] { typeof(BattleOutcomeView) } },
            { "settlementHeads", new[] { typeof(BattleOutcomeView) } },
            { "settlementMemberLevels", new[] { typeof(BattleOutcomeView) } },
            { "statistics", new[] { typeof(BattleOutcomeView) } },
            { "statisticsText", new[] { typeof(BattleOutcomeView) } },
            { "statisticsButtons", new[] { typeof(BattleOutcomeView) } },
            { "statisticsClose", new[] { typeof(BattleOutcomeView) } },
            { "clearTask", new[] { typeof(BattleOutcomeView) } },
            { "questRibbon", new[] { typeof(BattleOutcomeView) } },
            { "questBadge", new[] { typeof(BattleOutcomeView) } },
            { "questIcon", new[] { typeof(BattleOutcomeView) } },
            { "questCheck", new[] { typeof(BattleOutcomeView) } },
            { "outcomeBackdrop", new[] { typeof(BattleOutcomeView) } },
            { "rewardCaption", new[] { typeof(BattleOutcomeView) } },
            { "rewardCards", new[] { typeof(BattleOutcomeView) } },
            { "rewardIcons", new[] { typeof(BattleOutcomeView) } },
            { "rewardQuantities", new[] { typeof(BattleOutcomeView) } },
            { "rewardIconKeys", new[] { typeof(BattleOutcomeView) } },
            { "rewardIconSprites", new[] { typeof(BattleOutcomeView) } },
            { "resultProfessionTexts", new[] { typeof(BattleOutcomeView) } },
        };
    }

}
