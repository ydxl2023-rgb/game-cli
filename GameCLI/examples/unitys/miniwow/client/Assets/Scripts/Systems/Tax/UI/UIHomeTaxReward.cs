using Oathx.Widget;

/// <summary>Owns the income instance of the original common reward popup.</summary>
[Config("Assets/Data/Widgets/Tax/UIHomeTaxReward.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeTaxReward : UIChapterReward
{
    /// <summary>Projects the committed income without dispatching chapter events.</summary>
    /// <param name="itemId">Gold item in the village.</param>
    /// <param name="amount">Combined committed balance.</param>
    /// <returns>Whether the common presentation accepted the grant.</returns>
    public bool ShowIncome(int itemId, long amount)
    {
        return ShowItem(itemId, amount);
    }

    /// <summary>Routes dismissal exclusively to the income owner.</summary>
    /// <returns>Whether the close intention is bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqIncomeRewardClose>;

        return true;
    }
}
