using System.Globalization;
using Oathx.Battle;
using Oathx.Expression;

/// <summary>
/// Local Home defaults exported from the product constant table.
/// </summary>
public sealed class HomeWorldConfigure : WorldConfigure
{
    /// <summary>Healing distance in Unity units from the authored spring.</summary>
    public double springRadius { get; set; }

    /// <summary>Chief's unmodified travel speed outside combat.</summary>
    public double travelSpeed { get; set; }

    /// <summary>Shared village patrol speed in Unity units per second.</summary>
    public double walkSpeed { get; set; }

    /// <summary>Maximum health recovered per second, in percent.</summary>
    public int springHealPercent { get; set; }

    /// <summary>Retreat strictly below this percentage.</summary>
    public int springRetreatPercent { get; set; }

    /// <summary>Resume combat or patrol at this percentage.</summary>
    public int springResumePercent { get; set; }

    /// <summary>Percentage of maximum health restored to recruited heroes on revival.</summary>
    public int heroRevivePercent { get; set; }

    /// <summary>Attack reduction after resurrection, in percent.</summary>
    public int reviveWeaknessPercent { get; set; }

    /// <summary>Maximum remaining equipment durability after revival, in percent.</summary>
    public int reviveDurabilityPercent { get; set; }

    /// <summary>Chance of surgery per revived recruit, in percent.</summary>
    public int heroSurgeryPercent { get; set; }

    /// <summary>Time at the clinic in simulation seconds.</summary>
    public int heroSurgerySeconds { get; set; }

    /// <summary>Speech announcing a trip to the clinic.</summary>
    public string heroSurgerySpeech { get; set; }

    /// <summary>Speech announcing a trip to the spring.</summary>
    public string heroSpringSpeech { get; set; }

    /// <summary>Daily precipitation windows sampled against the logical calendar.</summary>
    public HomeWeatherPeriod[] weather { get; set; } = System.Array.Empty<HomeWeatherPeriod>();

    /// <summary>Real minutes consumed by one full game day.</summary>
    public double realMinutesPerDay
    { get; set; }

    /// <summary>Game days in one calendar month.</summary>
    public int daysPerMonth
    { get; set; }

    /// <summary>Season at the start of a new village.</summary>
    public WorldSeason startSeason
    { get; set; }

    /// <summary>Initial hour when the world starts.</summary>
    public int startHour
    { get; set; }

    /// <summary>Hour beginning daylight.</summary>
    public int dayStartHour
    { get; set; }

    /// <summary>Hour beginning dusk.</summary>
    public int duskStartHour
    { get; set; }

    /// <summary>Hour beginning night.</summary>
    public int nightStartHour
    { get; set; }

    /// <summary>
    /// Local actor identity.
    /// </summary>
    public int actorId
    { get; set; }

    /// <summary>
    /// Player camp.
    /// </summary>
    public int campId
    { get; set; }

    /// <summary>
    /// Configured spawn X.
    /// </summary>
    public double spawnX
    { get; set; }

    /// <summary>
    /// Configured spawn Z.
    /// </summary>
    public double spawnZ
    { get; set; }

    /// <summary>
    /// Fixed logic frames per second.
    /// </summary>
    public int tickRate
    { get; set; }

    /// <summary>
    /// Scene path resolved by the system.
    /// </summary>
    public string scenePath
    { get; set; }

    /// <summary>Use the same fixed-point day length in Home and in offline dispatch.</summary>
    /// <returns>World calendar configured by the runtime sheet.</returns>
    public WorldTimeConfigure CreateCalendar()
    {
        return new WorldTimeConfigure
        {
            realMinutesPerDay = ExpressionFixed.Parse(realMinutesPerDay.ToString("R", CultureInfo.InvariantCulture)),
            daysPerMonth = daysPerMonth,
            startSeason = startSeason,
            startHour = startHour,
            dayStartHour = dayStartHour,
            duskStartHour = duskStartHour,
            nightStartHour = nightStartHour
        };
    }
}
