using Oathx.Widget;

/// <summary>One delivered item in the scrolling result grid.</summary>
public sealed class UIManorGrant : UIWidget<VMManorGrant>
{
    /// <summary>Release outstanding image and text bindings.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
