using Oathx.Widget;

/// <summary>Original read-only recipe and equipment detail modes.</summary>
public partial class VMForgePreview : VM
{
    /// <summary>Deal page preview close.</summary>
    [Binding]
    ButtonClick previewClose;

    /// <summary>Deal page preview content.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewContent;

    /// <summary>Deal page preview locked.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewLocked;

    /// <summary>Deal page preview enhanced.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewEnhanced;

    /// <summary>Deal page preview star one.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewStarOne;

    /// <summary>Deal page preview star two.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewStarTwo;

    /// <summary>Deal page preview star three.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewStarThree;

    /// <summary>Deal page preview grade visible1.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewGradeVisible1;

    /// <summary>Deal page preview grade visible2.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewGradeVisible2;

    /// <summary>Deal page preview grade visible3.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewGradeVisible3;

    /// <summary>Deal page preview grade visible4.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewGradeVisible4;

    /// <summary>Deal page preview name.</summary>
    [Binding(typeof(SyncText))]
    string previewName;

    /// <summary>Deal page preview type.</summary>
    [Binding(typeof(SyncText))]
    string previewType;

    /// <summary>Deal page preview tier.</summary>
    [Binding(typeof(SyncText))]
    string previewTier;

    /// <summary>Deal page preview strength.</summary>
    [Binding(typeof(SyncText))]
    string previewStrength;

    /// <summary>Deal page preview stats.</summary>
    [Binding(typeof(SyncText))]
    string previewStats;

    /// <summary>Deal page preview affixes.</summary>
    [Binding(typeof(SyncText))]
    string previewAffixes;

    /// <summary>Deal page preview power.</summary>
    [Binding(typeof(SyncText))]
    string previewPower;

    /// <summary>Deal page preview icon.</summary>
    [Binding(typeof(SyncSprite))]
    string previewIcon;

    /// <summary>Deal page preview frame.</summary>
    [Binding(typeof(SyncSprite))]
    string previewFrame;

    /// <summary>Deal page preview grade1.</summary>
    [Binding(typeof(SyncSprite))]
    string previewGrade1;

    /// <summary>Deal page preview grade2.</summary>
    [Binding(typeof(SyncSprite))]
    string previewGrade2;

    /// <summary>Deal page preview grade3.</summary>
    [Binding(typeof(SyncSprite))]
    string previewGrade3;

    /// <summary>Deal page preview grade4.</summary>
    [Binding(typeof(SyncSprite))]
    string previewGrade4;
}
