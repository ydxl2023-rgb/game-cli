using Oathx.Core;

/// <summary>Requests the original wide camp focus when hero assembly actually starts.</summary>
public sealed class BattleGatheringStarted : IEvent { }

/// <summary>Requests the original closer camp focus after every party member arrives.</summary>
public sealed class BattleGatheringReady : IEvent { }

/// <summary>Shares the existing camp camera and copied authoring points with its active battle presentation.</summary>
public sealed class BattleGatheringSceneAvailable : IEvent
{
    /// <summary>Borrowed scene camera, released when the Home session closes.</summary>
    public UnityEngine.Camera camera
    { get; set; }

    /// <summary>Original three circle centers, detached from scene transforms.</summary>
    public UnityEngine.Vector3[] points
    { get; set; }

    /// <summary>Original world destination behind the portal.</summary>
    public UnityEngine.Vector3 entrance
    { get; set; }

    /// <summary>Original returning-hero mount on the portal side.</summary>
    public UnityEngine.Vector3 transfer
    { get; set; }

    /// <summary>Original portal caster transform copied from the authored camp.</summary>
    public UnityEngine.Matrix4x4 caster
    { get; set; }

    /// <summary>Original world-space iris focus mount.</summary>
    public UnityEngine.Vector3 screenFocus
    { get; set; }

    /// <summary>Camera position at the source ready zoom.</summary>
    public UnityEngine.Vector3 readyCameraPosition
    { get; set; }
}
