using Oathx.Widget;

/// <summary>Actual material amount with the supplied rarity border.</summary>
public partial class VMManorDungeonItem : VM
{
    /// <summary>Rarity art.</summary>
    [Binding(typeof(SyncSprite))]
    string border;

    /// <summary>Material art.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Stack amount.</summary>
    [Binding(typeof(SyncText))]
    string quantity;
}
