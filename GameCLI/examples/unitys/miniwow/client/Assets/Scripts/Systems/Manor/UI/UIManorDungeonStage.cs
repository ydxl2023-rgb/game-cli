using Oathx.Widget;

/// <summary>Releases the stage row when its list is destroyed.</summary>
public sealed class UIManorDungeonStage : UIWidget<VMManorDungeonStage>
{
    /// <summary>Unbind the currently displayed row.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
