using Oathx.Widget;

/// <summary>One original CommonItem result card.</summary>
public partial class VMBattleSettlementItem : VM
{
    /// <summary>Original item artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original item quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Actual accepted item count.</summary>
    [Binding(typeof(SyncText))]
    string quantity;
}
