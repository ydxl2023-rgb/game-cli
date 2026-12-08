using Oathx.Widget;

/// <summary>Projects one owned hero without storing a second wallet, stamina or service clock.</summary>
public partial class VMInnHero : VM
{
    /// <summary>Actual persistent hero configuration identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Original head icon used by the manual service selector.</summary>
    [Binding(typeof(SyncSprite))]
    string heroHead;

    /// <summary>Actual name, power unit and personal wallet.</summary>
    [Binding(typeof(SyncText))]
    string heroIdentity;

    /// <summary>Actual travel, shortage or service feedback.</summary>
    [Binding(typeof(SyncText))]
    string heroStatus;

    /// <summary>Manual service is available for an owned deficient hero without a current visit.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroRestVisible;

    /// <summary>Only unpaid waiting or travel can be canceled.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroCancelVisible;

    /// <summary>Requests a real visit for this hero.</summary>
    [Binding]
    ButtonClick heroRestClick;

    /// <summary>Cancels this hero's unpaid waiting.</summary>
    [Binding]
    ButtonClick heroCancelClick;
}
