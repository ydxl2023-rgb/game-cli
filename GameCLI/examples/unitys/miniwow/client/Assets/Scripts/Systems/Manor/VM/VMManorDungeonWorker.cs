using Oathx.Widget;

/// <summary>Worker row shared between sweep actions and summaries.</summary>
public partial class VMManorDungeonWorker : VM
{
    /// <summary>Quality background.</summary>
    [Binding(typeof(SyncSprite))]
    string frameArt;

    /// <summary>Worker portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>Worker name.</summary>
    [Binding(typeof(SyncText))]
    string workerName;

    /// <summary>Display the interactive sweep row.</summary>
    [Binding(typeof(SyncVisible))]
    bool sweep;

    /// <summary>Show rescue action.</summary>
    [Binding(typeof(SyncVisible))]
    bool rescue;

    /// <summary>Show recruitment action.</summary>
    [Binding(typeof(SyncVisible))]
    bool recruit;

    /// <summary>Show hired state.</summary>
    [Binding(typeof(SyncVisible))]
    bool hired;

    /// <summary>Rescue this worker.</summary>
    [Binding]
    ButtonClick freeBtnClick;

    /// <summary>Recruit the rescued worker.</summary>
    [Binding]
    ButtonClick recruitBtnClick;
}
