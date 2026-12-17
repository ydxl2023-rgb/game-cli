using Oathx.Widget;

/// <summary>Permanent worker row in the population release window.</summary>
public partial class VMManorDungeonDismiss : VM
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

    /// <summary>Current worker level.</summary>
    [Binding(typeof(SyncText))]
    string workerLevel;

    /// <summary>Current growth value.</summary>
    [Binding(typeof(SyncText))]
    string growth;

    /// <summary>Population occupied by this worker.</summary>
    [Binding(typeof(SyncText))]
    string population;

    /// <summary>Inspect this worker.</summary>
    [Binding]
    ButtonClick detailBtnClick;

    /// <summary>Show the exact release quote.</summary>
    [Binding]
    ButtonClick fireBtnClick;
}
