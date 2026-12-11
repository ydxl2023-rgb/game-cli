using Oathx.Core;

/// <summary>Requests the already running Home session when a facility is installed later.</summary>
public sealed class HomeSessionRequested : IEvent { }

/// <summary>Confirms that the existing Home scene and shared economy are available.</summary>
public sealed class HomeSessionAvailable : IEvent { }

/// <summary>Notifies facilities before the Home scene and session references are released.</summary>
public sealed class HomeSessionClosing : IEvent { }
