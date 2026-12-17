using Oathx.Widget;

/// <summary>Worker card mounted by the existing list synchronizer.</summary>
public sealed class UIManorWorker : UIWidget<VMManorWorker>
{
    /// <summary>Release any live binding when the parent closes.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
