using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native animation identities generated from the original repair components.</summary>
public static class BuildingRepairAnimationNames
{
    /// <summary>The original operation bubble's reset and entrance tracks.</summary>
    public const string bubbleEntrance = "BuildingRepairBubbleEntrance";

    /// <summary>The original operation bubble's committed checkmark and exit tracks.</summary>
    public const string bubbleFinish = "BuildingRepairBubbleFinish";

    /// <summary>The original main function button entrance.</summary>
    public const string confirmationEntrance = "BuildingRepairConfirmationEntrance";
}

/// <summary>Projects the original unbuilt operation onto Bubble plus its original world offset.</summary>
[DefaultExecutionOrder(50)]
public sealed class UIBuildingRepairBubble : UIWidget<VMBuildingRepairBubble>
{
    /// <summary>Explicit Home scene binding, supplied by the actual world owner.</summary>
    private HomeScene scene;

    /// <summary>Original in and out transitions authored through native animation APIs.</summary>
    [SerializeField]
    private Animation motion;

    /// <summary>Actual original operation control.</summary>
    [SerializeField]
    private Button repairButton;

    /// <summary>Original affordability outline on the cost text.</summary>
    [SerializeField]
    private Outline costOutline;

    /// <summary>Original IsFinish controller checkmark.</summary>
    [SerializeField]
    private GameObject finishMark;

    /// <summary>Whether actual feature and construction state permit this original operation.</summary>
    private bool eligible;

    /// <summary>Whether a real source flight owns this operation until commit or refusal.</summary>
    private bool busy;

    /// <summary>Whether the map or another facility covers world operations.</summary>
    private bool covered;

    /// <summary>Stops native tracks when the actual world page is released.</summary>
    public override void Deactive()
    {
        motion.Stop();
        scene = null;

        base.Deactive();
    }

    /// <summary>Connects original projection through the actual Home owner.</summary>
    /// <param name="world">Explicit actual scene adapter.</param>
    public void BindWorld(HomeScene world)
    {
        scene = world;
    }

    /// <summary>Identifies the actual original world operation without exposing its VM or Unity references.</summary>
    /// <param name="buildingId">Actual original building identity.</param>
    /// <returns>Whether this bound operation represents that building.</returns>
    public bool Represents(int buildingId)
    {
        return vm && vm.buildingId == buildingId;
    }

    /// <summary>Projects current configuration and affordability without spending.</summary>
    /// <param name="village">Unique progression and inventory owner.</param>
    /// <param name="tasks">Actual chapter receipts.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        bool previous = eligible;
        vm.displayedLevel = village.buildings.Level(vm.buildingId);
        var status = village.GetBuildingUpgradeStatus(vm.buildingId, tasks, vm.displayedLevel);
        eligible = vm.displayedLevel == 0 && (status == BuildingUpgradeStatus.Ready
            || status == BuildingUpgradeStatus.InsufficientMaterials || status == BuildingUpgradeStatus.ConditionUnmet);
        if (eligible)
        {
            var cost = village.buildings.GetUpgradeCosts(vm.buildingId)[0];
            bool enough = village.Count(cost.itemId) >= cost.amount;
            vm.Cost = "<color=" + (enough ? "#51DF25" : "#FF2B2B") + ">" + cost.amount + "</color>";
            vm.Icon = Config.Excel.homeBuildingItemConfig[cost.itemId].IconPath;
            costOutline.effectColor = enough ? new Color32(13, 55, 0, 255) : new Color32(80, 0, 0, 255);
        }

        if (!previous && eligible)
        {
            finishMark.SetActive(false);
            motion.Play(BuildingRepairAnimationNames.bubbleEntrance);
        }
    }

    /// <summary>Applies actual map or facility cover without changing progression.</summary>
    /// <param name="value">Whether this world operation is covered.</param>
    public void ShowCovered(bool value)
    {
        covered = value;
    }

    /// <summary>Locks only this actual operation while its source flight is still pending.</summary>
    /// <param name="value">Whether the source flight owns the button.</param>
    public void ShowBusy(bool value)
    {
        busy = value;
        repairButton.interactable = !value;
    }

    /// <summary>Plays the source completion after successful construction, independently of the building smoke.</summary>
    public void FinishRepair()
    {
        busy = false;
        repairButton.interactable = false;
        finishMark.SetActive(true);
        motion.Play(BuildingRepairAnimationNames.bubbleFinish);
    }

    /// <summary>Binds fresh original operation intentions once.</summary>
    /// <returns>Whether the operation control was bound.</returns>
    protected override bool Bind()
    {
        vm.RepairClick = OnRepairClick;

        return true;
    }

    /// <summary>Follows the source world mount using the existing Home camera projection.</summary>
    private void LateUpdate()
    {
        if (!vm || !scene)
            return;

        Vector3 screen = scene.GetBuildingRepairBubbleScreenPoint(vm.buildingId);
        var parent = (RectTransform)transform.parent;
        var rectangle = (RectTransform)transform;
        rectangle.anchoredPosition = new Vector2((screen.x / Screen.width - .5f) * parent.rect.width,
            (screen.y / Screen.height - .5f) * parent.rect.height);
        bool finishing = motion.IsPlaying(BuildingRepairAnimationNames.bubbleFinish);
        bool available = busy || finishing ? scene.CanContinueBuildingRepair() : scene.AcceptsInput();
        vm.Visible = (eligible || busy || finishing) && !covered && screen.z > 0 && available
            && scene.PlaceBuildingRepair(rectangle, (RectTransform)repairButton.transform);
    }

    /// <summary>Requests the original affordability check and real route before any flight.</summary>
    /// <param name="button">Actual original operation control.</param>
    /// <returns>Whether the fresh original interaction was requested.</returns>
    private bool OnRepairClick(Button button)
    {
        if (!vm || busy)
            return false;

        return Send(new ReqBuildingRepairNavigate { buildingId = vm.buildingId, expectedLevel = vm.displayedLevel });
    }
}
