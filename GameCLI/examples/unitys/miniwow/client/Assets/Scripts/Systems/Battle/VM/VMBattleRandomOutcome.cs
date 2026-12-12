using Oathx.Widget;

/// <summary>Bindings for the original random-dungeon settlement page.</summary>
public partial class VMBattleRandomOutcome : VM
{
    /// <summary>Frozen source map title.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Gross gold actually accepted by the unique settlement transaction.</summary>
    [Binding(typeof(SyncText))]
    string gold;

    /// <summary>Whether this report contains accepted income receipts; legacy unknown totals remain absent.</summary>
    [Binding(typeof(SyncVisible))]
    bool hasGold;

    /// <summary>Actual teams in original display order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleRandomTeam> teams;

    /// <summary>Returns through the existing battle runtime.</summary>
    [Binding]
    ButtonClick closeClick;
}
