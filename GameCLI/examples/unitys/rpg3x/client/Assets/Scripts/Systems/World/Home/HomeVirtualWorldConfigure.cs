using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>
/// Resolved Home simulation data supplied before startup.
/// </summary>
public sealed class HomeVirtualWorldConfigure : WorldConfigure
{
    /// <summary>
    /// Baked navigation data.
    /// </summary>
    public GridMap map
    { get; set; }

    /// <summary>
    /// Local actor identity.
    /// </summary>
    public int actorId
    { get; set; }

    /// <summary>
    /// Local team identity.
    /// </summary>
    public int campId
    { get; set; }

    /// <summary>
    /// Initial actor position.
    /// </summary>
    public F64Vector3D spawn
    { get; set; }

    /// <summary>
    /// Authoritative movement speed.
    /// </summary>
    public f64 speed
    { get; set; }
}
