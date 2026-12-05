using Oathx.Widget;

/// <summary>Shows the original village upgrade result after its transaction commits.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeSettlementUpgrade.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIHomeSettlementUpgrade : UIWidget<VMHomeSettlementUpgrade>
{
    /// <summary>Projects the new rank and the benefits previewed at the previous level.</summary>
    /// <param name="village">The village whose level was committed successfully.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        if (!vm)
            return;

        var current = Config.Excel.homeSettlementConfig[village.settlementLevel];
        var previous = Config.Excel.homeSettlementConfig[current.ID - 1];
        vm.Rank = current.RankPath;
        vm.Level = current.RankLevelPath;
        vm.Benefit1Icon = previous.Benefit1Path;
        vm.Benefit1Text = CommonText.Get(previous.Benefit1TextID);
        vm.Benefit2Icon = previous.Benefit2Path;
        vm.Benefit2Text = CommonText.Get(previous.Benefit2TextID);
        vm.Benefit3Visible = previous.Benefit3TextID != 0;
        if (vm.Benefit3Visible)
        {
            vm.Benefit3Icon = previous.Benefit3Path;
            vm.Benefit3Text = CommonText.Get(previous.Benefit3TextID);
        }
    }

    /// <summary>Binds the original full-screen background close intention once.</summary>
    /// <returns>Whether the close action is bound.</returns>
    protected override bool Bind()
    {
        vm.ResultCloseClick = Send<ReqHomeSettlementResultClose>;

        return true;
    }
}
