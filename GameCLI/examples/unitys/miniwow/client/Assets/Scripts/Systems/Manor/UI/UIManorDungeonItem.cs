using Oathx.Widget;

/// <summary>Releases one bound item row.</summary>
public sealed class UIManorDungeonItem : UIWidget<VMManorDungeonItem>
{
    /// <summary>Unbind the current instance on list disposal.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
