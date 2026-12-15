using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the original CommonItem tier labels without replacing the page's icon loader.</summary>
public sealed class BattleMapRewardView : MonoBehaviour
{
    /// <summary>Original ItemTier labels in the configured preview order.</summary>
    [SerializeField]
    private Text[] tierLabels;

    /// <summary>Actual three source thumbnail icons, hidden when no configured item occupies that slot.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Actual three source quality frames, paired with the source thumbnail icons.</summary>
    [SerializeField]
    private Image[] frames;

    /// <summary>Applies UICommonItem.Show tier visibility and material-level formatting.</summary>
    /// <param name="itemIds">Actual configured area-preview item identities.</param>
    public void Show(IReadOnlyList<int> itemIds)
    {
        for (int index = 0; index < tierLabels.Length; index++)
        {
            bool visible = index < itemIds.Count;
            icons[index].gameObject.SetActive(visible);
            frames[index].gameObject.SetActive(visible);

            tierLabels[index].transform.parent.gameObject.SetActive(visible);
            if (!visible)
                continue;

            int tier = Config.Excel.homeBuildingItemConfig[itemIds[index]].Tier;
            tierLabels[index].transform.parent.gameObject.SetActive(tier != 0);
            tierLabels[index].text = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), tier * 10);
        }
    }

    /// <summary>Reserves the animated drop list including the spaces between its three rows.</summary>
    /// <param name="occupied">Map obstacles in world coordinates.</param>
    internal void ReservePreview(List<Rect> occupied)
    {
        foreach (var frame in frames)
        {
            if (!frame.isActiveAndEnabled)
                continue;

            var list = (RectTransform)frame.rectTransform.parent.parent;
            occupied.Add(BattleRandomMapCellView.WorldBounds(list));

            return;
        }
    }
}
