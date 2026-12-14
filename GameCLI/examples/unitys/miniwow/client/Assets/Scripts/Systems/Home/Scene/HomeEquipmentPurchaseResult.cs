using UnityEngine;
using UnityEngine.UI;
using System;

/// <summary>Holds the native original equipment bubble controls without loading or business ownership.</summary>
public sealed class HomeEquipmentPurchaseResult : MonoBehaviour
{
    /// <summary>Original auto-sized praise caption.</summary>
    [SerializeField]
    private Text content;

    /// <summary>Original speech background whose right edge remains fixed as content expands left.</summary>
    [SerializeField]
    private RectTransform backdrop;

    /// <summary>Original CommonEquipment mount following the caption's left edge.</summary>
    [SerializeField]
    private RectTransform equipment;

    /// <summary>Original item icon inside the source quality frame.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Original CommonEquipment quality-controller frame bound by native authoring.</summary>
    [SerializeField]
    private Image qualityFrame;

    /// <summary>Original tier label within CommonEquipment.</summary>
    [SerializeField]
    private Text tier;

    /// <summary>Authored original star images for the supported source item.</summary>
    [SerializeField]
    private Image[] stars;

    /// <summary>Preserved source right-edge gap between the text and item.</summary>
    [SerializeField]
    private float equipmentGap;

    /// <summary>Original source background padding beyond the caption width.</summary>
    [SerializeField]
    private float backgroundPadding;

    /// <summary>Original canvas size and trim offset for each currently supported native item Sprite.</summary>
    [SerializeField]
    private IconGeometry[] iconGeometry;

    /// <summary>Native original geometry for one packed item image, independent from its quality frame.</summary>
    [Serializable]
    private sealed class IconGeometry
    {
        /// <summary>Existing shared item Sprite whose GUID remains unchanged.</summary>
        public Sprite sprite;

        /// <summary>Original untrimmed source canvas dimensions.</summary>
        public Vector2 originalSize;

        /// <summary>Original top-left trim offset within that canvas.</summary>
        public Vector2 offset;
    }

    /// <summary>Shows only the actual equipped item and its original static configuration inputs.</summary>
    /// <param name="sprite">Original equipped item icon.</param>
    /// <param name="frame">Original configured equipment quality frame.</param>
    /// <param name="sourceTier">Original equipment tier.</param>
    /// <param name="sourceStars">Original equipment star count.</param>
    /// <param name="praise">Product-localized original praise phrase.</param>
    public void Show(Sprite sprite, Sprite frame, int sourceTier, int sourceStars, string praise)
    {
        icon.sprite = sprite;
        qualityFrame.sprite = frame;
        var geometry = Array.Find(iconGeometry, item => item.sprite == sprite);
        if (geometry == null)
        {
            Debug.LogWarning("An equipped item has no authored original pixel geometry: " + sprite.name);

            return;
        }

        icon.rectTransform.anchorMin = new Vector2(geometry.offset.x / geometry.originalSize.x,
            1 - (geometry.offset.y + sprite.rect.height) / geometry.originalSize.y);
        icon.rectTransform.anchorMax = new Vector2((geometry.offset.x + sprite.rect.width) / geometry.originalSize.x,
            1 - geometry.offset.y / geometry.originalSize.y);
        icon.rectTransform.offsetMin = Vector2.zero;
        icon.rectTransform.offsetMax = Vector2.zero;
        tier.text = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LEVEL), sourceTier * 10);
        content.text = praise;
        float width = content.preferredWidth;
        content.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        backdrop.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + backgroundPadding);
        equipment.anchoredPosition = new Vector2(content.rectTransform.anchoredPosition.x - width + equipmentGap,
            equipment.anchoredPosition.y);
        for (int index = 0; index < stars.Length; index++)
        {
            var star = stars[index];
            star.gameObject.SetActive(index < sourceStars);
            var cell = (RectTransform)star.transform.parent;
            var center = equipment.rect.width * .5f;
            var offset = (index - sourceStars * .5f) * cell.rect.width;
            cell.anchoredPosition = new Vector2(center + offset, cell.anchoredPosition.y);
        }
    }
}
