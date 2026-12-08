using Oathx.Widget;

/// <summary>Keeps the existing deployed-hero virtual grid aligned with its resized source viewport.</summary>
public sealed class BattleDeploymentGrid : FancyGridScrollView
{
    /// <summary>Reuses the existing layout after an initialized hidden grid becomes visible again.</summary>
    private void OnEnable()
    {
        if (initialized)
            Relayout();
    }

    /// <summary>Recalculates existing cells only after the framework has established its context and pool.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (initialized && isActiveAndEnabled)
            Relayout();
    }
}
