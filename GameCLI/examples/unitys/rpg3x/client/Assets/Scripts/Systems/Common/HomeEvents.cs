using Oathx.Core;

/// <summary>Requests the local Home scene without claiming online authentication.</summary>
public sealed class LocalHomeEntryRequested : IEvent { }

/// <summary>Reports that Home owns its scene, camera, fight runtime and controllable actor.</summary>
public sealed class HomeReady : IEvent { }

/// <summary>Reports a failed Home load while Login remains available.</summary>
public sealed class HomeLoadFailed : IEvent { }

/// <summary>Requests a return to Login, including while Home is loading.</summary>
public sealed class ReturnToLogin : IEvent { }

/// <summary>Reports completion of Home's asynchronous scene cleanup.</summary>
public sealed class HomeClosed : IEvent { }

/// <summary>Allows Login to retry after a completed transition or cleanup.</summary>
public sealed class LoginEntryReset : IEvent
{
    /// <summary>Whether the preceding load failed.</summary>
    public bool failed { get; set; }
}
