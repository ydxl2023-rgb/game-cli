using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects original settlement configuration and actual upgrade requirements.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeSettlement.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeSettlement : UIWidget<VMHomeSettlement>
{
    /// <summary>Original promotion button, disabled while its committed result owns input.</summary>
    [SerializeField]
    private Button upgradeButton;

    /// <summary>Existing original Top TipsBar presentation for actual click refusals.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Existing rank and benefit objects requiring a valid current configuration.</summary>
    [SerializeField]
    private GameObject[] configuredContent;

    /// <summary>The level represented by the current confirmation view.</summary>
    private int displayedLevel;

    /// <summary>Loads the visible rank and benefit sprites before the first frame.</summary>
    /// <param name="level">Committed village level.</param>
    /// <param name="complete">Receives the combined sprite load result.</param>
    public static void Prepare(int level, System.Action<bool> complete)
    {
        if (!Config.Excel.homeSettlementConfig.TryGetValue(level, out var current))
        {
            complete(true);

            return;
        }

        var paths = new System.Collections.Generic.List<string>
        {
            current.RankPath, current.RankLevelPath, current.NamePath,
            current.Benefit1Path, current.Benefit2Path
        };

        if (current.Benefit3TextID != 0)
            paths.Add(current.Benefit3Path);

        if (Config.Excel.homeSettlementConfig.TryGetValue(level + 1, out var next))
        {
            paths.Add(next.RankPath);
            paths.Add(next.RankLevelPath);
            paths.Add(next.NamePath);
        }

        WidgetSpritePath.Prepare(paths.Where(path => !string.IsNullOrEmpty(path)), complete);
    }

    /// <summary>Projects the committed village level and its configured preview.</summary>
    /// <param name="village">Committed village data.</param>
    /// <param name="tasks">Actual task receipts.</param>
    /// <param name="allowUpgrade">Whether the promotion result has released this confirmation.</param>
    /// <returns>Whether a configured current village row was projected to the initialized page.</returns>
    public bool Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks, bool allowUpgrade = true)
    {
        if (!vm)
            return false;

        bool configured = Config.Excel.homeSettlementConfig.TryGetValue(village.settlementLevel, out var current);
        foreach (var content in configuredContent)
            content.SetActive(configured);

        if (!configured)
        {
            vm.NextVisible = false;
            vm.Benefit3Visible = false;
            vm.RequirementMet = false;
            vm.Requirement = string.Empty;
            vm.Cost = string.Empty;
            upgradeButton.interactable = false;
            vm.Feedback = CommonText.Get(Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING);

            return false;
        }

        displayedLevel = current.ID;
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
        upgradeButton.interactable = vm.NextVisible && allowUpgrade;
        vm.Feedback = vm.NextVisible ? string.Empty : CommonText.Get(
            Config.Excel.homeSettlementConfig.Keys.Any(level => level > current.ID)
                ? Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING : Config.Excel.TEXT_BUILDING_MAXIMUM);
        if (!vm.NextVisible)
            return true;

        // A promotion projects the following shield while the result is entering.
        if (allowUpgrade && Config.Excel.homeSettlementConfig.TryGetValue(next.ID + 1, out var preview))
        {
            var paths = new[] { preview.RankPath, preview.RankLevelPath, preview.NamePath };

            WidgetSpritePath.Prepare(paths.Where(path => !string.IsNullOrEmpty(path)), loaded =>
            {
                if (!loaded)
                    Debug.LogWarning("Settlement preview art will be requested again on promotion.");
            });
        }

        vm.NextRank = next.RankPath;
        vm.NextLevel = next.RankLevelPath;
        vm.NextName = next.NamePath;
        vm.Cost = "<color=" + (village.Count(next.CostItemID) >= next.Cost ? "#FFFFFF" : "#FF2B2B")
            + ">" + next.Cost + "</color>";
        bool met = village.CanUpgradeSettlement(tasks);
        vm.RequirementMet = met;
        string condition = next.RequiredTaskID != 0
            ? string.Format(CommonText.Get(Config.Excel.TEXT_SETTLEMENT_TASK),
                Config.Excel.taskConfig[next.RequiredTaskID].Name)
            : CommonText.Get(next.RequiredBossConditionTextID);
        vm.Requirement = "<color=" + (met ? "#45C62C" : "#FD2B2B") + ">" + condition + "</color>";
        vm.Feedback = string.Empty;

        return true;
    }

    /// <summary>Shows a rejected transaction without fabricating progress.</summary>
    /// <param name="textId">The entity's localized rejection.</param>
    /// <returns>Whether the initialized page displayed the refusal.</returns>
    public bool ShowFeedback(int textId)
    {
        if (!vm)
            return false;

        if (textId == Config.Excel.TEXT_SETTLEMENT_GOLD || textId == Config.Excel.TEXT_SETTLEMENT_UNMET)
        {
            vm.TransientFeedback = CommonText.Get(textId);
            feedbackMotion.Play();

            return true;
        }

        vm.Feedback = CommonText.Get(textId);

        return true;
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
        vm.UpgradeClick = OnUpgradeClick;

        return true;
    }

    /// <summary>Freezes the displayed level and prevents a second pointer during result loading.</summary>
    /// <param name="button">Original promotion button.</param>
    /// <returns>Whether the synchronous business request was dispatched.</returns>
    private bool OnUpgradeClick(Button button)
    {
        upgradeButton.interactable = false;

        return Send(new ReqHomeSettlementUpgrade { expectedLevel = displayedLevel });
    }
}
