using Oathx.Widget;

/// <summary>Displays a bound hero gear stat.</summary>
public sealed class UIHeroGearStat : UIWidget<VMHeroGearStat>
{
    /// <summary>Releases synchronization when the owner closes.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
