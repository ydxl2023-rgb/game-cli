using Oathx.Widget;

/// <summary>One current manor grant entry.</summary>
public partial class VMManorGrant : VM
{
    /// <summary>Delivered quantity.</summary>
    [Binding(typeof(SyncText))]
    string amount;

    /// <summary>Signed yield adjustment, empty for ordinary grants.</summary>
    [Binding(typeof(SyncText))]
    string ratio;

    /// <summary>Material icon from the active manor artwork.</summary>
    [Binding(typeof(SyncSprite))]
    UnityEngine.Sprite materialIcon;
}
