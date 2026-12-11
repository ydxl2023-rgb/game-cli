using System.Collections.Generic;

/// <summary>
/// Equipment slots that select the character animation stance.
/// </summary>
public static class UnitEquipmentParts
{
    /// <summary>
    /// Main hand equipment slot in the original item table.
    /// </summary>
    public const int weapon = 11;

    /// <summary>
    /// Off hand equipment slot in the original item table.
    /// </summary>
    public const int assistant = 13;

    /// <summary>Original item subtype enabling shield block rolls.</summary>
    public const int shield = 1;
}

/// <summary>
/// Detached appearance resolved from character and equipment configuration.
/// </summary>
public sealed class UnitAvatar
{
    /// <summary>
    /// Skeleton resource path.
    /// </summary>
    public string skeleton
    { get; set; }

    /// <summary>
    /// Skinned equipment resource paths.
    /// </summary>
    public List<string> elements
    { get; set; } = new List<string>();

    /// <summary>
    /// Attachment resources grouped by configured bone point.
    /// </summary>
    public Dictionary<int, List<string>> attachments
    { get; set; } = new Dictionary<int, List<string>>();

    /// <summary>
    /// Final weapon animation controller.
    /// </summary>
    public string overrideController
    { get; set; }

    /// <summary>
    /// Whether equipment requires the controller's weapon-ready stance.
    /// </summary>
    public bool armed
    { get; set; }

    /// <summary>Resolved equipment includes a shield.</summary>
    public bool canBlock
    { get; set; }

    /// <summary>
    /// Character scale with the original missing-value default applied.
    /// </summary>
    public double scale
    { get; set; }

    /// <summary>
    /// Optional ground shadow resource.
    /// </summary>
    public string shadow
    { get; set; }

    /// <summary>Optional original monster dissolve material.</summary>
    public string dissolve
    { get; set; }
}
