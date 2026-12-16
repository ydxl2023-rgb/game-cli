using UnityEngine;

/// <summary>Keeps authored Home controls inside the device safe area.</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class ViewportSafeArea : MonoBehaviour
{
    /// <summary>Optional noninteractive header under a stretched foreground container.</summary>
    [SerializeField]
    private RectTransform topBackground;

    /// <summary>The transform owned by this component.</summary>
    private RectTransform target;

    /// <summary>Last applied physical safe rectangle.</summary>
    private Rect previousArea;

    /// <summary>Last observed physical screen size.</summary>
    private Vector2Int previousSize;

    /// <summary>Initializes the component's own transform and applies current insets.</summary>
    private void OnEnable()
    {
        ApplyScreen();
    }

    /// <summary>Updates insets after a resolution or orientation change.</summary>
    private void LateUpdate()
    {
        if (previousArea != Screen.safeArea || previousSize.x != Screen.width || previousSize.y != Screen.height)
            ApplyScreen();
    }

    /// <summary>Converts physical screen insets into normalized canvas anchors.</summary>
    private void ApplyScreen()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        previousArea = Screen.safeArea;
        previousSize = new Vector2Int(Screen.width, Screen.height);

        Apply(new Rect(previousArea.xMin / Screen.width, previousArea.yMin / Screen.height,
            previousArea.width / Screen.width, previousArea.height / Screen.height));
    }

    /// <summary>Insets controls while extending the header to the physical viewport edges.</summary>
    /// <param name="area">Normalized foreground rectangle, shared by runtime and Editor previews.</param>
    public void Apply(Rect area)
    {
        if (area.width <= 0 || area.height <= 0)
            return;

        if (!target)
            target = GetComponent<RectTransform>();

        target.anchorMin = area.min;
        target.anchorMax = area.max;
        target.offsetMin = Vector2.zero;
        target.offsetMax = Vector2.zero;
        if (!topBackground)
            return;

        // Express the full screen in the stretched parent. Keep the authored lower edge in place.
        float bottom = topBackground.offsetMin.y;
        topBackground.anchorMin = new Vector2(-area.xMin / area.width, 1);
        topBackground.anchorMax = new Vector2((1 - area.xMin) / area.width, (1 - area.yMin) / area.height);
        topBackground.offsetMin = new Vector2(0, bottom);
        topBackground.offsetMax = Vector2.zero;
    }
}
