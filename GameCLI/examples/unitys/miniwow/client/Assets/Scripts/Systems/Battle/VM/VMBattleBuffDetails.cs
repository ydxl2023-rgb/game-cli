using Oathx.Widget;

/// <summary>Original read-only state detail popup bindings.</summary>
public partial class VMBattleBuffDetails : VM
{
    /// <summary>Closes the original outside-click backing.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Visible states in original ShowSort order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleBuffRow> rows;
}
