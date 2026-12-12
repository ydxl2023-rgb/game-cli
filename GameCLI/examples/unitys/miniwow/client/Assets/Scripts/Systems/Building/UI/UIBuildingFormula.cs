using Oathx.Widget;
using UnityEngine;

/// <summary>Projects one original formula icon without creating a manufacturing action.</summary>
public sealed class UIBuildingFormula : UIWidget<VMBuildingFormula>
{
    /// <summary>Original trimmed icon rectangle within its untrimmed FGUI dimensions.</summary>
    [SerializeField]
    private RectTransform icon;

    /// <summary>Preserves the original FGUI trim margins for the represented paper item.</summary>
    /// <returns>Whether its actual source geometry was applied.</returns>
    protected override bool Bind()
    {
        var source = Config.Excel.homeBuildingFormulaConfig[vm.formulaId];
        icon.anchorMin = new Vector2((float)source.OffsetX / source.OriginalWidth,
            1f - (float)(source.OffsetY + source.PackedHeight) / source.OriginalHeight);
        icon.anchorMax = new Vector2((float)(source.OffsetX + source.PackedWidth) / source.OriginalWidth,
            1f - (float)source.OffsetY / source.OriginalHeight);
        icon.offsetMin = Vector2.zero;
        icon.offsetMax = Vector2.zero;

        return true;
    }
}
