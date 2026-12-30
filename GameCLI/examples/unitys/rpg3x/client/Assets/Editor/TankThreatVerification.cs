using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using UnityEditor;
using UnityEngine;

/// <summary>Exercises the actual party AI and threat code in an isolated in-memory world.</summary>
[InitializeOnLoad]
public static class TankThreatVerification
{
    /// <summary>Explicit verification request; no user scene or save is opened.</summary>
    private const string marker = "Library/TankThreatVerification.request";

    /// <summary>Evidence path outside Assets.</summary>
    private const string output = "../runs/20261229-tank-threat/combat-validation.json";

    /// <summary>Reflection is restricted to the production simulation under test.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Register an explicit isolated test request.</summary>
    static TankThreatVerification()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Run real AI selection, landed-hit, threat pulse and cleanup checks.</summary>
    public static void Run()
    {
        var world = new HomeVirtualWorld();
        var policyText = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/AIConfig.bytes"))
            ["data"]["10001"]["GuardPolicy"];
        var policy = JsonConvert.DeserializeObject<GuardPolicy>(policyText);

        var setting = new PartyVirtualWorldConfigure
        {
            fightId = 987654,
            deltaTime = f64.Ratio(1, 20),
            guard = policy,
            threatSwitch = new ThreatSwitchPolicy { meleePercent = 110, rangedPercent = 130 },
            detectionRadius = f64.FromInt(30),
            properties = new Dictionary<int, f64>(),
            speed = f64.FromInt(3)
        };

        typeof(VirtualWorld).GetProperty("configure", flags).SetValue(world, setting);
        Set(world, "actorId", 1);
        Set(world, "campId", 1);
        Set(world, "playerWeapon", SkillCastCondition.SwordShield);
        var controlType = typeof(PartyVirtualWorld).GetNestedType("MonsterControl", BindingFlags.NonPublic);
        var actors = new List<XActor>();
        for (var id = 1; id <= 3; id++)
            actors.Add(new MasterActor(id, 1));
        for (var id = 10; id <= 14; id++)
            actors.Add(new XActor(id, 2));
        foreach (var unit in actors)
        {
            foreach (UnitProperty property in Enum.GetValues(typeof(UnitProperty)))
                unit.AddProperty((int)property, f64.Zero);
            Call(world, "InstallPower", unit);
            unit.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(1000000));
            unit.SetPropertyBaseValue((int)UnitProperty.MaxHp, f64.FromInt(1000000));
            unit.SetPropertyBaseValue((int)UnitProperty.Attack, f64.FromInt(100));
            unit.SetPropertyBaseValue((int)UnitProperty.HitRate, f64.FromInt(100));
            unit.SetPropertyBaseValue((int)UnitProperty.Level, f64.One);
            unit.RebuildRelations(actors);
            Get<IDictionary>(world, "actors").Add(unit.actorId, unit);
            Get<IDictionary>(world, "positions").Add(unit.actorId,
                new F64Vector3D(f64.FromInt(unit.actorId == 14 ? 25 : unit.actorId >= 10 ? unit.actorId - 9 : 0),
                    f64.Zero, f64.Zero));
        }
        var tank = actors.Single(unit => unit.actorId == 1);
        var ally = actors.Single(unit => unit.actorId == 3);
        var enemies = actors.Where(unit => unit.actorId >= 10).ToArray();

        var skill = new ActorSkill
        {
            skillId = 11001,
            level = 1,
            ownerActorId = tank.actorId,
            isEnabled = true,
            autoCast = true,
            maxDistance = f64.FromInt(4),
            timeline = new SkillTimeline(f64.One,
                new[] { new SkillFrameEvent(f64.Ratio(1, 10), SkillEventKind.Hit, 1) })
        };

        tank.AddSkill(skill);

