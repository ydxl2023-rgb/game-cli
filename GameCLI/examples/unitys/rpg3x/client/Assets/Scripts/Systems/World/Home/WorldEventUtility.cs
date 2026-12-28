using System;
using System.Globalization;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;

/// <summary>Explicit world queries and commands available to configured timeline events.</summary>
public static class WorldEventUtility
{
    /// <summary>Create the fixed-point expression command catalog for one world.</summary>
    /// <param name="world">Logical command owner.</param>
    /// <returns>A world-scoped expression engine.</returns>
    public static ExpressionEngine CreateEngine(PartyVirtualWorld world)
    {
        var engine = new ExpressionEngine();
        engine.Register("IsFacilityUnlocked", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            arguments => new ExpressionValue(world.IsFacilityUnlocked(ReadId(arguments[0]))),
            ExpressionValueKind.Number);
        engine.Register("GetEnemyCount", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
            arguments => new ExpressionValue(f64.FromInt(world.actor.enemies.Count(
                actor => actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero))));
        engine.Register("CanReceiveRaid", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            arguments => new ExpressionValue(world.CanReceiveRaid()));
        engine.Register("SpawnGroup", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean,
            arguments => new ExpressionValue(SpawnGroup(world, ReadId(arguments[0]))), ExpressionValueKind.Number);

        return engine;
    }

    /// <summary>Execute a configured monster group from any logical caller.</summary>
    /// <param name="world">World receiving the actors.</param>
    /// <param name="groupId">Spawn table identity.</param>
    /// <returns>Whether every configured actor was created.</returns>
    public static bool SpawnGroup(PartyVirtualWorld world, int groupId)
    {
        return world.SpawnGroup(groupId);
    }

    /// <summary>Evaluate a pure condition before invoking the registered action.</summary>
    /// <param name="engine">World-owned expression methods.</param>
    /// <param name="context">Reusable parameters.</param>
    /// <param name="configure">Timeline row.</param>
    /// <param name="time">Exact due time, including crossed minutes.</param>
    /// <returns>Whether the condition and action succeeded.</returns>
    public static bool Execute(ExpressionEngine engine, ExpressionContext context,
        WorldEventConfigure configure, WorldTime time)
    {
        context.Set("year", new ExpressionValue(
            ExpressionFixed.Parse(time.year.ToString(CultureInfo.InvariantCulture))));
        context.Set("month", new ExpressionValue(f64.FromInt(time.month)));
        context.Set("day", new ExpressionValue(f64.FromInt(time.day)));
        context.Set("hour", new ExpressionValue(f64.FromInt(time.hour)));
        context.Set("minute", new ExpressionValue(f64.FromInt(time.minute)));
        context.Set("season", new ExpressionValue(f64.FromInt((int)time.season + 1)));
        if (!string.IsNullOrWhiteSpace(configure.condition)
            && !engine.Evaluate(configure.condition, context).AsBoolean())
            return false;

        return engine.Execute(configure.action + "(" + configure.args + ")", context).AsBoolean();
    }

    /// <summary>Require an exact positive integer command identity.</summary>
    /// <param name="value">Expression argument.</param>
    /// <returns>Validated integer identity.</returns>
    private static int ReadId(ExpressionValue value)
    {
        long raw = value.AsNumber().Raw;
        if (raw <= 0 || raw % f64.One.Raw != 0)
            throw new ArgumentOutOfRangeException(nameof(value));

        return checked((int)(raw / f64.One.Raw));
    }
}
