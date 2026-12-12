using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Expands only overflowing original building labels into the existing space above the catalog.</summary>
public sealed class BuildingPanelTextLayout : MonoBehaviour, ICanvasElement
{
    /// <summary>Original cost label and its saved native placement.</summary>
    [SerializeField]
    private TextSlot cost = new TextSlot();

    /// <summary>Original prerequisite label and its saved native placement.</summary>
    [SerializeField]
    private TextSlot requirement = new TextSlot();

    /// <summary>Authored empty space between the original header and catalog.</summary>
    [SerializeField]
    private RectTransform expandedArea;

    /// <summary>Actual catalog boundary below the header, including safe-area remapping.</summary>
    [SerializeField]
    private RectTransform catalog;

    /// <summary>Authored maximum expansion; actual available space may be smaller after remapping.</summary>
    [SerializeField]
    private float maximumHeight;

    /// <summary>Original single-currency background and icon, retained for the compact cost slot.</summary>
    [SerializeField]
    private Graphic[] costDecorations;

    /// <summary>Prevents recursive dirty callbacks caused by this layout's own rectangle change.</summary>
    private bool applying;

    /// <summary>Restores compact source geometry or wraps the complete actual text in the reserved area.</summary>
    /// <returns>Whether this call applied the layout synchronously; false while an outer application owns it.</returns>
    public bool Refresh()
    {
        if (applying)
            return false;

        if (!CanvasUpdateRegistry.IsRebuildingLayout())
            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);

        return ApplyTextLayout();
    }

    /// <summary>Measures final safe-area positions in the existing UGUI layout pass, before graphic rebuilding.</summary>
    /// <param name="executing">Current native Canvas layout stage.</param>
    public void Rebuild(CanvasUpdate executing)
    {
        if (executing == CanvasUpdate.PostLayout && isActiveAndEnabled)
            ApplyTextLayout();
    }

    /// <summary>Completes the required native layout interface without owning another operation.</summary>
    public void LayoutComplete()
    {
    }

    /// <summary>Completes the required native graphic interface; this element registers only for layout.</summary>
    public void GraphicUpdateComplete()
    {
    }

    /// <summary>Uses the native Unity lifetime check required by the UGUI layout queue.</summary>
    /// <returns>Whether the native layout owner has been destroyed.</returns>
    public bool IsDestroyed()
    {
        return this == null;
    }

    /// <summary>Applies the actual serialized header/catalog bounds with a local dirty-callback recursion guard.</summary>
    /// <returns>Whether this application completed; false when an outer application already owns the layout.</returns>
    private bool ApplyTextLayout()
    {
        if (applying)
            return false;

        applying = true;
        var header = (RectTransform)expandedArea.parent;
        var bottom = header.InverseTransformPoint(
            catalog.TransformPoint(new Vector2(catalog.rect.xMin, catalog.rect.yMax)));
        float available = header.rect.yMax + expandedArea.anchoredPosition.y - bottom.y - 16;
        expandedArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(0, Mathf.Min(maximumHeight, available)));
        bool expandedCost = cost.Apply();
        requirement.Apply();
        foreach (var graphic in costDecorations)
            graphic.enabled = !expandedCost;

        applying = false;

        return true;
    }

    /// <summary>Subscribes to the actual UGUI text-change notification without polling the page.</summary>
    private void OnEnable()
    {
        cost.Subscribe(OnTextChanged);
        requirement.Subscribe(OnTextChanged);
        Refresh();
    }

    /// <summary>Releases only this component's paired UGUI callbacks.</summary>
    private void OnDisable()
    {
        CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);
        cost.Unsubscribe(OnTextChanged);
        requirement.Unsubscribe(OnTextChanged);
    }

    /// <summary>Recomputes after an actual owning viewport resize, without polling the screen.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled)
            Refresh();
    }

    /// <summary>Responds only to the existing UGUI dirty-vertices notification.</summary>
    private void OnTextChanged()
    {
        Refresh();
    }

    /// <summary>Retains one source label's geometry and typography without duplicating a VM value.</summary>
    [Serializable]
    private sealed class TextSlot
    {
        /// <summary>Existing formally bound text component.</summary>
        [SerializeField]
        private Text text;

        /// <summary>Explicit nonoverlapping expanded slot for this particular source page and text.</summary>
        [SerializeField]
        private RectTransform expandedArea;

        /// <summary>Original top-left placement within the unchanged parent.</summary>
        [SerializeField]
        private Vector2 position;

        /// <summary>Original label rectangle.</summary>
        [SerializeField]
        private Vector2 size;

        /// <summary>Original label alignment.</summary>
        [SerializeField]
        private TextAnchor alignment;

        /// <summary>Original best-fit policy.</summary>
        [SerializeField]
        private bool bestFit;

        /// <summary>Original minimum font size.</summary>
        [SerializeField]
        private int minimumFont;

        /// <summary>Original maximum font size.</summary>
        [SerializeField]
        private int maximumFont;

        /// <summary>Attaches the owner's real text dirty callback.</summary>
        /// <param name="callback">Paired owner callback.</param>
        public void Subscribe(UnityAction callback)
        {
            text.RegisterDirtyVerticesCallback(callback);
        }

        /// <summary>Releases the same owner's callback.</summary>
        /// <param name="callback">Previously attached owner callback.</param>
        public void Unsubscribe(UnityAction callback)
        {
            text.UnregisterDirtyVerticesCallback(callback);
        }

        /// <summary>Measures actual rich text with the existing UGUI generator and applies only its own rectangle.</summary>
        /// <returns>Whether the source label needs the expanded presentation.</returns>
        public bool Apply()
        {
            var settings = text.GetGenerationSettings(size);
            settings.resizeTextForBestFit = false;
            settings.fontSize = bestFit ? minimumFont : text.fontSize;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            float height = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings)
                / text.pixelsPerUnit;
            bool expanded = height > size.y + .5f;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = rect.anchorMin;
            text.resizeTextForBestFit = expanded || bestFit;
            text.resizeTextMinSize = expanded ? 20 : minimumFont;
            text.resizeTextMaxSize = expanded ? text.fontSize : maximumFont;
            text.alignment = expanded ? TextAnchor.UpperLeft : alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            if (expanded)
            {
                var parent = (RectTransform)rect.parent;
                var point = parent.InverseTransformPoint(
                    expandedArea.TransformPoint(new Vector2(expandedArea.rect.xMin, expandedArea.rect.yMax)));
                rect.anchoredPosition = (Vector2)point - new Vector2(parent.rect.xMin, parent.rect.yMax);
                rect.sizeDelta = expandedArea.rect.size;
            }
            else
            {
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }

            return expanded;
        }
    }
}
