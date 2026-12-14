using Oathx.Widget;

/// <summary>Displays a bound hero gear.</summary>
public sealed class UIHeroGear : UIWidget<VMHeroGear>
{
    /// <summary>Releases synchronization when the owner closes.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
