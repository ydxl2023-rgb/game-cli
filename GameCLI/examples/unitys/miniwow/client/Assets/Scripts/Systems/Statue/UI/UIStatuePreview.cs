using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Inspect a real reward, or an unclaimed definition with no instance.</summary>
public sealed class ReqStatuePreview : UIRequestEvent
{
    /// <summary>Original seal definition.</summary>
    public int defId
    { get; set; }

    /// <summary>Stable granted identity, zero while previewing an unclaimed item.</summary>
    public long instanceId
    { get; set; }
}

/// <summary>Return to the same reward without changing its transaction state.</summary>
public sealed class ReqStatuePreviewClose : UIRequestEvent { }

/// <summary>Read-only Lord/StatuePreviewPage using the original detail component.</summary>
[Config("Assets/Data/Widgets/Statue/UIStatuePreview.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIStatuePreview : UIWidget<VMStatuePreview>
{
    /// <summary>Static image of the underlying reward.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Original quality title, outline and tier controller colors.</summary>
    [SerializeField]
    private Color[] qualityColors;

    /// <summary>Original title with its quality outline.</summary>
    [SerializeField]
    private Text titleLabel;

    /// <summary>Original tier label.</summary>
    [SerializeField]
    private Text tierLabel;

    /// <summary>Panel background resized to the actual number of rows.</summary>
    [SerializeField]
    private RectTransform sheet;

    /// <summary>Source quality controller images.</summary>
    [SerializeField]
    private Sprite[] qualityArt;

    /// <summary>Common seal borders.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Active quality header.</summary>
    [SerializeField]
    private Image header;

    /// <summary>Active item border.</summary>
    [SerializeField]
    private Image frame;

    /// <summary>Attribute name cells in the original list order.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Values for each bounded attribute cell.</summary>
    [SerializeField]
    private Text[] numbers;

    /// <summary>Source additional attributes panel.</summary>
    [SerializeField]
    private GameObject additional;

    /// <summary>Release the temporary reward screenshot.</summary>
    public override void Deactive()
    {
        backdrop.Release();

        base.Deactive();
    }

    /// <summary>Show either a configured preview or a committed item without rerolling.</summary>
    /// <param name="seal">Original definition.</param>
    /// <param name="instance">Granted snapshot, if present.</param>
    /// <returns>Whether the popup captured its parent.</returns>
    public bool Present(Config.Totem seal, TotemInstance instance)
    {
        vm.SealIcon = seal.IconPath;
        vm.SealName = UIStatue.Title(seal.Name);
        vm.SealTier = string.Format(CommonText.Get(Excel.TEXT_STATUE_TIER), seal.Tier);
        int offset = seal.Quality / 2 * 3;
        titleLabel.color = qualityColors[offset];
        titleLabel.GetComponent<Outline>().effectColor = qualityColors[offset + 1];
        tierLabel.color = qualityColors[offset + 2];
        frame.sprite = frames[seal.Quality / 2];
        header.sprite = qualityArt[seal.Quality / 2];
        int count = instance?.attrList.Count ?? Excel.totemConfig.Values.Where(row => row.Part == seal.Part
            && row.Tier == seal.Tier && row.Quality <= seal.Quality).Sum(row => row.AddNum);
        additional.SetActive(count > 0);
        float height = count == 0 ? 359 : 418 + count * 32;
        sheet.sizeDelta = new Vector2(347, height) * 1.5f;
        var panel = (RectTransform)sheet.parent;
        panel.anchoredPosition = new Vector2(360, -780 + (height - 530) / 2) * 1.5f;
        for (int i = 0; i < labels.Length; i++)
        {
            int slot = i % 3;
            bool visible = slot < (i < 3 ? seal.AttributeIDs.Count : count);
            labels[i].transform.parent.gameObject.SetActive(visible);
            if (!visible)
                continue;

            if (i < 3)
            {
                labels[i].text = UIStatue.AttributeName(seal.AttributeIDs[i]);
                numbers[i].text = seal.AttributeValues[i].ToString();
            }
            else if (instance == null)
            {
                labels[i].text = "???";
                numbers[i].text = "";
            }
            else
            {
                var attr = instance.attrList[slot];
                labels[i].text = UIStatue.AttributeName(attr.defId);
                numbers[i].text = UIStatue.AffixValue(attr);
            }
        }

        return backdrop.Capture(null);
    }

    /// <summary>Attach the standalone preview dismissal.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.DismissClick = Send<ReqStatuePreviewClose>;

        return true;
    }
}
