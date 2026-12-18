using Oathx.Widget;

/// <summary>Bindings for the original Home HUD.</summary>
public partial class VMHome : VM
{
    /// <summary>Open the combined character window from the existing hero entry.</summary>
    [Binding]
    ButtonClick skillClick;

    /// <summary>Home taskClick binding.</summary>
    [Binding]
    ButtonClick taskClick;

    /// <summary>Home taskText binding.</summary>
    [Binding(typeof(SyncText))]
    string taskText;

    /// <summary>Configured chapter and task position.</summary>
    [Binding(typeof(SyncText))]
    string chapterText;

    /// <summary>Home taskProgress binding.</summary>
    [Binding(typeof(SyncText))]
    string taskProgress;

    /// <summary>Home taskAction binding.</summary>
    [Binding(typeof(SyncText))]
    string taskAction;

    /// <summary>Home goldText binding.</summary>
    [Binding(typeof(SyncText))]
    string goldText;

    /// <summary>Home diamondText binding.</summary>
    [Binding(typeof(SyncText))]
    string diamondText;

    /// <summary>Home woodText binding.</summary>
    [Binding(typeof(SyncText))]
    string woodText;

    /// <summary>Home playerName binding.</summary>
    [Binding(typeof(SyncText))]
    string playerName;

    /// <summary>Home taskVisible binding.</summary>
    [Binding(typeof(SyncVisible))]
    bool taskVisible;

    /// <summary>Feedback for the latest skill shortcut.</summary>
    [Binding(typeof(SyncText))]
    string skillFeedback;
}
