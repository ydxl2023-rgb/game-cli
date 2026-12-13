using UnityEngine;

/// <summary>Original projectile implementations used by the mainline playback closure.</summary>
public enum BattleProjectileKind
{
    /// <summary>Original NormalBullet with its InSine straight path.</summary>
    Normal,

    /// <summary>Original CurveBullet with one quadratic control point.</summary>
    Curve,

    /// <summary>Original ScatteredBullet with per-target quadratic control points.</summary>
    Scattered,

    /// <summary>Original ChainLightningBullet connecting selectors in their frozen order.</summary>
    Lightning
}

/// <summary>Original quadratic bullet geometry, independent of numerical battle resolution.</summary>
public static class BattleProjectilePath
{
    /// <summary>Builds the original perpendicular quadratic control point.</summary>
    /// <param name="start">Original source position.</param>
    /// <param name="end">Original target mount.</param>
    /// <param name="horizontal">Original PointH interpolation.</param>
    /// <param name="vertical">Original PointV distance multiplier.</param>
    /// <param name="reverse">Original scattered direction reversal.</param>
    /// <returns>The original quadratic control.</returns>
    public static Vector3 Control(Vector3 start, Vector3 end, float horizontal, float vertical, bool reverse)
    {
        Vector3 delta = end - start;
        var normal = delta.x >= 0 ? new Vector3(-delta.y, delta.x, 0) : new Vector3(delta.y, -delta.x, 0);
        if (reverse)
            normal = -normal;

        return Vector3.Lerp(start, end, horizontal) + normal.normalized * Vector3.Distance(start, end) * vertical;
    }

    /// <summary>Samples the original quadratic position without consuming numerical battle randomness.</summary>
    /// <param name="start">Original source start.</param>
    /// <param name="control">Original quadratic control.</param>
    /// <param name="end">Original endpoint.</param>
    /// <param name="progress">Original linear curve progress.</param>
    /// <returns>The original position at that progress.</returns>
    public static Vector3 Position(Vector3 start, Vector3 control, Vector3 end, float progress)
    {
        float remaining = 1 - progress;

        return remaining * remaining * start + 2 * remaining * progress * control + progress * progress * end;
    }

    /// <summary>Reads the original quadratic tangent used when Rotate is enabled.</summary>
    /// <param name="start">Original source start.</param>
    /// <param name="control">Original quadratic control.</param>
    /// <param name="end">Original endpoint.</param>
    /// <param name="progress">Original linear curve progress.</param>
    /// <returns>The tangent before the original facing adjustment.</returns>
    public static Vector3 Direction(Vector3 start, Vector3 control, Vector3 end, float progress)
    {
        return 2 * ((control - start) * (1 - progress) + (end - control) * progress);
    }
}
