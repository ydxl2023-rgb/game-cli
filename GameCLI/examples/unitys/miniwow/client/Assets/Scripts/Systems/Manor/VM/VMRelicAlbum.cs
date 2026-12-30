using Oathx.Widget;

/// <summary>Catalog rows owned by the widget metadata.</summary>
public partial class VMRelicAlbum : VM
{
    /// <summary>Legendary entries.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMRelicAlbumCard> legendary;

    /// <summary>Epic entries.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMRelicAlbumCard> epic;

    /// <summary>Rare entries.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMRelicAlbumCard> rare;

    /// <summary>Unlocked sets.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMRelicAlbumSet> albumSets;

    /// <summary>Batch results.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMRelicAlbumCard> results;

    /// <summary>Eligible conversion sources.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMRelicAlbumSource> sources;
}
