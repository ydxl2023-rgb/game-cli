using Oathx.Widget;

/// <summary>One cell in the horizontal helper list.</summary>
public sealed class UIManorHelper : UIWidget<VMManorHelper>
{
    /// <summary>Release the binding when the bubble is destroyed.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
