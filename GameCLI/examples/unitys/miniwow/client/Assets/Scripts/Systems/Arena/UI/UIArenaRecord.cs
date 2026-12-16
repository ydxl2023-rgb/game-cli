using Oathx.Widget;

/// <summary>Releases the record row bindings when the containing list disappears.</summary>
public sealed class UIArenaRecord : UIWidget<VMArenaRecord>
{
    /// <summary>Unregister metadata listeners for destroyed cells.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
