using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Forwards the actual catalog's safe-area size change to its explicitly bound header text layout.</summary>
public sealed class BuildingPanelTextBoundary : UIBehaviour
{
    /// <summary>The one owning generic building page's layout.</summary>
    [SerializeField]
    private BuildingPanelTextLayout owner;

    /// <summary>Recomputes only after the actual driven catalog rectangle changes.</summary>
    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();

        if (owner && owner.isActiveAndEnabled)
            owner.Refresh();
    }
}
