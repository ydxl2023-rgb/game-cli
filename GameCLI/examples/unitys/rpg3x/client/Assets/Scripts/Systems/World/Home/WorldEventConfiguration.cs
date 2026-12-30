using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;
using Oathx.Battle.Render;

/// <summary>Converts authored tables into detached world event and spawn definitions.</summary>
public static class WorldEventConfiguration
{
    /// <summary>Translate the equipped animation controller into a logical weapon requirement.</summary>
    /// <param name="controller">Resolved equipped controller path.</param>
    /// <returns>The weapon form used by skill conditions.</returns>
    public static SkillCastCondition ResolveWeaponCondition(string controller)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(controller);
        if (name.IndexOf("MagicWand", StringComparison.OrdinalIgnoreCase) >= 0)
            return SkillCastCondition.Staff;
        if (name.IndexOf("SwordShield", StringComparison.OrdinalIgnoreCase) >= 0)
            return SkillCastCondition.SwordShield;
        if (name.IndexOf("Bow", StringComparison.OrdinalIgnoreCase) >= 0)
            return SkillCastCondition.Bow;
        if (name.IndexOf("TwoHand", StringComparison.OrdinalIgnoreCase) >= 0)
            return SkillCastCondition.TwoHand;
        if (name.IndexOf("Dual", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("DoubleSword", StringComparison.OrdinalIgnoreCase) >= 0)
            return SkillCastCondition.Dual;

        return SkillCastCondition.Any;
    }

    /// <summary>Resolve events assigned to the selected world.</summary>
    /// <param name="worldId">World configuration identity.</param>
    /// <returns>Stable event definitions.</returns>
    public static WorldEventConfigure[] BuildEvents(int worldId)
    {
        return Config.Excel.worldEventConfig.Values.Where(value => value.WorldId == worldId)
            .OrderBy(value => value.ID).Select(value => new WorldEventConfigure
            {
                id = value.ID,
                worldId = value.WorldId,
                year = value.Year,
                month = value.Month,
                day = value.Day,
                season = value.Season,
                hour = value.Hour,
                minute = value.Minute,
                repeat = (WorldEventRepeat)value.Repeat,
                condition = value.Condition,
                action = value.Action,
                args = value.Args
            }).ToArray();
    }

    /// <summary>Resolve spawn definitions and original character properties.</summary>
    /// <param name="template">Prepared character presentation lookup.</param>
    /// <returns>Deterministic spawn groups.</returns>
    public static WorldSpawnConfigure[] BuildSpawnGroups(Func<int, ActorShape> template)
    {
        var groups = new List<WorldSpawnConfigure>();
        foreach (var value in Config.Excel.worldSpawnConfig.Values.OrderBy(value => value.ID))
        {
            if (value.Count <= 0 || value.CampId <= 0 || value.Spacing <= 0)
                throw new InvalidOperationException("Invalid world spawn group: " + value.ID);

            if (value.CharacterIds.Count == 0 || value.CharacterIds.Distinct().Count() != value.CharacterIds.Count)
                throw new InvalidOperationException("Spawn candidates must be nonempty and unique: " + value.ID);

            var candidates = new List<WorldSpawnCandidate>();
            foreach (int characterId in value.CharacterIds)
            {
                var unit = new ConfiguredMonster(characterId);
                try
                {
                    candidates.Add(BuildCombatant(unit, template(characterId)));
                }
                finally
                {
                    unit.Destroy();
                }
            }

            groups.Add(new WorldSpawnConfigure
            {
                id = value.ID,
                targetBuildingId = value.TargetBuildingId,
                candidates = candidates,
                count = value.Count,
                campId = value.CampId,
                position = new F64Vector3D(ToFixed(value.X), f64.Zero, ToFixed(value.Z)),
                points = JsonConvert.DeserializeObject<float[][]>(value.Points)
                    .Select(point => new F64Vector3D(ToFixed(point[0]), f64.Zero, ToFixed(point[1]))).ToArray(),
                spacing = ToFixed(value.Spacing)
            });
        }

        return groups.ToArray();
    }

