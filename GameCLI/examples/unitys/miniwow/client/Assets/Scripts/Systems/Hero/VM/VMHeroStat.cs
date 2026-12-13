using Oathx.Widget;

/// <summary>One original attribute section or a pair of attributes in source order.</summary>
public partial class VMHeroStat : VM
{
    /// <summary>Original stat interaction.</summary>
    [Binding]
    ButtonClick statClick;

    /// <summary>Original stat right interaction.</summary>
    [Binding]
    ButtonClick statRightClick;

    /// <summary>Original section visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool sectionVisible;

    /// <summary>Original stat values visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool statValuesVisible;

    /// <summary>Original stat right visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool statRightVisible;

    /// <summary>Original stat visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool statIconVisible;

    /// <summary>Original stat right visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool statRightIconVisible;

    /// <summary>Original section title caption.</summary>
    [Binding(typeof(SyncText))]
    string sectionTitle;

    /// <summary>Original stat value caption.</summary>
    [Binding(typeof(SyncText))]
    string statValue;

    /// <summary>Original stat right value caption.</summary>
    [Binding(typeof(SyncText))]
    string statRightValue;

    /// <summary>Original stat image.</summary>
    [Binding(typeof(SyncSprite))]
    string statIcon;

    /// <summary>Original stat right image.</summary>
    [Binding(typeof(SyncSprite))]
    string statRightIcon;
}
