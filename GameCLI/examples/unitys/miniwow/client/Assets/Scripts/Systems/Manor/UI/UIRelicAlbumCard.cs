using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Interactive catalog card or read-only post-promotion entry.</summary>
public sealed class UIRelicAlbumCard : UIWidget<VMRelicAlbumCard>
{
    /// <summary>Quality tinted name.</summary>
    [SerializeField]
    private Text title;

    /// <summary>Membership projection.</summary>
    [SerializeField]
    private UIRelicAlbumSlot slot;

    /// <summary>Detail click.</summary>
    [SerializeField]
    private Button inspect;

    /// <summary>Fresh, progress and promotion markers.</summary>
    [SerializeField]
    private GameObject[] indicators;

    /// <summary>Star comparison.</summary>
    [SerializeField]
    private GameObject comparison;

    /// <summary>Previous rank.</summary>
    [SerializeField]
    private Text previous;

    /// <summary>New rank.</summary>
    [SerializeField]
    private Text current;

    /// <summary>Remove the click before releasing metadata.</summary>
    /// <param name="model">Model leaving the list.</param>
    public override void Unref(VM model)
    {
        inspect.onClick.RemoveListener(Inspect);
        base.Unref(model);
    }

    /// <summary>Project one bound row and install the appropriate interaction.</summary>
    /// <returns>Whether this card is bound.</returns>
    protected override bool Bind()
    {
        title.color = NameColor(vm.id);
        slot.Render(vm);
        indicators[0].SetActive(!vm.result && vm.fresh);
        indicators[1].SetActive(!vm.result && vm.progress);
        indicators[2].SetActive(!vm.result && vm.promote);
        comparison.SetActive(vm.result);
        if (vm.result)
        {
            previous.text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_RANK), vm.stars - 1);
            current.text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_RANK), vm.stars);
        }
        else
            inspect.onClick.AddListener(Inspect);

        return true;
    }

    /// <summary>Read the original RelicSetCell2 quality color for both catalog and set detail.</summary>
    /// <param name="id">Displayed relic identity.</param>
    /// <returns>Original caption color.</returns>
    internal static Color32 NameColor(int id)
    {
        int quality = Excel.relicDefinitionConfig[id].Quality;

        return quality == 2 ? new Color32(255, 166, 39, 255)
            : quality == 1 ? new Color32(254, 78, 241, 255) : new Color32(1, 208, 255, 255);
    }

    /// <summary>Open the definition visible at the time of the tap.</summary>
    private void Inspect()
    {
        Post(new ReqRelicAlbum { action = RelicAlbumAction.Inspect, id = vm.id, revision = vm.revision });
    }
}
