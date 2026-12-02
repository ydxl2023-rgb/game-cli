using Oathx.Widget;

/// <summary>Requests the original village progression page.</summary>
public sealed class ReqHomeSettlement : UIRequestEvent { }

/// <summary>Requests closure of the village progression page.</summary>
public sealed class ReqHomeSettlementClose : UIRequestEvent { }

/// <summary>Requests the configured village upgrade transaction.</summary>
public sealed class ReqHomeSettlementUpgrade : UIRequestEvent { }

/// <summary>Projects original settlement configuration and actual upgrade requirements.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeSettlement.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeSettlement : UIWidget<VMHomeSettlement>
{
    /// <summary>Projects the committed village level and its configured preview.</summary>
    /// <param name="village">Committed village data.</param>
    /// <param name="tasks">Actual task receipts.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        var current = Config.Excel.homeSettlementConfig[village.settlementLevel];
        vm.CurrentRank = current.RankPath;
        vm.CurrentLevel = current.RankLevelPath;
        vm.CurrentName = current.NamePath;
        vm.Benefit1Icon = current.Benefit1Path;
        vm.Benefit1Text = CommonText.Get(current.Benefit1TextID);
        vm.Benefit2Icon = current.Benefit2Path;
        vm.Benefit2Text = CommonText.Get(current.Benefit2TextID);
        vm.Benefit3Visible = current.Benefit3TextID != 0;
        if (vm.Benefit3Visible)
        {
            vm.Benefit3Icon = current.Benefit3Path;
            vm.Benefit3Text = CommonText.Get(current.Benefit3TextID);
        }

        vm.NextVisible = Config.Excel.homeSettlementConfig.TryGetValue(current.ID + 1, out var next);
        if (!vm.NextVisible)
            return;

        vm.NextRank = next.RankPath;
        vm.NextLevel = next.RankLevelPath;
        vm.NextName = next.NamePath;
        vm.Cost = next.Cost.ToString();
        bool met = village.CanUpgradeSettlement(tasks);
        vm.RequirementMet = met;
        string condition = next.RequiredTaskID != 0
            ? string.Format(CommonText.Get(Config.Excel.TEXT_SETTLEMENT_TASK),
                Config.Excel.taskConfig[next.RequiredTaskID].Name)
            : string.Format(CommonText.Get(Config.Excel.TEXT_SETTLEMENT_BOSS), next.RequiredBossID);
        vm.Requirement = "<color=" + (met ? "#45C62C" : "#FD2B2B") + ">" + condition + "</color>";
        vm.Feedback = string.Empty;
    }

    /// <summary>Shows a rejected transaction without fabricating progress.</summary>
    /// <param name="textId">The entity's localized rejection.</param>
    public void ShowFeedback(int textId)
    {
        vm.Feedback = CommonText.Get(textId);
    }

    /// <summary>Binds localized headings and named user intentions.</summary>
    /// <returns>Whether the bindings are installed.</returns>
    protected override bool Bind()
    {
        vm.Title = CommonText.Get(Config.Excel.TEXT_SETTLEMENT_TITLE);
        vm.PreviewTitle = CommonText.Get(Config.Excel.TEXT_SETTLEMENT_PREVIEW);
        vm.RequirementsTitle = CommonText.Get(Config.Excel.TEXT_SETTLEMENT_REQUIREMENTS);
        vm.UpgradeLabel = CommonText.Get(Config.Excel.TEXT_SETTLEMENT_UPGRADE);
        vm.CloseClick = Send<ReqHomeSettlementClose>;
        vm.UpgradeClick = Send<ReqHomeSettlementUpgrade>;

        return true;
    }
}
