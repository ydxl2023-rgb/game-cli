using Oathx.Widget;

/// <summary>Bindings for the original completed forge upgrade page.</summary>
public partial class VMBlacksmithUpgrade : VM
{
    /// <summary>Closes the completed result without reverting its transaction.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>The previous committed building level and name.</summary>
    [Binding(typeof(SyncText))]
    string previousLevel;

    /// <summary>The resulting committed building level and name.</summary>
    [Binding(typeof(SyncText))]
    string nextLevel;

    /// <summary>Only the recipes newly available at the committed building level.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBlacksmithUpgradeEntry> recipes;
}
