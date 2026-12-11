using Oathx.Widget;

/// <summary>Bindings for the original normal-call page and its durable result.</summary>
public partial class VMRecruitCall : VM
{
    /// <summary>One source-configured normal call.</summary>
    [Binding]
    ButtonClick drawClick;

    /// <summary>Return without altering a committed result.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Close the already committed result.</summary>
    [Binding]
    ButtonClick resultCloseClick;

    /// <summary>Explicit feedback for call modes outside this chapter.</summary>
    [Binding]
    ButtonClick unavailableClick;

    /// <summary>Current whistle inventory.</summary>
    [Binding(typeof(SyncText))]
    string whistles;

    /// <summary>Current premium currency inventory.</summary>
    [Binding(typeof(SyncText))]
    string diamonds;

    /// <summary>Source-configured single-call cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Source name of the first candidate.</summary>
    [Binding(typeof(SyncText))]
    string firstName;

    /// <summary>Source name of the second candidate.</summary>
    [Binding(typeof(SyncText))]
    string secondName;

    /// <summary>Source name of the third candidate.</summary>
    [Binding(typeof(SyncText))]
    string thirdName;

    /// <summary>Source name of the committed result.</summary>
    [Binding(typeof(SyncText))]
    string resultName;

    /// <summary>Original body illustration for the actual recruited hero.</summary>
    [Binding(typeof(SyncSprite))]
    string resultPortrait;

    /// <summary>Business rejection without an invented outcome.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Whether the normal-call page is visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool callVisible;

    /// <summary>Whether an already committed result is being presented.</summary>
    [Binding(typeof(SyncVisible))]
    bool resultVisible;

    /// <summary>Source multiplication mode outside this chapter's first-call rule.</summary>
    [Binding]
    ButtonClick multipleClick;

    /// <summary>Source level information outside the implemented first-call rule.</summary>
    [Binding]
    ButtonClick levelClick;

    /// <summary>Source normal-call information entrance.</summary>
    [Binding]
    ButtonClick infoClick;

    /// <summary>Actual owned hero fragments against the source first-star requirement.</summary>
    [Binding(typeof(SyncText))]
    string resultPieces;

    /// <summary>Actual source fragment progress, independent of result acknowledgement.</summary>
    [Binding(typeof(SyncImageAmount))]
    float resultProgress;

    /// <summary>Whether the source candidate-light reveal owns the page.</summary>
    [Binding(typeof(SyncVisible))]
    bool callingVisible;

    /// <summary>Reveals the already saved result without another economic operation.</summary>
    [Binding]
    ButtonClick callingSkipClick;

    /// <summary>Actual tracked task projected through the existing task text format.</summary>
    [Binding(typeof(SyncText))]
    string taskText;

    /// <summary>Fragments awarded by this exact result, separate from current chip inventory.</summary>
    [Binding(typeof(SyncText))]
    string resultFragmentText;

    /// <summary>Original icon for the selected result hero's actual fragment item.</summary>
    [Binding(typeof(SyncSprite))]
    string resultPieceIcon;

    /// <summary>Original profession badge for the actual result hero.</summary>
    [Binding(typeof(SyncSprite))]
    string resultTradeIcon;

    /// <summary>Current effective chance of the first source candidate.</summary>
    [Binding(typeof(SyncText))]
    string firstProbability;

    /// <summary>Current effective chance of the second source candidate.</summary>
    [Binding(typeof(SyncText))]
    string secondProbability;

    /// <summary>Current effective chance of the third source candidate.</summary>
    [Binding(typeof(SyncText))]
    string thirdProbability;

    /// <summary>Whether the first candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstUnavailableVisible;

    /// <summary>Whether the second candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondUnavailableVisible;

    /// <summary>Whether the third candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdUnavailableVisible;
}
