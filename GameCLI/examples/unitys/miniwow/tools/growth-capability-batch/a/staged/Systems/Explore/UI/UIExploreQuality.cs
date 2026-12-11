using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays a fixed original success quality icon through Metadata.</summary>
public sealed class UIExploreQuality : UIWidget<VMExploreQuality>
{
    /// <summary>Original quality controller's native icon target.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Exact original controller sprites in original quality-page order.</summary>
    [SerializeField]
    private Sprite[] qualityIcons;

    /// <summary>Applies the original fixed controller page after the list binds this actual quality.</summary>
    /// <returns>Whether the original source quality icon was selected.</returns>
    protected override bool Bind()
    {
        icon.sprite = qualityIcons[vm.quality];

        return true;
    }
}
