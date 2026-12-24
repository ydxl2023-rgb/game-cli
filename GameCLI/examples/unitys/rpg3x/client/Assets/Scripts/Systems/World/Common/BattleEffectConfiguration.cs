using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Config;
using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using Oathx.Expression;

/// <summary>
/// Translate legacy table commands once before passing definitions into simulation.
/// </summary>
public static class BattleEffectConfiguration
{
    /// <summary>Original property symbols used by authored formulas.</summary>
    private static readonly Dictionary<string, int> propertyIds = new Dictionary<string, int>
    {
        { "MONEY", 1 },
        { "COIN", 2 },
        { "DIAMOND", 3 },
        { "VIP", 4 },
        { "POWER", 523 },
        { "SCORE", 6 },
        { "LV", 8 },
        { "PID", 9 },
        { "WEAPON", 10 },
        { "AI", 11 },
        { "WALK", 501 },
        { "SPEED", 502 },
        { "ANGULARSPEED", 503 },
        { "STRENGTH", 504 },
        { "AGILITY", 505 },
        { "WIT", 506 },
        { "STAMINA", 507 },
        { "SPIRIT", 508 },
        { "HITRATE", 509 },
        { "DODGERATE", 510 },
        { "BLOCKRATE", 511 },
        { "LIGHT", 512 },
        { "FIRE", 513 },
        { "ICE", 514 },
        { "DARK", 515 },
        { "CRITICALRATE", 516 },
        { "CRITICALSTRIKERATE", 517 },
        { "HPRECOVER", 518 },
        { "MPRECOVER", 519 },
        { "MAXHP", 520 },
        { "MAXMP", 521 },
        { "MAXEXP", 522 },
        { "ATTACK", 524 },
        { "DEFENSE", 525 },
        { "MAXSPEED", 526 },
        { "SHIELD", 527 },
        { "LIGHTRES", 528 },
        { "ICERES", 529 },
        { "DARKRES", 530 },
        { "FIRERES", 531 },
        { "DAMAGE2MP", 532 },
        { "ATTACKSPEED", 533 },
        { "SUCKHP", 534 },
        { "SUCKMP", 535 },
        { "THORNS", 536 },
        { "LUCKY", 537 },
        { "HP5RATE", 538 },
        { "MP5RATE", 539 },
        { "CD", 540 },
        { "MAXCASTDIST", 541 },
        { "MINCASTDIST", 542 },
        { "SKILLDAMAGE", 543 },
        { "SKILLVALUE", 544 },
        { "INCREASEDMG", 545 },
        { "MITIGATIONDMG", 546 },
        { "HP", 50 },
        { "MP", 52 },
        { "HATRED", 53 },
        { "EXP", 54 },
        { "MURDERER", 55 },
        { "TALENT", 56 },
        { "DAMAGE", 57 },
        { "HEAL", 58 }
    };

    /// <summary>
    /// Parse an effect column without retaining JSON in battle definitions.
    /// </summary>
    /// <param name="json">Original JSON command array, or an empty column.</param>
    /// <returns>Caller-owned typed commands.</returns>
    public static IReadOnlyList<BattleEffectDefinition> Parse(string json)
    {
        if (string.IsNullOrEmpty(json))
            return Array.Empty<BattleEffectDefinition>();

        return ParseCommands(JArray.Parse(json));
    }

    /// <summary>Use the normal effect parser and buff duration for each task navigation command.</summary>
    public static IReadOnlyList<BattleEffectDefinition> Navigation(TaskAction[] actions)
    {
        return actions.Select(step => ParseCommand(new JArray(step.action, step.buffId))).ToArray();
    }

    /// <summary>Resolve immediate commands for an exact configured skill rank.</summary>
    /// <param name="skillId">Skill group identifier.</param>
    /// <param name="level">Learned rank.</param>
    /// <returns>Commands run when casting starts.</returns>
    public static IReadOnlyList<BattleEffectDefinition> GetSkillMomentarys(int skillId, int level)
    {
        return Parse(Excel.propSkillAttrById(skillId * 100 + level).Momentarys);
    }

