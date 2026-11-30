using UnityEngine;

/// <summary>Keeps a centered popup and its external close button inside the viewport.</summary>
public sealed class HomePopupFit : MonoBehaviour
{
    /// <summary>The authored popup content scaled as one visual unit.</summary>
    [SerializeField]
    private RectTransform content;

    /// <summary>Symmetric bounds including controls outside the panel.</summary>
    [SerializeField]
    private Vector2 designBounds;

    /// <summary>Fits the popup when its widget opens.</summary>
    private void OnEnable()
    {
        Fit();
    }

    /// <summary>Reapplies fitting after viewport layout changes.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled)
            Fit();
    }

    /// <summary>Preserves authored proportions while keeping every control reachable.</summary>
    private void Fit()
    {
        var viewport = (RectTransform)transform;
        float scale = Mathf.Min(1f, viewport.rect.width / designBounds.x,
            viewport.rect.height / designBounds.y);
        content.localScale = Vector3.one * scale;
    }
}
