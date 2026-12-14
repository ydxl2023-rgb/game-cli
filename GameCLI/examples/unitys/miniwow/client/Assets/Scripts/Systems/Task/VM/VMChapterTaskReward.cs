using Oathx.Widget;

/// <summary>One item in the chapter task reward list.</summary>
public partial class VMChapterTaskReward : VM
{
    /// <summary>Original icon path.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original quality controller frame.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Whether the item has a configured border.</summary>
    [Binding(typeof(SyncVisible))]
    bool frameVisible;

    /// <summary>Localized, abbreviated reward quantity.</summary>
    [Binding(typeof(SyncText))]
    string amount;

    /// <summary>Whether the original item has a tier label.</summary>
    [Binding(typeof(SyncVisible))]
    bool tierVisible;

    /// <summary>Original material or equipment level caption.</summary>
    [Binding(typeof(SyncText))]
    string tier;

    /// <summary>First original paper star.</summary>
    [Binding(typeof(SyncVisible))]
    bool starOneVisible;

    /// <summary>Second original paper star.</summary>
    [Binding(typeof(SyncVisible))]
    bool starTwoVisible;

    /// <summary>Third original paper star.</summary>
    [Binding(typeof(SyncVisible))]
    bool starThreeVisible;

    /// <summary>Only chapter rows expose the preview action.</summary>
    [Binding(typeof(SyncVisible))]
    bool inspectVisible;

    /// <summary>Opens the read-only reward preview for this item.</summary>
    [Binding]
    ButtonClick inspectClick;
}
