using Oathx.Widget;

/// <summary>Releases one bound worker row.</summary>
public sealed class UIManorDungeonDismiss : UIWidget<VMManorDungeonDismiss>
{
    /// <summary>Unbind the current instance on list disposal.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
