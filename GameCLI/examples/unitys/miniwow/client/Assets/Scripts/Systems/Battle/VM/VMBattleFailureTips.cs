using Oathx.Widget;

/// <summary>Only the source failure tips whose real conditions were accepted for this result.</summary>
public partial class VMBattleFailureTips : VM
{
    /// <summary>Source-ordered eligible tips.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBattleFailureTip> rows;
}
