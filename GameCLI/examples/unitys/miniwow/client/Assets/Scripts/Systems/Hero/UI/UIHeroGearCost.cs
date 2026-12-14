using Oathx.Widget;

/// <summary>Displays a bound hero gear cost.</summary>
public sealed class UIHeroGearCost : UIWidget<VMHeroGearCost>
{
    /// <summary>Releases synchronization when the owner closes.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
