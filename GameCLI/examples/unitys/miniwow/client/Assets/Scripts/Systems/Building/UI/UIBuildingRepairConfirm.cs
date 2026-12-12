using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Restores the original main function button's nearby type-three repair confirmation.</summary>
[Config("Assets/Data/Widgets/Building/UIBuildingRepairConfirm.prefab", WidgetLayer.center, cacheWidget: false)]
public sealed class UIBuildingRepairConfirm : UIWidget<VMBuildingRepairConfirm>
{
    /// <summary>Actual world used to close the source bottom button on original range exit.</summary>
    private HomeScene scene;

    /// <summary>Original type-three button, explicitly bound in the native prefab.</summary>
    [SerializeField]
    private Button confirmButton;

    /// <summary>Original cost outline following its actual enough controller state.</summary>
    [SerializeField]
    private Outline costOutline;

    /// <summary>Original FuncButton.in native tracks.</summary>
    [SerializeField]
    private Animation motion;

    /// <summary>Starts the original bottom function-button transition on actual activation.</summary>
    /// <returns>Whether the original confirmation became active.</returns>
    public override bool Active()
    {
        bool active = base.Active();
        motion.Play(BuildingRepairAnimationNames.confirmationEntrance);

        return active;
    }

    /// <summary>Releases only owned native transition playback.</summary>
    public override void Deactive()
    {
        motion.Stop();
        scene = null;

        base.Deactive();
    }

    /// <summary>Uses explicit current Home projection and range rules.</summary>
    /// <param name="world">Actual scene adapter.</param>
    public void BindWorld(HomeScene world)
    {
        scene = world;
    }

    /// <summary>Projects the real original target-level quote into type three.</summary>
    /// <param name="village">Actual progression and inventory.</param>
    /// <param name="tasks">Actual feature receipts.</param>
    /// <param name="buildingId">Original nearby building.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks, int buildingId)
    {
        vm.buildingId = buildingId;
        vm.displayedLevel = village.buildings.Level(buildingId);
        var costs = village.buildings.GetUpgradeCosts(buildingId);
        bool enough = costs.All(cost => village.Count(cost.itemId) >= cost.amount);
        vm.Cost = "<color=" + (enough ? "#FFFFFF" : "#FF2B2B") + ">"
            + string.Join(" / ", costs.Select(cost => cost.amount.ToString())) + "</color>";
        if (costs.Length > 0)
            vm.Icon = Config.Excel.homeBuildingItemConfig[costs[0].itemId].SmallIconPath;

        costOutline.effectColor = new Color32(125, 18, 18, 255);
        confirmButton.interactable = vm.displayedLevel == 0;
    }

    /// <summary>Refreshes the original nearby quote without replaying its entrance.</summary>
    /// <param name="village">Actual progression and inventory.</param>
    /// <param name="tasks">Actual feature receipts.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        Invalidate(village, tasks, vm.buildingId);
    }

    /// <summary>Binds the source confirmation once.</summary>
    /// <returns>Whether the original button was bound.</returns>
    protected override bool Bind()
    {
        vm.ConfirmClick = OnConfirmClick;

        return true;
    }

    /// <summary>Matches the original TriggerExitBuilding close without spending or mutating progress.</summary>
    private void LateUpdate()
    {
        if (scene && vm && (!scene.CanContinueBuildingRepair() || !scene.IsNpcEntryVisible(vm.buildingId)))
            Send(new ReqBuildingRepairCancel());
    }

    /// <summary>Requests only the actual nearby original confirmation.</summary>
    /// <param name="button">Original type-three control.</param>
    /// <returns>Whether the fresh confirmation was dispatched.</returns>
    private bool OnConfirmClick(Button button)
    {
        if (!vm)
            return false;

        return Send(new ReqBuildingRepairConfirm { buildingId = vm.buildingId, expectedLevel = vm.displayedLevel });
    }
}
