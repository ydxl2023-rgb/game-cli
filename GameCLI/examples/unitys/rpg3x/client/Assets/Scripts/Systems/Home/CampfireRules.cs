using System;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Shared server and Home rules driven by the three survival objectives.</summary>
public sealed class CampfireRules
{
    /// <summary>Ground coordinate authored in the task workbook.</summary>
    public sealed class Point
    {
        /// <summary>Ground X coordinate.</summary>
        public float x;

        /// <summary>Ground Z coordinate.</summary>
        public float z;

        public int id;
        public int wood;
        public float trunkX;
        public float trunkZ;

        /// <summary>Allow the authored stand and approaches from any side of the trunk.</summary>
        public bool InReach(float playerX, float playerZ, float reach)
        {
            float dx = playerX - x;
            float dz = playerZ - z;
            if (dx * dx + dz * dz <= reach * reach)
                return true;

            dx = playerX - trunkX;
            dz = playerZ - trunkZ;
            float radius = reach + 0.65f;

            return dx * dx + dz * dz <= radius * radius;
        }
    }

    /// <summary>Manual harvesting parameters shared by the village and the local authority.</summary>
    public sealed class Logging
    {
        /// <summary>Required operating facility.</summary>
        public int facilityId;

        /// <summary>Hits per log.</summary>
        public int swings;

        /// <summary>Duration of one swing.</summary>
        public float secondsPerSwing;

        /// <summary>Interaction distance from a stand point.</summary>
        public float reach;

        /// <summary>Tool prefab for the right hand.</summary>
        public string axe;

        /// <summary>Icon used on the harvesting button.</summary>
        public string icon;

        /// <summary>One-handed animation set.</summary>
        public string controller;

        /// <summary>Chopping clip in the animation set.</summary>
        public string animation;

        /// <summary>World coordinates matching authored ChopPoint anchors.</summary>
        public Point[] sites;
        public float shakeDegrees;
        public int seedId;
        public int seedCount;
        public float seedReach;
    }

    /// <summary>Optional recurring siege, independent of the foreground tutorial.</summary>
    public sealed class Siege
    {
        public int raidGroupId;
        public int intervalMinutes;
        public int maxAlive;
        public int recoveryMinutes;
        public bool retreatOnDefeat;
        public int raidHealthPercent = 100;
        public int raidAttackPercent = 100;
    }

    public Siege nightSiege;

    /// <summary>Reusable tree interaction.</summary>
    public Logging logging;

    /// <summary>Wood resource key.</summary>
    public int resource;

    /// <summary>Wood awarded per pile.</summary>
    public int amount;

    /// <summary>Daily supply of piles.</summary>
    public int slots;

    /// <summary>Automatic pickup range.</summary>
    public float pickupRadius;

    /// <summary>Validated logging area positions.</summary>
    public Point[] points;

    /// <summary>Campfire actor key.</summary>
    public int buildingId;

    /// <summary>Ground X coordinate.</summary>
    public float x;

    /// <summary>Ground Z coordinate.</summary>
    public float z;

    /// <summary>Fire interaction range.</summary>
    public float radius;

    /// <summary>Maximum fuel.</summary>
    public int capacity;

    /// <summary>Fuel per wood.</summary>
    public int perWood;

    /// <summary>Fuel burned per night hour.</summary>
    public int perHour;

    /// <summary>Wood required to ignite.</summary>
    public int igniteCost;

    /// <summary>Invasion group on successful ignition. Zero disables the encounter.</summary>
    public int raidGroupId;

    /// <summary>Optional notice for the configured wave.</summary>
    public string raidMessage;

    /// <summary>Low fuel threshold.</summary>
    public int warning;

    /// <summary>Wood consumed per refill.</summary>
    public int refill;

    /// <summary>Wood needed to build or restore any village structure.</summary>
    public int repairWood;

    /// <summary>First wood pickup objective, before the hospital.</summary>
    public int repairCollectId;

    /// <summary>Collection objective key.</summary>
    public int collectId;

    /// <summary>Ignition objective key.</summary>
    public int igniteId;

    /// <summary>Minutes to sunrise from midnight.</summary>
    public int dawn;

    /// <summary>Minute of dusk when fuel consumption starts.</summary>
    private int dusk;

    /// <summary>Minute of nightfall when raids can begin.</summary>
    public int night;