    /// <summary>Resolve commands executed at the authored attack frame.</summary>
    /// <param name="skillId">Skill group identifier.</param>
    /// <param name="level">Learned rank.</param>
    /// <returns>Frame commands, including projectiles and chains.</returns>
    public static IReadOnlyList<BattleEffectDefinition> GetSkillFrameEffects(int skillId, int level)
    {
        return Parse(Excel.propSkillAttrById(skillId * 100 + level).FrameEffects);
    }

    /// <summary>Resolve commands executed on the affected recipient.</summary>
    /// <param name="skillId">Skill group identifier.</param>
    /// <param name="level">Learned rank.</param>
    /// <returns>Post-hit commands.</returns>
    public static IReadOnlyList<BattleEffectDefinition> GetSkillEffects(int skillId, int level)
    {
        return Parse(Excel.propSkillAttrById(skillId * 100 + level).Effects);
    }

    /// <summary>Create a buff from its authored lifetime, stacking and effect fields.</summary>
    /// <param name="id">Buff configuration identifier.</param>
    /// <returns>Resolved buff definition.</returns>
    public static BattleBuffDefinition CreateBuff(int id)
    {
        var row = Excel.propBuffById(id);

        return new BattleBuffDefinition
        {
            id = row.ID,
            groupId = row.GroupId,
            groupType = row.GroupType,
            combineType = row.CombineType,
            duration = f64.FromInt(row.Duration),
            maxStackCount = row.Layer,
            skin = row.Skin,
            acquireSfx = string.IsNullOrEmpty(row.AcquireSfx)
                ? Array.Empty<string>() : JArray.Parse(row.AcquireSfx).Values<string>().ToArray(),
            vanishSfx = row.VanishSfx,
            effects = Parse(row.Effects)
        };
    }

    /// <summary>Resolve all buff definitions before the world enters simulation.</summary>
    /// <returns>Definitions indexed by authored buff identifier.</returns>
    public static IReadOnlyDictionary<int, BattleBuffDefinition> BuildBuffs()
    {
        return Excel.buffConfig.Keys.ToDictionary(id => id, CreateBuff);
    }

    /// <summary>Resolve the three execution stages of an exact configured skill rank.</summary>
    /// <param name="row">Skill rank selected by the caller.</param>
    /// <returns>Pure data consumed by the virtual world.</returns>
    public static BattleSkillEffects BuildSkill(SkillAttr row)
    {
        return new BattleSkillEffects
        {
            momentarys = Parse(row.Momentarys),
            frameEffects = Parse(row.FrameEffects),
            effects = Parse(row.Effects)
        };
    }

    /// <summary>Install original prefab speeds after resources have been resolved.</summary>
    /// <param name="effects">Resolved commands, including nested timers and conditions.</param>
    /// <param name="speeds">Original projectile speeds indexed by configured resource path.</param>
    /// <param name="lifetimes">Original projectile lifetimes, when supplied by the resource catalog.</param>
    public static void BindProjectileSpeeds(IReadOnlyList<BattleEffectDefinition> effects,
        IReadOnlyDictionary<string, f64> speeds, IReadOnlyDictionary<string, f64> lifetimes = null)
    {
        foreach (var effect in effects)
        {
            if (effect.kind == BattleEffectKind.Bullet)
            {
                if ((effect.projectileOverrides & 32) == 0)
                    effect.speed = speeds[effect.path];
                if (lifetimes != null && (effect.projectileOverrides & 64) == 0)
                    effect.duration = lifetimes[effect.path];
            }

            BindProjectileSpeeds(effect.effects, speeds, lifetimes);
        }
    }

    /// <summary>Bind original projectile metadata while retaining explicit command options.</summary>
    /// <param name="effects">Commands and their nested effects.</param>
    /// <param name="projectiles">Original serialized prefab settings.</param>
    public static void BindProjectiles(IReadOnlyList<BattleEffectDefinition> effects,
        IReadOnlyDictionary<string, BattleProjectileDefinition> projectiles)
    {
        foreach (var effect in effects)
        {
            if (effect.kind == BattleEffectKind.Bullet)
            {
                var value = projectiles[effect.path];
                if ((effect.projectileOverrides & 1) == 0)
                    effect.trajectory = value.gravity == 0 ? BattleProjectileTrajectory.Straight
                        : BattleProjectileTrajectory.Parabolic;
                if ((effect.projectileOverrides & 2) == 0)
                    effect.trackTarget = value.trace;
                if ((effect.projectileOverrides & 4) == 0)
                    effect.gravity = ExpressionFixed.Parse(value.gravity.ToString(CultureInfo.InvariantCulture));
                if ((effect.projectileOverrides & 16) == 0)
                    effect.projectileRadius
                        = ExpressionFixed.Parse(value.radius.ToString(CultureInfo.InvariantCulture));
                if ((effect.projectileOverrides & 32) == 0)
                    effect.speed = ExpressionFixed.Parse(value.speed.ToString(CultureInfo.InvariantCulture));
                if ((effect.projectileOverrides & 64) == 0)
                    effect.duration = ExpressionFixed.Parse(value.lifetime.ToString(CultureInfo.InvariantCulture));
            }
            BindProjectiles(effect.effects, projectiles);
        }
    }

