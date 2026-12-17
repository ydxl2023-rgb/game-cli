using Oathx.Widget;

/// <summary>Difficulty selector and entry confirmation.</summary>
public partial class VMManorDungeonSelectStage : VM
{
    /// <summary>Open the selected difficulty.</summary>
    [Binding]
    ButtonClick enterBtnClick;

    /// <summary>Return to the entrance.</summary>
    [Binding]
    ButtonClick closeBtnClick;

    /// <summary>All configured stages in source order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonStage> stages;
}
