namespace Oathx.Battle.Render
{
    /// <summary>Original prefab projectile metadata; minimumHeight is not an arc height.</summary>
    public sealed class BattleProjectileDefinition
    {
        /// <summary>Authored speed value.</summary>
        public double speed
        { get; set; } = 10;

        /// <summary>Authored lifetime value.</summary>
        public double lifetime
        { get; set; } = 10;

        /// <summary>Authored gravity value.</summary>
        public double gravity
        { get; set; } = 0;

        /// <summary>Authored trace value.</summary>
        public bool trace
        { get; set; } = true;

        /// <summary>Half the largest scaled collider dimension used by logical collision.</summary>
        public double radius
        { get; set; } = 0.5;

        /// <summary>Authored minimumHeight value.</summary>
        public double minimumHeight
        { get; set; } = 1;

        /// <summary>Authored euler value.</summary>
        public bool euler
        { get; set; } = true;

        /// <summary>Authored fireEffectPath value.</summary>
        public string fireEffectPath
        { get; set; } = null;

        /// <summary>Authored hitEffectPath value.</summary>
        public string hitEffectPath
        { get; set; } = null;

    }

}
