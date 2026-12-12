using Oathx.Widget;
using UnityEngine;

/// <summary>Original half-second statistic bar entrance on its own UI clock.</summary>
public sealed class UIBattleStatisticHero : UIWidget<VMBattleStatisticHero>
{
    /// <summary>Elapsed source bar tween time.</summary>
    private float elapsed;

    /// <summary>Restarts the original bar animation after this row binds.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        elapsed = 0;
        vm.Progress = 0;

        return true;
    }

    /// <summary>Evaluates source ease14 QuintOut without touching battle playback time.</summary>
    private void Update()
    {
        if (!vm)
            return;

        elapsed += Time.deltaTime;
        float remaining = 1 - Mathf.Clamp01(elapsed / .5f);
        vm.Progress = vm.targetRatio * (1 - remaining * remaining * remaining * remaining * remaining);
    }
}
