using System;
using Oathx.Entity;

/// <summary>
/// Owns persistent talent progression without battle execution or event subscriptions.
/// </summary>
public sealed class TalentEntity : XEntity
{
    /// <summary>
    /// Configured talent identifier.
    /// </summary>
    public int configurationId
    { get; private set; }

    /// <summary>
    /// Zero for an unlearned talent, otherwise its configured rank.
    /// </summary>
    public int level
    { get; private set; }

    /// <summary>
    /// Create validated talent progression.
    /// </summary>
    /// <param name="identity">Configured talent identifier.</param>
    /// <param name="initialLevel">Zero or an existing configured rank.</param>
    public TalentEntity(int identity, int initialLevel = 0) : base(identity)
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
    /// <returns>An independently editable talent entity.</returns>
    public TalentEntity Copy()
    {
        return new TalentEntity(configurationId, level);
    }

    /// <summary>
    /// Read the immutable configured definition directly without serialization.
    /// </summary>
    /// <returns>The shared definition containing only privately set scalar and string properties.</returns>
    public Config.Talent GetConfiguration()
    {
        return Config.Excel.talentConfig[configurationId];
    }

    /// <summary>
    /// Read the current rank template or null for an unlearned talent.
    /// </summary>
    /// <returns>The immutable rank template, or null at rank zero.</returns>
    public Config.TalentAttr GetAttributes()
    {
        if (level == 0)
            return null;

        var identity = checked(Config.Excel.talentConfig[configurationId].AttrId * 100 + level);

        return Config.Excel.talentAttrConfig[identity];
    }

    /// <summary>
    /// Apply an authorized rank change after validating the target configuration.
    /// </summary>
    /// <param name="nextLevel">Zero or an existing configured rank.</param>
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
        if (!Config.Excel.talentConfig.TryGetValue(configurationId, out var definition))
            throw new InvalidOperationException("Unknown talent configuration.");
        if (value < 0 || value >= 100)
            throw new ArgumentOutOfRangeException(nameof(value));
        if (value == 0)
            return;

        if (!Config.Excel.talentAttrConfig.ContainsKey(checked(definition.AttrId * 100 + value)))
            throw new InvalidOperationException("Unknown talent rank.");
    }
}
