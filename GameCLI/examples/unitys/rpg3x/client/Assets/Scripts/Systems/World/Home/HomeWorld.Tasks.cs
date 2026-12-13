using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Connects configured facility tasks to navigation and committed server interactions.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Facility the player explicitly requested to approach.</summary>
    private int pendingFacility;

    /// <summary>Facility awaiting its repair protocol result.</summary>
    private int requestedRepair;

    /// <summary>Guide the current configured task without interpreting task identities.</summary>
    /// <param name="taskId">Current task configuration.</param>
    /// <returns>Whether its interaction could be started.</returns>
    public bool GuideTask(int taskId)
    {
        var task = Config.Excel.taskConfig[taskId];
        if (!TaskParameters.IsFacility(task.Condition))
            return false;

        return InteractFacility(TaskParameters.Read(taskId).facilityId);
    }

    /// <summary>Approach a locked facility for its task, or describe its committed function.</summary>
    /// <param name="facilityId">Configured facility identity.</param>
    /// <returns>Whether navigation or the interaction was accepted.</returns>
    public bool InteractFacility(int facilityId)
    {
        if (state != PlayWorldState.Fight)
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var facility = Config.Excel.facilityConfig[facilityId];
        var name = CommonText.GetConfigured(facility.Name);
        if (master.IsFacilityUnlocked(facilityId))
        {
            return ShowTaskFeedback(name + "已解锁");
        }

        var task = master.tasks.GetCurrentTask();
        if (task == null || !TaskParameters.IsFacility(Config.Excel.taskConfig[task.taskId].Condition)
            || TaskParameters.Read(task.taskId).facilityId != facilityId)
            return ShowTaskFeedback("请先完成当前任务，再解锁" + name);

        if (master.tasks.GetStatus(task.taskId) == TaskStatus.Ready)
        {
            XPluginUtility.FireEvent(new TaskActionRequested());

            return true;
        }

        pendingFacility = facilityId;
        if (UpdateFacilityInteraction())
            return true;

        if (RequestMove(new Vector3(facility.X, facility.Y, facility.Z)))
        {
            pendingFacility = facilityId;

            return ShowTaskFeedback("正在前往" + name);
        }

        pendingFacility = 0;

        return ShowTaskFeedback("暂时无法到达" + name);
    }

    /// <summary>Apply committed facility visibility without changing the battle building health.</summary>
    public void RefreshFacilities()
    {
        requestedRepair = 0;
        presentation?.RefreshFacilities();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        logic?.SetUnlockedFacilities(master.GetUnlockedFacilities());
    }

    /// <summary>Commit a repair only after the building button is clicked in range.</summary>
    /// <param name="facilityId">Facility represented by the clicked button.</param>
    /// <returns>Whether a repair request was submitted.</returns>
    public bool RepairFacility(int facilityId)
    {
        if (state != PlayWorldState.Fight || requestedRepair != 0)
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task == null || Config.Excel.taskConfig[task.taskId].Condition != "RepairFacility")
            return false;

        var parameters = TaskParameters.Read(task.taskId);
        var facility = Config.Excel.facilityConfig[facilityId];
        if (parameters.facilityId != facilityId || !IsNearFacility(facility))
            return false;

        if (master.tasks.GetStatus(task.taskId) == TaskStatus.Active
            && parameters.costs.Any(cost => master.GetResourceValue(cost.id) < cost.number))
            return ShowTaskFeedback("资源不足，暂时无法修复" + CommonText.GetConfigured(facility.Name));

        requestedRepair = facilityId;
        StopMove();
        if (master.tasks.GetStatus(task.taskId) == TaskStatus.Ready)
        {
            XPluginUtility.FireEvent(new TaskActionRequested());
        }
        else
        {
            var position = logic.position;
            XPluginUtility.FireEvent(new TaskInteractRequested
            {
                taskId = task.taskId,
                facilityId = facilityId,
                xRaw = position.X.Raw,
                zRaw = position.Z.Raw
            });
        }

        return true;
    }

    /// <summary>Restore the repair button after a rejected server interaction.</summary>
    public void RejectRepair()
    {
        requestedRepair = 0;
    }

    /// <summary>Submit a single interaction when the logical actor reaches the configured range.</summary>
    /// <returns>Whether a pending interaction was submitted.</returns>
    private bool UpdateFacilityInteraction()
    {
        UpdateRepairPrompt();

        if (pendingFacility == 0 || logic == null)
            return false;

        var facility = Config.Excel.facilityConfig[pendingFacility];
        var position = logic.position;
        float x = position.X.Float - facility.X;
        float z = position.Z.Float - facility.Z;
        if (x * x + z * z > facility.Radius * facility.Radius * 0.81f)
            return false;

        pendingFacility = 0;
        StopMove();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task == null || master.tasks.GetStatus(task.taskId) != TaskStatus.Active)
            return false;

        if (Config.Excel.taskConfig[task.taskId].Condition == "RepairFacility")
            return true;

        var parameters = TaskParameters.Read(task.taskId);
        if (parameters.facilityId != facility.ID)
            return false;

        if (parameters.costs.Any(cost => master.GetResourceValue(cost.id) < cost.number))
            return ShowTaskFeedback("资源不足，暂时无法解锁" + CommonText.GetConfigured(facility.Name));

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            taskId = task.taskId,
            facilityId = facility.ID,
            xRaw = position.X.Raw,
            zRaw = position.Z.Raw
        });

        return true;
    }

    /// <summary>Show the current repair action only while the hero is in range.</summary>
    private void UpdateRepairPrompt()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        int facilityId = 0;
        if (task != null && Config.Excel.taskConfig[task.taskId].Condition == "RepairFacility")
        {
            var facility = Config.Excel.facilityConfig[TaskParameters.Read(task.taskId).facilityId];
            if (IsNearFacility(facility) && !master.IsFacilityUnlocked(facility.ID))
                facilityId = facility.ID;
        }

        presentation?.ShowRepairPrompt(facilityId, requestedRepair == 0, cameraView);
    }

    /// <summary>Check the current logical position against the configured interaction radius.</summary>
    /// <param name="facility">Requested facility.</param>
    /// <returns>Whether the hero is inside its interaction radius.</returns>
    private bool IsNearFacility(Config.Facility facility)
    {
        var position = logic.position;
        float x = position.X.Float - facility.X;
        float z = position.Z.Float - facility.Z;

        return x * x + z * z <= facility.Radius * facility.Radius;
    }

    /// <summary>Show task interaction feedback in the existing Home message area.</summary>
    /// <param name="message">Player-facing explanation.</param>
    /// <returns>Whether the current HUD accepted the message.</returns>
    private bool ShowTaskFeedback(string message)
    {
        return UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget)
            && widget.ShowSkillFeedback(message);
    }

}
