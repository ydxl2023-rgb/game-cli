using Oathx.Widget;

/// <summary>One original random-result team and its accepted contents.</summary>
public partial class VMBattleRandomTeam : VM
{
    /// <summary>Original team title.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Actual members in frozen slot order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleRandomHero> heroes;

    /// <summary>Only actual accepted drops in descending original quality.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleSettlementItem> items;

    /// <summary>Original nothing-found group visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool empty;

    /// <summary>Opens statistics for this actual team.</summary>
    [Binding]
    ButtonClick statisticsClick;

    /// <summary>Source i*0.3+0.2 entrance delay, consumed once when this row binds.</summary>
    internal float entranceDelay
    { get; set; }
}
