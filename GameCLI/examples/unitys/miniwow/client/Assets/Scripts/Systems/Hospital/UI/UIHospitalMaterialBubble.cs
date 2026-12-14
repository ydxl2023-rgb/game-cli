using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows the original CommonItemBubble subset used by a hospital's actual material shortage.</summary>
[Config("Assets/Data/Widgets/Hospital/UIHospitalMaterialBubble.prefab", WidgetLayer.mask, cacheWidget: false)]
public sealed class UIHospitalMaterialBubble : UIWidget<VMHospitalMaterialBubble>
{
    /// <summary>Existing SafeAreaLayout foreground mapping shared by real and representative device insets.</summary>
    [SerializeField]
    private RectTransform safeViewport;

    /// <summary>Original information body fitted around the clicked material.</summary>
    [SerializeField]
    private RectTransform panel;

    /// <summary>Original arrow pointing at the actual material card.</summary>
    [SerializeField]
    private RectTransform arrow;

    /// <summary>Original material image hidden until the bound artwork is ready.</summary>
    [SerializeField]
    private Image itemIcon;

    /// <summary>Original quality image hidden until the bound artwork is ready.</summary>
    [SerializeField]
    private Image qualityFrame;

    /// <summary>Actual displayed material, independent of a visible list index.</summary>
    private int materialId;

    /// <summary>Original material anchor measured from the safe viewport's bottom-left corner.</summary>
    private Vector2 materialAnchor;

    /// <summary>Releases the bubble's own artwork without modifying inventory or navigation.</summary>
    /// <param name="value">Actual information model being detached.</param>
    public override void Unref(VM value)
    {
        if (!vm || !ReferenceEquals(vm, value))
            return;

        base.Unref(value);
        materialId = 0;
        itemIcon.enabled = false;
        itemIcon.sprite = null;
        qualityFrame.enabled = false;
        qualityFrame.sprite = null;
    }

    /// <summary>Projects only the actual original item, committed count and entity-validated source.</summary>
    /// <param name="hospital">Hospital source-availability rule owner.</param>
    /// <param name="shop">Existing market catalog and feature owner.</param>
    /// <param name="village">Committed inventory owner.</param>
    /// <param name="tasks">Actual feature prerequisites.</param>
    /// <param name="itemId">Actual rejected recipe's material.</param>
    /// <param name="anchorScreen">The original offset on the real clicked material card.</param>
    public void Invalidate(HospitalEntity hospital, ShopEntity shop, HomeVillageEntity village,
        TaskCollectionEntity tasks, int itemId, Vector2 anchorScreen)
    {
        if (!vm)
            return;

        materialId = itemId;
        var item = Config.Excel.homeBuildingItemConfig[itemId];
        vm.ItemName = CommonText.Get(item.NameTextID);
        vm.ItemDescription = CommonText.Get(item.DescriptionTextID);
        vm.ItemIcon = item.IconPath;
        vm.QualityFrame = item.QualityFramePath;
        vm.ItemCount = string.Format(CommonText.Get(Config.Excel.TEXT_HOSPITAL_ITEM_COUNT), village.Count(itemId));
        vm.ItemLevel = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10);
        vm.SourceVisible = item.SourceGuideID != 0;
        vm.SourceText = vm.SourceVisible ? CommonText.Get(item.SourceTextID) : string.Empty;
        vm.SourceInteractable = hospital.CanNavigateMaterialSource(shop, tasks, itemId, village);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, vm.SourceVisible ? 540 : 420);
        var canvas = GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(safeViewport, anchorScreen, camera, out var point);
        materialAnchor = point - safeViewport.rect.min;

        PositionBubble();
    }

    /// <summary>Binds fresh intentions through this actual Widget's existing sender.</summary>
    /// <returns>Whether the bubble's controls were bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqHospitalMaterialBubbleClose>;
        vm.SourceClick = OnSource;

        return true;
    }

    /// <summary>Keeps original artwork and the clicked bottom-anchored material aligned across viewport changes.</summary>
    private void LateUpdate()
    {
        itemIcon.enabled = vm && itemIcon.sprite;
        qualityFrame.enabled = vm && qualityFrame.sprite;
        if (materialId != 0)
            PositionBubble();
    }

    /// <summary>Sends the actual material identity for source validation at the business boundary.</summary>
    /// <param name="button">Original underlined source control.</param>
    /// <returns>Whether the source intention was delivered.</returns>
    private bool OnSource(Button button)
    {
        return Send(new ReqHospitalMaterialSource { materialId = materialId });
    }

    /// <summary>Preserves the original vertical arrow choice and horizontal edge clamping in the safe viewport.</summary>
    private void PositionBubble()
    {
        Vector2 minimum = safeViewport.rect.min;
        Vector2 maximum = safeViewport.rect.max;
        Vector2 point = minimum + materialAnchor;
        bool above = point.y < (minimum.y + maximum.y) * .5f;
        float edge = arrow.rect.height;
        float x = Mathf.Clamp(point.x, minimum.x + panel.rect.width * .5f,
            maximum.x - panel.rect.width * .5f);
        float y = point.y + (above ? 1 : -1) * (edge + panel.rect.height * .5f);
        y = Mathf.Clamp(y, minimum.y + panel.rect.height * .5f, maximum.y - panel.rect.height * .5f);
        panel.anchoredPosition = new Vector2(x, y);
        arrow.anchorMin = new Vector2(.5f, above ? 0 : 1);
        arrow.anchorMax = arrow.anchorMin;
        arrow.anchoredPosition = new Vector2(point.x - x, (above ? -1 : 1) * edge * .5f);
        arrow.localRotation = Quaternion.Euler(0, 0, above ? 180 : 0);
    }
}
