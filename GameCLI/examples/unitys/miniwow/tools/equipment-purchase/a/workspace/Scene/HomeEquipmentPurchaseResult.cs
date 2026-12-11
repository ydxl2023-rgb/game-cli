using UnityEngine;
using UnityEngine.UI;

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

    /// <summary>Shows only the actual equipped item and its original static configuration inputs.</summary>
    /// <param name="sprite">Original equipped item icon.</param>
    /// <param name="sourceTier">Original equipment tier.</param>
    /// <param name="sourceStars">Original equipment star count.</param>
    /// <param name="praise">Product-localized original praise phrase.</param>
    public void Show(Sprite sprite, int sourceTier, int sourceStars, string praise)
    {
        icon.sprite = sprite;
        tier.text = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LEVEL), sourceTier * 10);
        content.text = praise;
        float width = content.preferredWidth;
        content.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        backdrop.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + backgroundPadding);
        equipment.anchoredPosition = new Vector2(content.rectTransform.anchoredPosition.x - width + equipmentGap,
            equipment.anchoredPosition.y);
        for (int index = 0; index < stars.Length; index++)
            stars[index].gameObject.SetActive(index < sourceStars);
    }
}
