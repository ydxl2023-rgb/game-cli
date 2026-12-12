using Oathx.Widget;

/// <summary>One original BuffShow icon and label, frozen with the report.</summary>
public partial class VMBattleBuffRow : VM
{
    /// <summary>Exact original icon asset path.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original localized state name captured with this attempt.</summary>
    [Binding(typeof(SyncText))]
    string label;
}