    /// <summary>Resolve the original appearance using the existing equipment rules.</summary>
    /// <param name="characterId">Original character definition.</param>
    /// <returns>Detached presentation description.</returns>
    public static UnitAvatar BuildAvatar(int characterId)
    {
        var character = Config.Excel.characterConfig[characterId];

        var avatar = new UnitAvatar
        {
            skeleton = character.Skeleton,
            overrideController = character.OverrideController,
            scale = character.MissingFields.Split(',').Contains("Scale") ? 1 : character.Scale,
            shadow = character.Shadow,
            dissolve = string.IsNullOrEmpty(character.Dissolve) ? null
                : "Assets/Data/Resources/" + character.Dissolve + ".mat"
        };

        foreach (var item in character.Equips.Select(id => Config.Excel.itemConfig[id])
            .OrderBy(value => value.PartType))
        {
            if ((item.PartType == UnitEquipmentParts.weapon || item.PartType == UnitEquipmentParts.assistant)
                && !string.IsNullOrEmpty(item.OverrideController))
            {
                avatar.overrideController = item.OverrideController;
                avatar.armed = true;
            }

            var elements = JsonConvert.DeserializeObject<string[]>(item.Elements);
            if (item.BoneNogPoint == 0)
                avatar.elements.AddRange(elements);
            else
            {
                if (!avatar.attachments.TryGetValue(item.BoneNogPoint, out var attachments))
                {
                    attachments = new List<string>();
                    avatar.attachments.Add(item.BoneNogPoint, attachments);
                }

                attachments.AddRange(elements);
            }
        }

        return avatar;
    }

    /// <summary>Resolve the same damage metadata for manually and automatically controlled actors.</summary>
    /// <param name="id">Original skill identity.</param>
    /// <param name="level">Learned rank.</param>
    /// <param name="timeline">Logical animation timing.</param>
    /// <param name="catalog">Loaded projectile metadata.</param>
    /// <returns>Detached skill rules.</returns>
    public static WorldSkillConfigure BuildSkill(int id, int level, SkillTimeline timeline,
        BattlePresentationCatalog catalog)
    {
        var definition = Config.Excel.skillConfig[id];
        var attributes = Config.Excel.skillAttrConfig[definition.Attr * 100 + level];
        var environment = HomeEnvironmentSkill.Read(id);
        if (environment != null)
        {
            var duration = f64.FromFloat(environment.duration);
            timeline = new SkillTimeline(duration, new[]
            {
                new SkillFrameEvent(duration, SkillEventKind.Hit, 0)
            });
        }

        var stages = BattleEffectConfiguration.BuildSkill(attributes);
        BattleEffectConfiguration.BindProjectiles(stages.momentarys, catalog.projectiles);
        BattleEffectConfiguration.BindProjectiles(stages.frameEffects, catalog.projectiles);
        BattleEffectConfiguration.BindProjectiles(stages.effects, catalog.projectiles);

        var price = SkillPrice(attributes.Cost);

        return new WorldSkillConfigure
        {
            skill = new ActorSkill
            {
                skillId = id,
                level = level,
                animation = definition.Clip,
                autoCast = definition.AutoCast != 0,
                castMode = (SkillCastMode)Enum.Parse(typeof(SkillCastMode), definition.CastMode),
                targetMode = (SkillTargetMode)Enum.Parse(typeof(SkillTargetMode), definition.TargetMode),
                castCondition = string.IsNullOrEmpty(definition.CastCondition) ? SkillCastCondition.Any
                    : (SkillCastCondition)Enum.Parse(typeof(SkillCastCondition), definition.CastCondition),
                isEnabled = true,
                isPassive = !string.IsNullOrEmpty(attributes.Passives) && attributes.Passives != "[]",
                cooldown = ToFixed(attributes.cd),
                minDistance = ToFixed(attributes.MinCastDistance),
                maxDistance = ToFixed(attributes.MaxCastDistance),
                timeline = timeline
            },
            openerOnly = definition.OpenerOnly != 0,
            rescueCast = definition.RescueCast != 0,
            guardThreat = attributes.GuardThreat,
            leadAttack = attributes.LeadAttack,
            checkType = attributes.CheckType,
            angle = ToFixed(attributes.Angle),
            checkCount = attributes.CheckCount,
            targetType = attributes.Target,
            priority = definition.Priority,
            skillType = definition.Type,
            effects = stages,
            damageRate = ToFixed(attributes.DamageRate),
            manaRate = price.rate,
            pool = price.pool,
            cost = price.cost,
            passives = Newtonsoft.Json.Linq.JArray.Parse(
                string.IsNullOrEmpty(attributes.Passives) ? "[]" : attributes.Passives),
            value = BattleEffectConfiguration.Formula(
                Newtonsoft.Json.Linq.JToken.FromObject(attributes.Value ?? "0"))
        };
    }

