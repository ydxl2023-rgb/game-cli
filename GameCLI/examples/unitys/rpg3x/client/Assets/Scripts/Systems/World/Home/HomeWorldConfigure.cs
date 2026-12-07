using Oathx.Battle;

/// <summary>
/// Local Home defaults exported from the product constant table.
/// </summary>
public sealed class HomeWorldConfigure : WorldConfigure
{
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
