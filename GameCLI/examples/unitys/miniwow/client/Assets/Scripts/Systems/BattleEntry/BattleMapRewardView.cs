using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the original CommonItem tier labels without replacing the page's icon loader.</summary>
public sealed class BattleMapRewardView : MonoBehaviour
{
    /// <summary>Original ItemTier labels in the configured preview order.</summary>
    [SerializeField]
    private Text[] tierLabels;

    /// <summary>Applies UICommonItem.Show tier visibility and material-level formatting.</summary>
    /// <param name="itemIds">Actual configured area-preview item identities.</param>
    public void Show(IReadOnlyList<int> itemIds)
    {
        for (int index = 0; index < tierLabels.Length; index++)
        {
            int tier = Config.Excel.shopGoodsConfig.Values.First(row => row.ItemID == itemIds[index]).Tier;
            tierLabels[index].transform.parent.gameObject.SetActive(tier != 0);
            tierLabels[index].text = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), tier * 10);
        }
    }
}
