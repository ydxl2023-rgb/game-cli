using Oathx.Widget;

/// <summary>Releases the preview row when its list is destroyed.</summary>
public sealed class UIManorDungeonPreview : UIWidget<VMManorDungeonPreview>
{
    /// <summary>Unbind the currently displayed row.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
