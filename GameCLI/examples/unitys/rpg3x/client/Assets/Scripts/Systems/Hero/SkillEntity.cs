using System;
using Oathx.Entity;

/// <summary>
/// Owns persistent skill progression without battle execution or event subscriptions.
/// </summary>
public sealed class SkillEntity : XEntity
{
    /// <summary>
    /// Configured skill identifier.
    /// </summary>
    public int configurationId
    { get; private set; }

    /// <summary>
    /// Configured learned skill rank.
    /// </summary>
    public int level
    { get; private set; }

    /// <summary>
    /// Create validated skill progression.
    /// </summary>
    /// <param name="identity">Configured skill identifier.</param>
    /// <param name="initialLevel">Existing configured rank.</param>
    public SkillEntity(int identity, int initialLevel = 1) : base(identity)
    {
        configurationId = identity;
        ValidateLevel(initialLevel);
        level = initialLevel;
    }

    /// <summary>
    /// Honor the Entity cloning contract with a complete domain copy.
    /// </summary>
    /// <returns>An independent entity with the same persisted identity and progression.</returns>
    public override XNumerical Clone()
    {
        return Copy();
    }

    /// <summary>
    /// Copy progression without sharing future mutations.
    /// </summary>
    /// <returns>An independently editable skill entity.</returns>
    public SkillEntity Copy()
    {
        return new SkillEntity(configurationId, level);
    }

    /// <summary>
    /// Read the immutable configured definition directly without serialization.
    /// </summary>
    /// <returns>The shared definition containing only privately set scalar and string properties.</returns>
    public Config.Skill GetConfiguration()
    {
        return Config.Excel.skillConfig[configurationId];
    }

    /// <summary>
    /// Read the current rank template.
    /// </summary>
    /// <returns>The immutable rank template.</returns>
    public Config.SkillAttr GetAttributes()
    {
        var identity = checked(Config.Excel.skillConfig[configurationId].Attr * 100 + level);

        return Config.Excel.skillAttrConfig[identity];
    }

    /// <summary>
    /// Apply an authorized rank change after validating the target configuration.
    /// </summary>
    /// <param name="nextLevel">Existing configured rank.</param>
    /// <returns>Whether the rank changed.</returns>
    public bool SetLevel(int nextLevel)
    {
        ValidateLevel(nextLevel);
        if (level == nextLevel)
            return false;

        level = nextLevel;
        dirty = true;

        return true;
    }

    /// <summary>
    /// Validate the definition and rank before mutating progression.
    /// </summary>
    /// <param name="value">Requested rank.</param>
    private void ValidateLevel(int value)
    {
        if (!Config.Excel.skillConfig.TryGetValue(configurationId, out var definition))
            throw new InvalidOperationException("Unknown skill configuration.");
        if (value < 1 || value >= 100)
            throw new ArgumentOutOfRangeException(nameof(value));

        if (!Config.Excel.skillAttrConfig.ContainsKey(checked(definition.Attr * 100 + value)))
            throw new InvalidOperationException("Unknown skill rank.");
    }
}