    /// <summary>Resolve an original numeric property identifier or symbol.</summary>
    /// <param name="name">Original symbol, such as MAXHP, or its numeric identifier.</param>
    /// <returns>Property identifier.</returns>
    public static int GetPropertyId(string name)
    {
        if (int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
            return id;

        return propertyIds[name];
    }

    /// <summary>Translate Lua attribute expressions while preserving original argument binding.</summary>
    /// <param name="value">Numeric value or original return expression.</param>
    /// <returns>Expression understood by the battle expression engine.</returns>
    public static string Formula(JToken value)
    {
        string expression = value.ToString();
        if (string.IsNullOrWhiteSpace(expression))
            return "0";
        if (value.Type != JTokenType.String)
            return expression;

        expression = Regex.Replace(expression, @"^\s*return\s+", string.Empty);
        expression = Regex.Replace(expression, @"<([\w:]+)>", match =>
        {
            var parts = match.Groups[1].Value.Split(':');
            bool receiver = parts.Length > 1 && parts[0].Equals("caster", StringComparison.OrdinalIgnoreCase);
            string symbol = parts[receiver ? 1 : 0];
            if (symbol == "Attr")
                symbol = parts[receiver ? 2 : 1];

            return (receiver ? "Attr(" : "CasterAttr(") + GetPropertyId(symbol) + ")";
        });
        expression = Regex.Replace(expression, @"\*\s*(\d+)\.(\d+)\b", match =>
        {
            string digits = match.Groups[1].Value + match.Groups[2].Value;
            string numerator = long.Parse(digits, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            string denominator = "1" + new string('0', match.Groups[2].Value.Length);

            return "* " + numerator + " / " + denominator;
        });

        return "floor(" + expression + ")";
    }

    /// <summary>Apply explicitly authored projectile overrides without retaining JSON.</summary>
    /// <param name="effect">Resolved projectile command.</param>
    /// <param name="options">Optional trailing command options.</param>
    private static void ApplyProjectileOptions(BattleEffectDefinition effect, JObject options)
    {
        foreach (var option in options.Properties())
        {
            switch (option.Name)
            {
                case "trajectory":
                    effect.trajectory = (BattleProjectileTrajectory)Enum.Parse(
                        typeof(BattleProjectileTrajectory), option.Value.ToString(), true);
                    effect.projectileOverrides |= 1;
                    break;
                case "track":
                    effect.trackTarget = (bool)option.Value;
                    effect.projectileOverrides |= 2;
                    break;
                case "gravity":
                    effect.gravity = Number(option.Value);
                    effect.projectileOverrides |= 4;
                    break;
                case "distance":
                    effect.projectileDistance = Number(option.Value);
                    effect.projectileOverrides |= 8;
                    break;
                case "radius":
                    effect.projectileRadius = Number(option.Value);
                    effect.projectileOverrides |= 16;
                    break;
                case "speed":
                    effect.speed = Number(option.Value);
                    effect.projectileOverrides |= 32;
                    break;
                case "lifetime":
                    effect.duration = Number(option.Value);
                    effect.projectileOverrides |= 64;
                    break;
                default:
                    throw new InvalidOperationException("Unknown projectile option: " + option.Name);
            }
        }
    }

    /// <summary>Translate a nested ordered command array.</summary>
    /// <param name="rows">Parsed JSON commands.</param>
    /// <returns>Typed definitions.</returns>
    private static IReadOnlyList<BattleEffectDefinition> ParseCommands(JArray rows)
    {
        return rows.Cast<JArray>().Select(ParseCommand).ToArray();
    }

    /// <summary>Map every supported command's positional arguments explicitly.</summary>
    /// <param name="row">Command name followed by its original arguments.</param>
    /// <returns>Typed command retaining all authored arguments.</returns>
    private static BattleEffectDefinition ParseCommand(JArray row)
    {
        var effect = new BattleEffectDefinition
        {
            kind = (BattleEffectKind)Enum.Parse(typeof(BattleEffectKind), (string)row[0]),
            targetType = BattleEffectTarget.Target
        };

        switch (effect.kind)
        {
            case BattleEffectKind.Heal:
                effect.value = Formula(row[1]);
                effect.tooltip = row.Count > 2 ? (int)row[2] : 0;
                break;
            case BattleEffectKind.Path:
                effect.targetType = Target((int)row[1]);
                effect.speed = Number(row[2]);
                effect.radius = Number(row[3]);
                break;
            case BattleEffectKind.Play:
            case BattleEffectKind.Sound:
                effect.path = (string)row[1];
                break;
            case BattleEffectKind.AddStatus:
                effect.id = (int)row[1];
                effect.duration = Number(row[2]);
                effect.tooltip = row.Count > 3 ? (int)row[3] : 0;
                break;
            case BattleEffectKind.RemoveStatus:
            case BattleEffectKind.RemoveBuff:
            case BattleEffectKind.AddSkill:
                effect.id = (int)row[1];
                break;
            case BattleEffectKind.Sfx:
                effect.duration = Number(row[1]);
                effect.path = (string)row[2];
                effect.level = row.Count > 3 ? (int)row[3] : 1;
                effect.noUseSkillTarget = row.Count > 4 && (bool)row[4];
                break;
            case BattleEffectKind.PlaySfx:
            case BattleEffectKind.Skin:
                effect.targetType = Target((int)row[1]);
                effect.duration = Number(row[2]);
                effect.path = (string)row[3];
                effect.level = row.Count > 4 ? (int)row[4] : 1;
                break;
            case BattleEffectKind.HealChain:
                effect.sourceBone = 43; // WeaponMount
                effect.targetBone = 3; // Hit (spine_02)
                effect.mode = (int)row[1];
                effect.offset = Vector(row[2]);
                effect.duration = Number(row[3]);
                effect.count = (int)row[4];
                effect.value = Formula(row[5]);
                effect.tooltip = (int)row[6];
                effect.path = (string)row[7];
                effect.hitEffect = row.Count > 8 ? (string)row[8] : null;
                break;
            case BattleEffectKind.UVChain:
                effect.duration = Number(row[1]);
                effect.path = (string)row[2];
                effect.hitEffect = row.Count > 3 ? (string)row[3] : null;
                break;
            case BattleEffectKind.Bullet:
                effect.path = (string)row[1];
                if (effect.path.StartsWith("prefabs/", StringComparison.OrdinalIgnoreCase))
                    effect.path = effect.path.Substring("prefabs/".Length);
                effect.sourceBone = (int)row[2];
                effect.offset = Vector(row[3]);
                effect.targetBone = (int)row[4];
                if (row.Count > 5)
                    ApplyProjectileOptions(effect, (JObject)row[5]);
                break;
            case BattleEffectKind.Teleport:
                effect.radius = Number(row[1]);
                break;
            case BattleEffectKind.Cond:
                effect.condition = Conditions((JArray)row[1]);
                effect.effects = ParseCommands((JArray)row[2]);
                break;
            case BattleEffectKind.Attr:
                effect.attributes = ((JArray)row[1]).Cast<JArray>().Select(Attribute).ToArray();
                break;
            case BattleEffectKind.Timer:
                effect.delay = Number(row[1]) / f64.FromInt(1000);
                effect.interval = Number(row[2]);
                effect.effects = ParseCommands((JArray)row[3]);
                break;
            case BattleEffectKind.AddBuff:
                effect.id = (int)row[1];
                effect.duration = row.Count > 2 ? Number(row[2]) : f64.FromInt(Excel.propBuffById(effect.id).Duration);
                break;
            case BattleEffectKind.AOE:
                effect.targetType = Target((int)row[1]);
                effect.radius = Number(row[2]);
                effect.duration = Number(row[3]);
                effect.interval = Number(row[4]);
                effect.path = (string)row[5];
                break;
            case BattleEffectKind.Summon:
                effect.id = (int)row[1];
                effect.targetType = Target((int)row[2]);
                effect.offset = Vector(row[3]);
                effect.paths = row.Count > 4 ? row[4].Values<string>().ToArray() : Array.Empty<string>();
                break;
            case BattleEffectKind.Hostility:
                effect.targetType = Target((int)row[1]);
                effect.duration = row.Count > 2 ? Number(row[2]) : f64.Zero;
                break;
            case BattleEffectKind.UseSkill:
                effect.id = (int)row[1];
                effect.force = row.Count <= 2 || (int)row[2] != 0;
                break;
            default:
                throw new NotSupportedException("Unsupported battle command: " + row[0]);
        }

        return effect;
    }

    /// <summary>Convert a property operation, including legacy percentage units.</summary>
    /// <param name="row">Operation, property identifier and value.</param>
    /// <returns>Typed property change.</returns>
    private static BattleEffectDefinition Attribute(JArray row)
    {
        string operation = (string)row[0];

        var effect = new BattleEffectDefinition
        {
            kind = BattleEffectKind.Attr,
            propertyId = (int)row[1],
            value = Formula(row[2])
        };

        switch (operation)
        {
            case "ADD":
                effect.operation = BattleAttributeOperation.Add;
                break;
            case "MUL":
                effect.operation = BattleAttributeOperation.Multiply;
                effect.value = "(" + effect.value + ") / 100";
                break;
            case "SET":
                effect.operation = BattleAttributeOperation.Set;
                break;
            default:
                throw new NotSupportedException("Unsupported property operation: " + operation);
        }

        return effect;
    }

    /// <summary>Combine the original condition predicates using logical AND.</summary>
    /// <param name="rows">Original condition arrays.</param>
    /// <returns>Boolean expression.</returns>
    private static string Conditions(JArray rows)
    {
        var expressions = new List<string>();
        var operators = new[] { "", "==", "!=", ">", ">=", "<", "<=" };
        foreach (JArray row in rows)
        {
            string name = (string)row[0];
            int offset = name == "Attr" ? 2 : 1;
            string query = name == "Attr" ? "Attr(" + (int)row[1] + ")" : name + "()";
            expressions.Add("(" + query + operators[(int)row[offset]] + Formula(row[offset + 1]) + ")");
        }

        return expressions.Count == 0 ? "true" : string.Join(" && ", expressions);
    }

    /// <summary>Map serialized target enum values without assuming current enum ordinals.</summary>
    /// <param name="value">Original XTargetType value.</param>
    /// <returns>Logical targeting policy.</returns>
    private static BattleEffectTarget Target(int value)
    {
        var names = new[] { "Self", "Target", "Enemy", "Closer", "Furthest", "Friend", "Npc",
            "Boss", "Hatred", "Patient", "All" };

        return (BattleEffectTarget)Enum.Parse(typeof(BattleEffectTarget), names[value]);
    }

    /// <summary>Read a JSON number directly into fixed precision.</summary>
    /// <param name="value">Numeric token.</param>
    /// <returns>Fixed value.</returns>
    private static f64 Number(JToken value)
    {
        return ExpressionFixed.Parse(value.ToString());
    }

    /// <summary>Read the original three-component offset.</summary>
    /// <param name="value">XYZ array.</param>
    /// <returns>Logical offset.</returns>
    private static F64Vector3D Vector(JToken value)
    {
        return new F64Vector3D(Number(value[0]), Number(value[1]), Number(value[2]));
    }
}

/// <summary>Resolved commands for each existing skill execution stage.</summary>
public sealed class BattleSkillEffects
{
    /// <summary>Commands executed when a cast is accepted.</summary>
    public IReadOnlyList<BattleEffectDefinition> momentarys
    { get; set; }

    /// <summary>Commands executed at an authored attack frame.</summary>
    public IReadOnlyList<BattleEffectDefinition> frameEffects
    { get; set; }

    /// <summary>Commands executed on a resolved recipient.</summary>
    public IReadOnlyList<BattleEffectDefinition> effects
    { get; set; }
}
