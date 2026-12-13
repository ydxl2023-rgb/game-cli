using Oathx.Widget;

/// <summary>Displays one row owned by the hero attribute scroll view.</summary>
public sealed class UIHeroStat : UIWidget<VMHeroStat>
{
    /// <summary>Releases the row during page teardown.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