    /// <summary>Resolve the character AI row or the configured default row.</summary>
    /// <param name="characterId">Original character identity.</param>
    /// <returns>Authored AI settings shared by hero and monster setup.</returns>
    public static Config.AI GetAI(int characterId)
    {
        var reference = Config.Excel.characterConfig[characterId].AI;
        int id = string.IsNullOrWhiteSpace(reference) ? 0 : int.Parse(reference, CultureInfo.InvariantCulture);
        var ai = id == 0 ? Config.Excel.aIConfig.Values.OrderBy(row => row.ID).First() : Config.Excel.aIConfig[id];

        return ai;
    }

    /// <summary>Read the rescue rotation on the main thread before starting the simulation.</summary>
    public static GuardPolicy GetGuard(int characterId)
    {
        var policy = GetAI(characterId).GuardPolicy;

        return string.IsNullOrEmpty(policy) ? null : JsonConvert.DeserializeObject<GuardPolicy>(policy);
    }

    /// <summary>Detach actor data for both recruited heroes and invasion templates.</summary>
    /// <param name="unit">Persistent hero or temporary invasion unit.</param>
    /// <param name="shape">Prepared matching appearance.</param>
    /// <returns>World-owned properties and combat rules.</returns>
    public static WorldSpawnCandidate BuildCombatant(UnitEntity unit, ActorShape shape)
    {
        int characterId = unit.configurationId;
        var ai = GetAI(characterId);
        var character = Config.Excel.characterConfig[characterId];

        return new WorldSpawnCandidate
        {
            characterId = characterId,
            bodyRadius = ToFixed(character.BodyRadius),
            power = character.ProfessionType switch
            {
                1 => BattlePower.Rage,
                4 => BattlePower.Energy,
                _ => BattlePower.Mana
            },
            boss = character.Healthbar?.EndsWith("/BossHealthBar", System.StringComparison.OrdinalIgnoreCase) == true,
            equipDuration = ToFixed(shape.equipDuration),
            weaponCondition = ResolveWeaponCondition(BuildAvatar(characterId).overrideController),
            canBlock = Config.Excel.characterConfig[characterId].Equips
                .Any(id => Config.Excel.itemConfig[id].PartSubType == UnitEquipmentParts.shield),
            hitTimeline = shape.hitTimeline,
            skills = BuildSkills(unit, shape),
            thinkTime = ToFixed(ai.ThinkTime[0]),
            protectPriority = ai.ProtectPriority,
            rangedThreat = ai.RangedThreat != 0,
            eliteThreat = ai.EliteThreat != 0,
            detectionRadius = ToFixed(ai.DetectionRadius),
            followRadius = ToFixed(ai.FollowRadius),
            assistEnabled = ai.AssistEnable != 0,
            assistRadius = ToFixed(ai.AssistRadius),
            assistDuration = ToFixed(ai.AssistDuration),
            properties = Enum.GetValues(typeof(UnitProperty)).Cast<UnitProperty>()
                .ToDictionary(property => (int)property, property => ToFixed(unit.GetPropertyValue(property)))
        };
    }

