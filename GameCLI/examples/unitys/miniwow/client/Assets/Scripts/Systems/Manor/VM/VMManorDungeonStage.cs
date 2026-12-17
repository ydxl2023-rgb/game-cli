using Oathx.Widget;

/// <summary>Single selectable difficulty.</summary>
public partial class VMManorDungeonStage : VM
{
    /// <summary>Select the underlying difficulty.</summary>
    [Binding]
    ButtonClick chooseClick;

    /// <summary>Selected border and arrows.</summary>
    [Binding(typeof(SyncVisible))]
    bool selected;

    /// <summary>Unselected background.</summary>
    [Binding(typeof(SyncVisible))]
    bool normal;

    /// <summary>Difficulty label including the locked state.</summary>
    [Binding(typeof(SyncText))]
    string stageName;

    /// <summary>Label within the locked state.</summary>
    [Binding(typeof(SyncText))]
    string lockedName;

    /// <summary>Locked title and icon.</summary>
    [Binding(typeof(SyncVisible))]
    bool locked;

    /// <summary>Unlocked title.</summary>
    [Binding(typeof(SyncVisible))]
    bool unlocked;
}
