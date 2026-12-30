using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Set row with current and next unlock thresholds.</summary>
public sealed class UIRelicAlbumSet : UIWidget<VMRelicAlbumSet>
{
    /// <summary>Set title.</summary>
    [SerializeField]
    private Text title;

    /// <summary>Activation banner.</summary>
    [SerializeField]
    private Image ribbon;

    /// <summary>Up to three members.</summary>
    [SerializeField]
    private UIRelicAlbumSlot[] cells;

    /// <summary>Navigate from each set member.</summary>
    [SerializeField]
    private Button[] items;

    /// <summary>Full threshold list.</summary>
    [SerializeField]
    private Button info;

    /// <summary>Paired met and unmet captions.</summary>
    [SerializeField]
    private Text[] conditions;

    /// <summary>Paired met and unmet checks.</summary>
    [SerializeField]
    private GameObject[] states;

    /// <summary>Release listeners with the row.</summary>
    /// <param name="model">Detached model.</param>
    public override void Unref(VM model)
    {
        info.onClick.RemoveListener(Details);
        foreach (var item in items)
            item.onClick.RemoveAllListeners();

        base.Unref(model);
    }

    /// <summary>Bind members in configuration order and show two adjacent thresholds.</summary>
    /// <returns>Whether this row is bound.</returns>
    protected override bool Bind()
    {
        title.color = vm.tier < 0 ? new Color32(195, 195, 195, 255) : new Color32(255, 245, 219, 255);
        ribbon.color = vm.tier < 0 ? new Color32(178, 178, 178, 255) : new Color32(255, 255, 255, 255);
        info.onClick.AddListener(Details);
        for (int i = 0; i < items.Length; i++)
        {
            items[i].gameObject.SetActive(i < vm.members.Length);
            if (i >= vm.members.Length)
                continue;

            var entry = vm.members[i];
            cells[i].Render(entry);
            items[i].onClick.AddListener(() => Post(new ReqRelicAlbum
            {
                action = RelicAlbumAction.Inspect,
                id = entry.id,
                revision = entry.revision
            }));
        }

        int first = Mathf.Clamp(vm.tier, 0, 4);
        for (int i = 0; i < conditions.Length; i++)
        {
            int rank = first + i / 2;
            bool visible = (rank <= vm.tier) == (i % 2 == 0);
            conditions[i].text = CommonText.Get(7971000 + vm.id * 10 + rank);
            conditions[i].gameObject.SetActive(visible);
            states[i].SetActive(visible);
        }

        return true;
    }

    /// <summary>Request all star thresholds.</summary>
    private void Details()
    {
        Post(new ReqRelicAlbum { action = RelicAlbumAction.Set, id = vm.id, revision = vm.revision });
    }
}