    /// <summary>Shared wood threshold for guidance and server pickup validation.</summary>
    /// <param name="condition">Active objective condition.</param>
    /// <param name="rule">Configured resource costs.</param>
    /// <returns>Wood needed to perform the action.</returns>
    public int RequiredWood(string condition, TaskParameters rule)
    {
        switch (condition)
        {
            case "StockOrder":
            case "UnlockFacility":
                return (int)rule.costs.Where(cost => cost.id == resource).Sum(cost => cost.number);
            case "IgniteCampfire":
                return igniteCost;
            case "AddFuel":
                return refill;
            default:
                return rule.repairWood > 0 ? rule.repairWood : repairWood;
        }
    }

    /// <summary>Read the active chapter, never select objectives by numeric ID.</summary>
    /// <returns>Active village rules.</returns>
    public static CampfireRules Load()
    {
        var roles = TaskParameters.Bindings();
        var repair = Config.Excel.taskConfig[roles["BoardSupply"]];
        var pickup = Config.Excel.taskConfig[roles["FuelSupply"]];
        var fire = Config.Excel.taskConfig[roles["Hearth"]];
        var add = Config.Excel.taskConfig[roles["Refill"]];
        var result = JsonConvert.DeserializeObject<CampfireRules>(pickup.Parameters);
        JsonConvert.PopulateObject(fire.Parameters, result);
        var chop = Config.Excel.taskConfig[roles["Logging"]];
        result.logging = JsonConvert.DeserializeObject<Logging>(chop.Parameters);
        var forest = result.logging;
        if (forest.sites.Length == 0 || forest.seedReach <= 0 || forest.shakeDegrees < 0
            || forest.sites.Any(site => site.id <= 0 || site.wood <= 0)
            || forest.sites.Select(site => site.id).Distinct().Count() != forest.sites.Length
            || forest.seedCount <= 0 || !Config.Excel.itemConfig.ContainsKey(forest.seedId))
            throw new InvalidOperationException("Invalid logging sites or seed definition.");

        result.refill = JsonConvert.DeserializeObject<CampfireRules>(add.Parameters).amount;
        result.repairCollectId = repair.ID;
        result.repairWood = (int)repair.Target;
        result.collectId = pickup.ID;
        result.igniteId = fire.ID;
        var time = JsonConvert.DeserializeObject<HomeWorldConfigure>(
            Config.Excel.propConstById(Config.Excel.CONST_HOME_RUNTIME).Value);
        result.dawn = time.dayStartHour * 60;
        result.dusk = time.duskStartHour * 60;
        result.night = time.nightStartHour * 60;
        if (result.raidGroupId != 0 && !Config.Excel.worldSpawnConfig.ContainsKey(result.raidGroupId))
            throw new InvalidOperationException("Unknown campfire invasion group.");

        var siege = result.nightSiege;
        if (siege != null && (!Config.Excel.worldSpawnConfig.TryGetValue(siege.raidGroupId, out var group)
            || siege.intervalMinutes <= 0 || siege.recoveryMinutes < 0 || siege.maxAlive < group.Count
            || siege.raidHealthPercent <= 0 || siege.raidAttackPercent <= 0))
            throw new InvalidOperationException("Invalid night siege configuration.");

        if (result.points.Length > 30 || result.slots > result.points.Length
            || result.repairWood <= 0 || result.slots * result.amount < result.repairWood
            || result.perWood <= 0 || result.perHour <= 0 || result.igniteCost <= 0
            || result.igniteCost * result.perWood > result.capacity)
            throw new InvalidOperationException("Invalid campfire fuel or wood collection configuration.");

        return result;
    }

    /// <summary>Village days roll at dawn rather than at midnight.</summary>
    /// <param name="minute">Absolute game minute.</param>
    /// <returns>Dawn based day number.</returns>
    public long Day(long minute)
    {
        return (minute + 1440 - dawn) / 1440;
    }

    /// <summary>An early fire starts consuming fuel at dusk. Each fire expires at dawn.</summary>
    /// <param name="data">Fuel snapshot.</param>
    /// <param name="minute">Absolute game minute.</param>
    /// <returns>Fuel in sixtieths.</returns>
    public int Remaining(CampfireData data, long minute)
    {
        if (!data.lit || Day(data.minute) != Day(minute))
            return 0;

        long sunset = (Day(data.minute) - 1) * 1440 + dusk;
        long start = Math.Max(data.minute, sunset);
        long burn = Math.Max(0, minute - start);

        return Math.Max(0, data.fuel - (int)burn * perHour);
    }

    /// <summary>Resolve the visible and interactive state without accumulating frame rounding.</summary>
    /// <param name="data">Fuel snapshot.</param>
    /// <param name="minute">Absolute game minute.</param>
    /// <returns>Whether flames remain.</returns>
    public bool Burning(CampfireData data, long minute)
    {
        return Remaining(data, minute) > 0;
    }
}
