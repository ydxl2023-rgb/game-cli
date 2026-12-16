using Oathx.Widget;
using UnityEngine;

/// <summary>Releases the hero row bindings when the containing list disappears.</summary>
public sealed class UIArenaHero : UIWidget<VMArenaHero>
{
    /// <summary>Guide finger attached to the live card button.</summary>
    [SerializeField]
    private TaskGuideTarget guide;

    /// <summary>Use the position in this exact filtered roster.</summary>
    /// <returns>Whether the card was connected.</returns>
    protected override bool Bind()
    {
        guide.BindKey(vm.target);

        return true;
    }

    /// <summary>Unregister metadata listeners for destroyed cells.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
