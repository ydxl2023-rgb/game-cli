using Oathx.Core;

/// <summary>Committed hero skill progression available to the active world.</summary>
public sealed class HeroSkillsChanged : IEvent
{
    /// <summary>Persistent hero identity.</summary>
    public int heroId
    { get; set; }
}

/// <summary>
/// Reports a successful login protocol result ready to enter Home.
/// </summary>
public sealed class LoginSucceeded : IEvent
{
    /// <summary>
    /// Player identity committed by the server.
    /// </summary>
    public int pid
    { get; set; }
}

/// <summary>
/// Reports a rejected, expired or failed login attempt.
/// </summary>
public sealed class LoginFailed : IEvent
{
    /// <summary>
    /// Stable failure category.
    /// </summary>
    public ServerError error
    { get; set; }
}

/// <summary>
/// Reports that Home owns its scene, camera, fight runtime and controllable actor.
/// </summary>
public sealed class HomeReady : IEvent
{
}

/// <summary>Login and the launch overlay have left the screen.</summary>
public sealed class HomeEntered : IEvent
{
}

/// <summary>
/// Reports a failed Home load while Login remains available.
/// </summary>
public sealed class HomeLoadFailed : IEvent
{
}

/// <summary>
/// Requests a return to Login, including while Home is loading.
/// </summary>
public sealed class ReturnToLogin : IEvent
{
}

/// <summary>
/// Reports completion of Home's asynchronous scene cleanup.
/// </summary>
public sealed class HomeClosed : IEvent
{
}

/// <summary>
/// Allows Login to retry after a completed transition or cleanup.
/// </summary>
public sealed class LoginEntryReset : IEvent
{
    /// <summary>
    /// Whether the preceding load failed.
    /// </summary>
    public bool failed
    { get; set; }
}
