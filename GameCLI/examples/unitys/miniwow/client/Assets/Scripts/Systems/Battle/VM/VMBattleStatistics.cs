using Oathx.Widget;

/// <summary>Original three-tab member-statistic page.</summary>
public partial class VMBattleStatistics : VM
{
    /// <summary>Actual frozen team members.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleStatisticHero> rows;

    /// <summary>Selects damage caused.</summary>
    [Binding]
    ButtonClick damageClick;

    /// <summary>Selects actual damage received.</summary>
    [Binding]
    ButtonClick takenClick;

    /// <summary>Selects actual healing.</summary>
    [Binding]
    ButtonClick healingClick;

    /// <summary>Closes only the statistics display.</summary>
    [Binding]
    ButtonClick closeClick;
}
