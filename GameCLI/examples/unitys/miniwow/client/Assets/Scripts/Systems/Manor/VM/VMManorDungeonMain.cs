using Oathx.Widget;

/// <summary>Active exploration HUD actions.</summary>
public partial class VMManorDungeonMain : VM
{
    /// <summary>Trigger exit confirmation.</summary>
    [Binding]
    ButtonClick closeBtnClick;

    /// <summary>Inspect temporary spoils.</summary>
    [Binding]
    ButtonClick checkResBtnClick;

    /// <summary>View the map legend.</summary>
    [Binding]
    ButtonClick tipsBtnClick;
}
