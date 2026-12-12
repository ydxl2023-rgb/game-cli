using UnityEngine;

/// <summary>Keeps the original portrait result composition fully visible within the current safe viewport.</summary>
public sealed class BattleSettlementViewport : MonoBehaviour
{
    /// <summary>Original720 by1560 composition, authored in1080-width canvas units.</summary>
    [SerializeField]
    private RectTransform content;

    /// <summary>Fits the authored composition inside an explicit physical safe rectangle.</summary>
    /// <param name="safe">Safe rectangle in current physical screen coordinates.</param>
    public void Apply(Rect safe)
    {
        var root = (RectTransform)transform;
        float width = root.rect.width * safe.width / Screen.width;
        float height = root.rect.height * safe.height / Screen.height;
        float scale = Mathf.Min(width / 1080, height / 2340);
        content.localScale = Vector3.one * scale;
        content.anchoredPosition = new Vector2(
            ((safe.center.x / Screen.width) - .5f) * root.rect.width,
            ((safe.center.y / Screen.height) - .5f) * root.rect.height);
    }

    /// <summary>Fits the fixed original composition without clipping its original return control.</summary>
    private void LateUpdate()
    {
        Apply(Screen.safeArea);
    }

}