        var definition = new WorldSkillConfigure
        {
            skill = skill,
            skillType = 1,
            targetType = 1,
            damageRate = f64.FromInt(100),
            value = "0",
            passives = new JArray(),
            effects = new BattleSkillEffects
            {
                momentarys = Array.Empty<BattleEffectDefinition>(),
                frameEffects = Array.Empty<BattleEffectDefinition>(),
                effects = Array.Empty<BattleEffectDefinition>()
            }
        };

        setting.skills.Add(skill.skillId, definition);
        Call(world, "InstallBattleEffects", setting);
        Set(world, "damageRandom", new BattleDamageRandom(42));
        var controls = Get<IDictionary>(world, "monsterControls");
        foreach (var unit in actors.Where(unit => unit != tank))
        {
            var candidate = new WorldSpawnCandidate
            {
                detectionRadius = f64.FromInt(30),
                skills = new[] { definition },
                rangedThreat = unit == ally,
                weaponCondition = unit.actorId == 2 ? SkillCastCondition.SwordShield : SkillCastCondition.Staff
            };

            var control = Activator.CreateInstance(controlType, flags, null,
                new object[] { world, unit, candidate }, null);
            controls.Add(unit.actorId, control);
            if (unit.campId == 2)
                Get<IDictionary>(world, "monsters").Add(unit.actorId, 28016);
        }
        var primary = Activator.CreateInstance(controlType, flags, null, new object[] { world, tank, null }, null);
        var contact = Get<IDictionary>(world, "combatUntil");
        contact[tank.actorId] = 10000L;
        foreach (var enemy in enemies.Where(unit => unit.actorId != 13))
        {
            contact[enemy.actorId] = 10000L;
            Call(controls[enemy.actorId], "AddHatred", ally, f64.FromInt(1000000));
            Get<IDictionary>(world, "monsterTargets")[enemy.actorId] = ally;
        }
        var checks = new List<string>();
        var sequence = new List<int>();
        for (var index = 0; index < 3; index++)
        {
            Require((bool)Call(primary, "Select"), "Tank AI selected an offensive action");
            var target = (IActor)Get<IDictionary>(world, "monsterTargets")[tank.actorId];
            Require(target.actorId >= 10 && target.actorId <= 12 && !sequence.Contains(target.actorId),
                "Every engaged enemy is hit before any repeat; ambient and distant enemies stay excluded");
            sequence.Add(target.actorId);
            Call(world, "ApplyDamage", tank, target, definition, 0L, default(SkillFrameEvent), 1, 0);
            Require(Mark(world, target, tank, policy) != null, "An actual landed damage event created its buff");
            Require(Call(controls[target.actorId], "GetPriorityTarget") == tank,
                "Initial mark beat a million-threat rival and the 110 percent switch threshold");
        }
        checks.Add("Actual MonsterControl.Select and ApplyDamage covered three enemies without repeating");
        checks.Add("Untouched ambient target and out-of-radius engaged target were excluded");
        checks.Add("Initial contact established a real buff and cleared threat-switch hysteresis");
        // Keep this isolated encounter active while advancing actual fixed-point frame times.
        contact[tank.actorId] = 10000L;
        foreach (var enemy in enemies.Take(3))
        {
            Call(controls[enemy.actorId], "AddHatred", ally, f64.FromInt(100000000));
            Get<IDictionary>(world, "monsterTargets")[enemy.actorId] = ally;
        }
        for (var tick = 1; tick <= 241; tick++)
        {
            typeof(VirtualWorld).GetProperty("currentTick", flags).SetValue(world, (long)tick);
            Call(world, "UpdateTraining", setting.deltaTime);
            if (tick > 1 && tick % 20 == 1)
            {
                foreach (var enemy in enemies.Take(3))
                    Require(Call(controls[enemy.actorId], "GetPriorityTarget") == tank,
                        "Periodic marks recovered all targets despite a large competing threat spike");
            }
        }
        Require(enemies.Take(3).All(enemy => Mark(world, enemy, tank, policy) != null),
            "All marks renewed beyond their eight-second nominal lifetime during combat");
        checks.Add("All three enemies retained the tank for twelve threat pulses beyond nominal buff lifetime");
        contact[13] = 10000L;
        Call(controls[13], "AddHatred", ally, f64.FromInt(2000000));
        Get<IDictionary>(world, "monsterTargets")[13] = ally;
        Set(controls[13], "boss", true);
        Require((bool)Call(primary, "Select"), "Late encounter join selected an attack");
        Require(((IActor)Get<IDictionary>(world, "monsterTargets")[tank.actorId]).actorId == 13,
            "A newly engaged enemy outranked all already marked opponents");
        Call(world, "ApplyDamage", tank, enemies[3], definition, 0L, default(SkillFrameEvent), 1, 0);
        Require(Call(controls[13], "GetPriorityTarget") == tank, "Boss gained ordinary threat without a forced taunt");
        checks.Add("A late joining enemy was covered first; boss threat used the ordinary threat table");
        var mark = Mark(world, enemies[0], tank, policy);
        Call(world, "EndTalent", mark);
        tank.SetPropertyBaseValue((int)UnitProperty.HitRate, -f64.One);
        Call(world, "ApplyDamage", tank, enemies[0], definition, 0L, default(SkillFrameEvent), 1, 0);
        Require(Mark(world, enemies[0], tank, policy) == null, "Missed hits do not mark a target as covered");
        tank.SetPropertyBaseValue((int)UnitProperty.HitRate, f64.FromInt(100));
        Call(world, "MarkGuardContact", tank, enemies[0]);
        Call(world, "MarkGuardContact", tank, enemies[0]);
        Require(Get<IList>(world, "talentBuffs").Cast<TalentBuff>()
            .Count(item => item.ownerActorId == enemies[0].actorId && item.casterActorId == tank.actorId) == 1,
            "Repeated contact does not duplicate the source-specific buff");
        checks.Add("Missed hits stay uncovered and repeated landed hits do not stack duplicate marks");
        Get<IDictionary>(world, "positions")[enemies[0].actorId] = new F64Vector3D(f64.FromInt(25), f64.Zero, f64.Zero);
        Call(world, "UpdateTraining", f64.One);
        Require(Mark(world, enemies[0], tank, policy) == null, "Out-of-radius marks ended");
        Set(world, "playerWeapon", SkillCastCondition.TwoHand);
        Call(world, "UpdateTraining", f64.One);
        Require(enemies.Take(3).All(enemy => Mark(world, enemy, tank, policy) == null), "Weapon changes removed marks");
        Set(world, "playerWeapon", SkillCastCondition.SwordShield);
        Call(world, "MarkGuardContact", tank, enemies[1]);
        contact[tank.actorId] = 0L;
        Call(world, "UpdateTraining", f64.One);
        Require(Mark(world, enemies[1], tank, policy) == null, "Leaving combat removed marks");
        contact[tank.actorId] = 10000L;
        Call(world, "MarkGuardContact", tank, enemies[1]);
        tank.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
        Call(world, "UpdateTraining", f64.One);
        Require(Mark(world, enemies[1], tank, policy) == null, "Tank death removed marks");
        checks.Add("Distance, weapon change, combat end and tank death all removed the effect");
        tank.SetPropertyBaseValue((int)UnitProperty.Hp, f64.FromInt(1000000));
        Set(world, "playerWeapon", SkillCastCondition.TwoHand);
        Require(Call(world, "GuardOpponent", tank) == null, "Damage stance did not use tank coverage");
        Set(controls[2], "isDefender", true);
        var companion = actors.Single(unit => unit.actorId == 2);
        contact[2] = 10000L;
        var companionSkill = skill.Copy();
        companionSkill.ownerActorId = 2;
        companion.AddSkill(companionSkill);
        Require((bool)Call(controls[2], "Select"), "Shield companion used the same tank rotation");
        var companionTarget = (IActor)Get<IDictionary>(world, "monsterTargets")[2];
        Call(world, "MarkGuardContact", companion, companionTarget);
        Require(Mark(world, companionTarget, companion, policy) != null, "Companion mark retained its own caster");
        Call(world, "UpdateTraining", f64.One);
        Require(Call(controls[companionTarget.actorId], "GetPriorityTarget") == companion,
            "Shield companion maintained its own threat rather than redirecting to the chief");
        checks.Add("Damage stance stayed unchanged and shield companions used source-specific tank coverage");
        File.WriteAllText(output, JsonConvert.SerializeObject(new
        {
            passed = true, sequence, checks, buffId = policy.markBuff, pulseMilliseconds = policy.markIntervalMs,
            threatAttackMultiplier = policy.markLeadAttack, fixedSteps = 241, isolated = true, userSaveModified = false
        }, Formatting.Indented));
    }

    /// <summary>Run only explicit edit-mode requests.</summary>
    private static void Check()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(marker))
            return;
        File.Delete(marker);
        try
        {
            Run();
        }
        catch (Exception error)
        {
            File.WriteAllText(output, JsonConvert.SerializeObject(new { passed = false, error = error.ToString() },
                Formatting.Indented));
            Debug.LogException(error);
        }
    }

    /// <summary>Read a source-specific production buff.</summary>
    /// <param name="world">Isolated production simulation.</param>
    /// <param name="enemy">Buff recipient.</param>
    /// <param name="tank">Original caster.</param>
    /// <param name="policy">Authored mark identity.</param>
    /// <returns>Active matching mark or null.</returns>
    private static TalentBuff Mark(PartyVirtualWorld world, IActor enemy, IActor tank, GuardPolicy policy)
    {
        return (TalentBuff)Call(world, "Aura", enemy, policy.markBuff, tank);
    }

    /// <summary>Fail at the first broken combat invariant.</summary>
    /// <param name="condition">Expected invariant.</param>
    /// <param name="message">Failure detail.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    /// <summary>Invoke the actual simulation method under test.</summary>
    /// <param name="target">Production instance.</param>
    /// <param name="name">Production method name.</param>
    /// <param name="arguments">Method arguments.</param>
    /// <returns>Actual production return value.</returns>
    private static object Call(object target, string name, params object[] arguments)
    {
        var type = target.GetType();
        while (type != null)
        {
            var method = type.GetMethods(flags | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .SingleOrDefault(item => item.Name == name && item.GetParameters().Length == arguments.Length);
            if (method != null)
                return method.Invoke(target, arguments);
            type = type.BaseType;
        }

        throw new MissingMethodException(name);
    }

    /// <summary>Read an existing field without adding test hooks to runtime code.</summary>
    /// <param name="target">Production instance.</param>
    /// <param name="name">Existing field name.</param>
    /// <returns>Existing field value.</returns>
    private static T Get<T>(object target, string name)
    {
        return (T)Field(target.GetType(), name).GetValue(target);
    }

    /// <summary>Configure an isolated simulation fixture.</summary>
    /// <param name="target">Production instance.</param>
    /// <param name="name">Existing field name.</param>
    /// <param name="value">Fixture value.</param>
    private static void Set(object target, string name, object value)
    {
        Field(target.GetType(), name).SetValue(target, value);
    }

    /// <summary>Resolve private base fields owned by the actual simulation.</summary>
    /// <param name="type">Production type to inspect.</param>
    /// <param name="name">Existing field name.</param>
    /// <returns>Matching field metadata.</returns>
    private static FieldInfo Field(Type type, string name)
    {
        while (type != null)
        {
            var field = type.GetField(name, flags | BindingFlags.DeclaredOnly);
            if (field != null)
                return field;
            type = type.BaseType;
        }

        throw new MissingFieldException(name);
    }
}
