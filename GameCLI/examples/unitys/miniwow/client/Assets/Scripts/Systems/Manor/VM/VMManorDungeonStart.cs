using Oathx.Widget;

/// <summary>Entry, continuation and worker pool controls.</summary>
public partial class VMManorDungeonStart : VM
{
    /// <summary>Request difficulty selection.</summary>
    [Binding]
    ButtonClick enterBtnClick;

    /// <summary>Inspect the sweep record.</summary>
    [Binding]
    ButtonClick sweepBtnClick;

    /// <summary>Explain the missing entry.</summary>
    [Binding]
    ButtonClick blockBtnClick;

    /// <summary>Resume the existing exploration.</summary>
    [Binding]
    ButtonClick backBtnClick;

    /// <summary>Display help.</summary>
    [Binding]
    ButtonClick tipsBtnClick;

    /// <summary>Inspect rescue odds.</summary>
    [Binding]
    ButtonClick workerTipsBtnClick;

    /// <summary>Return to the manor.</summary>
    [Binding]
    ButtonClick closeBtnClick;

    /// <summary>Actual worker probability rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonPreview> workers;
}
