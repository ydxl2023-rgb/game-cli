using Oathx.Widget;

/// <summary>Releases the bound hero card when its scrolling page is discarded.</summary>
public sealed class UIHeroCard : UIWidget<VMHeroCard>
{
    /// <summary>Unbinds a remaining template clone during page teardown.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
