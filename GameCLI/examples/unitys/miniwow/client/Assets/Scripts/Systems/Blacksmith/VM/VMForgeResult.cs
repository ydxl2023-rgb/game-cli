using Oathx.Widget;

/// <summary>Single retained result projection used for both appearance and stock arrival.</summary>
public partial class VMForgeResult : VM
{
    /// <summary>Equipment result click.</summary>
    [Binding]
    ButtonClick resultClick;

    /// <summary>Equipment result icon.</summary>
    [Binding(typeof(SyncSprite))]
    string resultIcon;

    /// <summary>Equipment result quality.</summary>
    [Binding(typeof(SyncSprite))]
    string resultQuality;

    /// <summary>Equipment result tier.</summary>
    [Binding(typeof(SyncText))]
    string resultTier;

    /// <summary>Equipment first star.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstStar;

    /// <summary>Equipment second star.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondStar;

    /// <summary>Equipment third star.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdStar;
}