    /// <summary>Prepare original skills with the matching weapon timelines.</summary>
    /// <param name="unit">Source of learned skill ranks.</param>
    /// <param name="shape">Fully prepared character appearance.</param>
    /// <returns>Detached skills and effects.</returns>
    private static WorldSkillConfigure[] BuildSkills(UnitEntity unit, ActorShape shape)
    {
        var hero = unit as HeroEntity;
        var skills = Config.Excel.characterConfig[unit.configurationId].Skills;

        if (hero != null && TalentRules.CompanionTree(unit.configurationId))
        {
            var catalog = skills.Select(CreateSkill).ToList();
            foreach (int talent in hero.GetTalentSlots().Values)
            {
                var rank = Config.Excel.talentAttrConfig[Config.Excel.talentConfig[talent].AttrId * 100 + 1];
                foreach (var operation in Newtonsoft.Json.Linq.JArray.Parse(rank.Effects))
                {
                    if ((string)operation[0] != "AddSkill")
                        continue;

                    var entry = CreateSkill((int)operation[1]);
                    entry.unlockTalent = talent;
                    entry.skill.isEnabled = false;
                    catalog.Add(entry);
                }
            }

            return catalog.ToArray();
        }

        // Guard reactions are encounter skills and do not change saved hero skill lists.
        if (hero != null && skills.Contains(HomeVirtualWorld.chargeSkillId))
            return skills.Concat(new[] { HomeVirtualWorld.interveneId, HomeVirtualWorld.tauntId })
                .Select(CreateSkill).ToArray();

        return skills.Select(CreateSkill).ToArray();

        WorldSkillConfigure CreateSkill(int id)
        {
            int level = hero != null && hero.TryGetSkill(id, out var learned) ? learned.level : 1;
            var clip = Config.Excel.skillConfig[id].Clip;
            if (string.IsNullOrEmpty(clip))
                return BuildSkill(id, level, null, shape.battlePresentation);

            var authored = shape.skillPresentations.Single(value => value.animation == clip);
            var timeline = new SkillTimeline(ToFixed(authored.duration), authored.events.Select(value =>
                new SkillFrameEvent(ToFixed(value.time), value.kind, value.dataId, value.checkType)));

            return BuildSkill(id, level, timeline, shape.battlePresentation);
        }
    }

    /// <summary>Initializes monster attributes using the shared original unit rules.</summary>
    private sealed class ConfiguredMonster : UnitEntity
    {
        /// <summary>Configured starting level.</summary>
        public override int level
        {
            get
            {
                return 1;
            }
        }

        /// <summary>Resolve level-one properties without hero progression.</summary>
        /// <param name="characterId">Monster character definition.</param>
        public ConfiguredMonster(int characterId) : base(characterId, characterId)
        {
            attrs = CreateProperties(1, 0);
        }
    }

    /// <summary>Quantize configuration numbers at the application boundary.</summary>
    /// <param name="value">Authored number.</param>
    /// <returns>Deterministic fixed-point number.</returns>
    private static (BattlePower pool, f64 cost, f64 rate) SkillPrice(string cost)
    {
        if (string.IsNullOrEmpty(cost))
            return default;

        foreach (var entry in Newtonsoft.Json.Linq.JArray.Parse(cost))
        {
            if ((string)entry[0] != "Attr")
                continue;

            var pool = (BattlePower)(int)entry[1];
            var formula = (string)entry[2];
            if (pool == BattlePower.Mana && formula.StartsWith("return <MAXMP> * ", System.StringComparison.Ordinal))
                return (pool, f64.Zero, ExpressionFixed.Parse(formula.Substring(formula.IndexOf('*') + 1).Trim()));

            if (pool == BattlePower.Rage || pool == BattlePower.Energy)
                return (pool, ExpressionFixed.Parse(formula.Substring("return ".Length)), f64.Zero);
        }

        return default;
    }

    private static f64 ToFixed(double value)
    {
        return ExpressionFixed.Parse(value.ToString("R", CultureInfo.InvariantCulture));
    }
}

