using Oathx.Widget;

/// <summary>Stage projection retained while rows are recycled by FancyView.</summary>
public partial class VMManorCampaignStage : VM
{
    /// <summary>Original position of the configured stage.</summary>
    public int index { get; set; }

    /// <summary>Underlying configured identity.</summary>
    public int stageId { get; set; }

    /// <summary>Reward presentation in source order.</summary>
    public UnityEngine.Sprite[] icons { get; set; }

    /// <summary>Item quality art.</summary>
    public UnityEngine.Sprite[] borders { get; set; }

    /// <summary>Current first-clear benefit.</summary>
    public string benefit { get; set; }

    /// <summary>Open the current party.</summary>
    [Binding]
    ButtonClick challengeClick;

    /// <summary>Claim a cleared stage.</summary>
    [Binding]
    ButtonClick claimClick;

    /// <summary>Current challenge area.</summary>
    [Binding(typeof(SyncVisible))]
    bool available;

    /// <summary>Pending claim area.</summary>
    [Binding(typeof(SyncVisible))]
    bool pending;

    /// <summary>Completed stamp.</summary>
    [Binding(typeof(SyncVisible))]
    bool received;

    /// <summary>Future stage.</summary>
    [Binding(typeof(SyncVisible))]
    bool locked;
}
