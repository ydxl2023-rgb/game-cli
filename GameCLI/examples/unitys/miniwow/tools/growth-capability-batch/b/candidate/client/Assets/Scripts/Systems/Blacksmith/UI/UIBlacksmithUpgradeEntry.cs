using System;
using Oathx.Widget;
using UnityEngine;

/// <summary>Projects one formula unlocked by an already committed forge upgrade.</summary>
public sealed class UIBlacksmithUpgradeEntry : UIWidget<VMBlacksmithUpgradeEntry>
{
    /// <summary>Original packed icon rectangle inside the untrimmed CommonEquipment canvas.</summary>
    [SerializeField]
    private RectTransform icon;

    /// <summary>Original packed geometry for the configured product formulas.</summary>
    [SerializeField]
    private IconGeometry[] geometry;

    /// <summary>Original sprite dimensions keyed by stable recipe identity.</summary>
    [Serializable]
    private sealed class IconGeometry
    {
        /// <summary>Actual configured recipe identity.</summary>
        public int recipeId;

        /// <summary>Original untrimmed image dimensions.</summary>
        public Vector2 originalSize;

        /// <summary>Original top-left trim offset.</summary>
        public Vector2 offset;

        /// <summary>Actual packed sprite dimensions.</summary>
        public Vector2 packedSize;
    }

    /// <summary>Preserves the source sprite's trim margins after the framework binds its actual icon.</summary>
    /// <returns>Whether the original packed geometry was applied.</returns>
    protected override bool Bind()
    {
        var original = Array.Find(geometry, row => row.recipeId == vm.recipeId);
        if (original == null)
            throw new InvalidOperationException("A configured upgrade formula has no original sprite geometry.");

        icon.anchorMin = new Vector2(original.offset.x / original.originalSize.x,
            1 - (original.offset.y + original.packedSize.y) / original.originalSize.y);
        icon.anchorMax = new Vector2((original.offset.x + original.packedSize.x) / original.originalSize.x,
            1 - original.offset.y / original.originalSize.y);
        icon.offsetMin = Vector2.zero;
        icon.offsetMax = Vector2.zero;

        return true;
    }
}
