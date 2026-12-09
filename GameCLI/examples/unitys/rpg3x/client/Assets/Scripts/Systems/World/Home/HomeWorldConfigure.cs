using Oathx.Battle;

/// <summary>
/// Local Home defaults exported from the product constant table.
/// </summary>
public sealed class HomeWorldConfigure : WorldConfigure
{
    /// <summary>Real minutes consumed by one full game day.</summary>
    public double realMinutesPerDay
    { get; set; }

    /// <summary>Game days in one calendar month.</summary>
    public int daysPerMonth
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
}
