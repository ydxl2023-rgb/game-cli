using Oathx.Widget;

/// <summary>Releases the rank row bindings when the containing list disappears.</summary>
public sealed class UIArenaRank : UIWidget<VMArenaRank>
{
    /// <summary>Unregister metadata listeners for destroyed cells.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
