using UnityEngine;

/// <summary>Applies device insets to authored regions without reparenting animated UI objects.</summary>
public sealed class SafeAreaLayout : MonoBehaviour
{
    /// <summary>Original anchors of one region relative to its existing parent.</summary>
    [System.Serializable]
    private sealed class Region
    {
        /// <summary>Existing foreground rectangle receiving the safe-area mapping.</summary>
        [SerializeField]
        private RectTransform target;

        /// <summary>Authored lower anchor before device insets.</summary>
        [SerializeField]
        private Vector2 minimum;

        /// <summary>Authored upper anchor before device insets.</summary>
        [SerializeField]
        private Vector2 maximum;

        /// <summary>Whether this background continues behind the bottom device inset.</summary>
        [SerializeField]
        private bool includeBottomInset;

        /// <summary>Updates this region while retaining its authored offsets.</summary>
        /// <param name="area">Normalized safe rectangle in the owning viewport.</param>
        /// <param name="viewport">Full-screen rectangle owning these regions.</param>
        public void Apply(Rect area, RectTransform viewport)
        {
            var parent = (RectTransform)target.parent;
            if (area == new Rect(0, 0, 1, 1) || parent.rect.width <= 0 || parent.rect.height <= 0)
            {
                target.anchorMin = minimum;
                target.anchorMax = maximum;
            }
            else
            {
                Vector2 lower = viewport.rect.min + Vector2.Scale(viewport.rect.size, area.min);
                Vector2 upper = viewport.rect.min + Vector2.Scale(viewport.rect.size, area.max);
                Vector2 localLower = parent.InverseTransformPoint(viewport.TransformPoint(lower));
                Vector2 localUpper = parent.InverseTransformPoint(viewport.TransformPoint(upper));
                Vector2 safeMin = new Vector2(
                    Mathf.Clamp01((localLower.x - parent.rect.xMin) / parent.rect.width),
                    Mathf.Clamp01((localLower.y - parent.rect.yMin) / parent.rect.height));
                Vector2 safeMax = new Vector2(
                    Mathf.Clamp01((localUpper.x - parent.rect.xMin) / parent.rect.width),
                    Mathf.Clamp01((localUpper.y - parent.rect.yMin) / parent.rect.height));
                if (includeBottomInset)
                {
                    Vector2 screenBottom = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
                    safeMin.y = (screenBottom.y - parent.rect.yMin) / parent.rect.height;
                }
                Vector2 size = safeMax - safeMin;
                target.anchorMin = safeMin + Vector2.Scale(minimum, size);
                target.anchorMax = safeMin + Vector2.Scale(maximum, size);
            }
        }
    }

    /// <summary>Explicitly bound regions; backgrounds and world projections remain full-screen.</summary>
    [SerializeField]
    private Region[] regions = System.Array.Empty<Region>();

    /// <summary>Backgrounds that cover the owning viewport despite an inset foreground parent.</summary>
    [SerializeField]
    private RectTransform[] fullScreenRegions = System.Array.Empty<RectTransform>();

    /// <summary>Last physical safe rectangle applied by this component.</summary>
    private Rect previousArea;

    /// <summary>Last physical resolution used to normalize insets.</summary>
    private Vector2Int previousSize;

    /// <summary>Last owning viewport size, including changes after initial attachment.</summary>
    private Vector2 previousViewportSize;

    /// <summary>Maps original anchors into a normalized safe rectangle.</summary>
    /// <param name="area">Device safe rectangle expressed in normalized full-screen coordinates.</param>
    public void Apply(Rect area)
    {
        var viewport = (RectTransform)transform;
        foreach (var region in regions)
            region.Apply(area, viewport);
        foreach (var background in fullScreenRegions)
        {
            var parent = (RectTransform)background.parent;
            if (parent.rect.width > 0 && parent.rect.height > 0)
            {
                Vector2 lower = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
                Vector2 upper = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
                background.anchorMin = new Vector2((lower.x - parent.rect.xMin) / parent.rect.width,
                    (lower.y - parent.rect.yMin) / parent.rect.height);
                background.anchorMax = new Vector2((upper.x - parent.rect.xMin) / parent.rect.width,
                    (upper.y - parent.rect.yMin) / parent.rect.height);
                background.offsetMin = background.offsetMax = Vector2.zero;
            }
        }
    }

    /// <summary>Applies current device insets when this page opens.</summary>
    private void OnEnable()
    {
        ApplyScreen();
    }

    /// <summary>Reapplies insets after an actual screen or safe-area change.</summary>
    private void LateUpdate()
    {
        if (previousArea != Screen.safeArea || previousSize.x != Screen.width || previousSize.y != Screen.height
            || previousViewportSize != ((RectTransform)transform).rect.size)
            ApplyScreen();
    }

    /// <summary>Converts the current physical safe area without altering positions or animation bindings.</summary>
    /// <returns>Whether a valid physical viewport was available.</returns>
    private bool ApplyScreen()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
            return false;

        previousArea = Screen.safeArea;
        previousSize = new Vector2Int(Screen.width, Screen.height);
        previousViewportSize = ((RectTransform)transform).rect.size;
        Apply(new Rect(previousArea.x / Screen.width, previousArea.y / Screen.height,
            previousArea.width / Screen.width, previousArea.height / Screen.height));

        return true;
    }
}
