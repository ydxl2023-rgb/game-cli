using Oathx.Widget;

/// <summary>Releases one bound worker row.</summary>
public sealed class UIManorDungeonWorker : UIWidget<VMManorDungeonWorker>
{
    /// <summary>Unbind the current instance on list disposal.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
