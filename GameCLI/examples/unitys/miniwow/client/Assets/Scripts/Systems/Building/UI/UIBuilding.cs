using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Returns from a building's original progression panel.</summary>
public sealed class ReqBuildingClose : UIRequestEvent { }

/// <summary>Confirms exactly the construction or upgrade displayed by the original building panel.</summary>
public sealed class ReqBuildingUpgrade : UIRequestEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Committed level visible when this intention was created.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Follows the current building's original prerequisite navigation.</summary>
public sealed class ReqBuildingUpgradeGo : UIRequestEvent
{
    /// <summary>Displayed original building identity.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Closes the committed nonweapon forge result.</summary>
public sealed class ReqBuildingResultClose : UIRequestEvent { }

/// <summary>Requests the original operation-bubble route after its displayed affordability check.</summary>
public sealed class ReqBuildingRepairNavigate : UIRequestEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Actual displayed unbuilt input.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Confirms the original nearby type-three main function button.</summary>
public sealed class ReqBuildingRepairConfirm : UIRequestEvent
{
    /// <summary>Original nearby building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Actual displayed unbuilt input.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Closes the original nearby confirmation on range exit or explicit cancellation.</summary>
public sealed class ReqBuildingRepairCancel : UIRequestEvent { }

/// <summary>Projects the original building panel and unlocked formula outputs.</summary>
[Config("Assets/Data/Widgets/Building/UIBuilding.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBuilding : UIWidget<VMBuilding>
{
    /// <summary>Existing original transient TipsBar owner.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Original affordable-upgrade loop.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeGlow;

    /// <summary>Original committed upgrade one-shot.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeEffect;

    /// <summary>Whether the current confirmation is still waiting for its refusal or result to finish.</summary>
    private bool upgradePending;

    /// <summary>Releases only owned presentation when the page closes.</summary>
    public override void Deactive()
    {
        upgradeGlow.gameObject.SetActive(false);
        upgradeEffect.gameObject.SetActive(false);

        base.Deactive();
    }

    /// <summary>Projects one actual building without changing game state.</summary>
    /// <param name="village">Actual shared village state.</param>
    /// <param name="tasks">Claimed chapter task receipts.</param>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>Whether the initialized page accepted the projection.</returns>
    public bool Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks, int buildingId)
    {
        if (!vm)
            return false;

        vm.buildingId = buildingId;
        vm.displayedLevel = village.buildings.Level(buildingId);
        var status = village.GetBuildingUpgradeStatus(buildingId, tasks, vm.displayedLevel);
        vm.BuildingTitle = BuildingPresentation.Title(buildingId, vm.displayedLevel);
        vm.Gold = village.Count(70001).ToString();
        vm.MaximumVisible = status == BuildingUpgradeStatus.MaximumLevel;
        vm.UpgradeVisible = status == BuildingUpgradeStatus.Ready
            || status == BuildingUpgradeStatus.InsufficientMaterials || status == BuildingUpgradeStatus.ConditionUnmet
            || status == BuildingUpgradeStatus.MissingConfiguration || status == BuildingUpgradeStatus.Unavailable;
        vm.UpgradeAvailable = status == BuildingUpgradeStatus.Ready
            || status == BuildingUpgradeStatus.InsufficientMaterials;
        vm.UpgradeRequirementVisible = status == BuildingUpgradeStatus.ConditionUnmet
            || status == BuildingUpgradeStatus.MissingConfiguration || status == BuildingUpgradeStatus.Unavailable;
        vm.UpgradeRequirement = status == BuildingUpgradeStatus.MissingConfiguration
            ? CommonText.Get(Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING)
            : status == BuildingUpgradeStatus.Unavailable ? CommonText.Get(Config.Excel.TEXT_BUILDING_NOT_AVAILABLE)
            : BuildingPresentation.Requirements(village, tasks, buildingId);
        vm.UpgradeCost = vm.UpgradeAvailable ? BuildingPresentation.Costs(village, buildingId) : string.Empty;
        upgradeGlow.gameObject.SetActive(status == BuildingUpgradeStatus.Ready);
        RefreshFormulas(village);

        return true;
    }

    /// <summary>Refreshes the existing page from committed state.</summary>
    /// <param name="village">Actual shared village state.</param>
    /// <param name="tasks">Claimed chapter task receipts.</param>
    /// <returns>Whether the initialized page accepted the projection.</returns>
    public bool Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        if (!vm)
            return false;

        return Invalidate(village, tasks, vm.buildingId);
    }

    /// <summary>Displays the current refusal through the original transient bar.</summary>
    /// <param name="textId">Actual localized rejection.</param>
    /// <returns>Whether the initialized page displayed the rejection.</returns>
    public bool ShowFeedback(int textId)
    {
        if (!vm)
            return false;

        vm.TransientFeedback = CommonText.Get(textId);
        feedbackMotion.Play();

        return true;
    }

    /// <summary>Plays the original successful-upgrade emitters after the durable commit.</summary>
    public void PlayUpgrade()
    {
        upgradeEffect.Play();
    }

    /// <summary>Releases this page's confirmation after refusal or closing the committed result.</summary>
    public void CompleteUpgrade()
    {
        upgradePending = false;
    }

    /// <summary>Binds fresh semantic intentions once.</summary>
    /// <returns>Whether the original controls were bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqBuildingClose>;
        vm.UpgradeClick = OnUpgradeClick;
        vm.UpgradeGo = OnUpgradeGo;

        return true;
    }

    /// <summary>Preserves existing list bindings while the actual formula identities are unchanged.</summary>
    /// <param name="village">Committed normal-formula owner.</param>
    /// <returns>Whether the current formula output is projected.</returns>
    private bool RefreshFormulas(HomeVillageEntity village)
    {
        int[] ids = village.buildings.GetNormalFormula(vm.buildingId);
        if (vm.Formulas == null)
            vm.Formulas = new VList<VMBuildingFormula>();

        if (vm.Formulas.Count == ids.Length
            && ids.Select((id, index) => vm.Formulas[index].formulaId == id).All(matches => matches))
            return true;

        vm.Formulas.Clear();
        foreach (int id in ids)
        {
            var definition = Config.Excel.homeBuildingFormulaConfig[id];

            var row = new VMBuildingFormula
            {
                formulaId = id,
                Icon = definition.IconPath,
                Title = CommonText.Get(definition.NameTextID)
            };

            vm.Formulas.Add(row);
        }

        return true;
    }

    /// <summary>Submits the exact displayed input level for a fresh transaction check.</summary>
    /// <param name="button">Original confirmation control.</param>
    /// <returns>Whether a fresh intention was dispatched.</returns>
    private bool OnUpgradeClick(Button button)
    {
        if (!vm)
            return false;

        if (upgradePending)
            return false;

        upgradePending = true;

        return Send(new ReqBuildingUpgrade { buildingId = vm.buildingId, expectedLevel = vm.displayedLevel });
    }

    /// <summary>Requests navigation without modifying any prerequisite.</summary>
    /// <param name="button">Original contextual guide control.</param>
    /// <returns>Whether a fresh intention was dispatched.</returns>
    private bool OnUpgradeGo(Button button)
    {
        if (!vm)
            return false;

        return Send(new ReqBuildingUpgradeGo { buildingId = vm.buildingId });
    }
}
