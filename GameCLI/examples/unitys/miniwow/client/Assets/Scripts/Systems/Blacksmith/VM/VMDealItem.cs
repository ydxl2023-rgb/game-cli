using Oathx.Widget;

/// <summary>One reusable entry of the equipment exchange page.</summary>
public partial class VMDealItem : VM
{
    /// <summary>Zero-based position in the filtered source list before UGUI creation.</summary>
    public int sourceIndex
    { get; set; }

    /// <summary>Stable source key for this row.</summary>
    public long identity
    { get; set; }

    /// <summary>Deal page deal button.</summary>
    [Binding]
    ButtonClick dealButton;

    /// <summary>Deal page deal icon click.</summary>
    [Binding]
    ButtonClick dealIconClick;

    /// <summary>Deal page deal ready.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealReady;

    /// <summary>Deal page deal star one.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealStarOne;

    /// <summary>Deal page deal star two.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealStarTwo;

    /// <summary>Deal page deal star three.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealStarThree;

    /// <summary>Deal page deal basics.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealBasics;

    /// <summary>Deal page deal extras.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealExtras;

    /// <summary>Deal page deal frame.</summary>
    [Binding(typeof(SyncSprite))]
    string dealFrame;

    /// <summary>Deal page deal icon.</summary>
    [Binding(typeof(SyncSprite))]
    string dealIcon;

    /// <summary>Deal page deal price.</summary>
    [Binding(typeof(SyncText))]
    string dealPrice;

    /// <summary>Deal page deal status.</summary>
    [Binding(typeof(SyncText))]
    string dealStatus;

    /// <summary>Deal page deal tier.</summary>
    [Binding(typeof(SyncText))]
    string dealTier;

    /// <summary>Deal page deal enhance.</summary>
    [Binding(typeof(SyncText))]
    string dealEnhance;

    /// <summary>Deal page deal name.</summary>
    [Binding(typeof(SyncText))]
    string dealName;

    /// <summary>Deal page deal comparison.</summary>
    [Binding(typeof(SyncText))]
    string dealComparison;

    /// <summary>Deal page deal rolls.</summary>
    [Binding(typeof(SyncText))]
    string dealRolls;

    /// <summary>Deal page deal grade visible1.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealGradeVisible1;

    /// <summary>Deal page deal grade visible2.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealGradeVisible2;

    /// <summary>Deal page deal grade visible3.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealGradeVisible3;

    /// <summary>Deal page deal grade visible4.</summary>
    [Binding(typeof(SyncVisible))]
    bool dealGradeVisible4;

    /// <summary>Deal page deal grade1.</summary>
    [Binding(typeof(SyncSprite))]
    string dealGrade1;

    /// <summary>Deal page deal grade2.</summary>
    [Binding(typeof(SyncSprite))]
    string dealGrade2;

    /// <summary>Deal page deal grade3.</summary>
    [Binding(typeof(SyncSprite))]
    string dealGrade3;

    /// <summary>Deal page deal grade4.</summary>
    [Binding(typeof(SyncSprite))]
    string dealGrade4;
}
