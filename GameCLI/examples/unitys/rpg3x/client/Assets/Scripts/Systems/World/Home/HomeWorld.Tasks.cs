using Oathx.Battle;
using Oathx.Battle.Maths;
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

    /// <summary>Current configured action, shared by navigation and the scene prompt.</summary>
    private TaskParameters activity;

    /// <summary>Task executing on the fixed clock, or zero while waiting for input.</summary>
    private int activeTaskId;

    /// <summary>Elapsed work at the interaction point.</summary>
    private f64 workTime;

    /// <summary>Start reconstruction only after the wood payment is committed.</summary>
    /// <param name="buildingId">Destroyed building identity.</param>
    public void Rebuild(int buildingId)
    {
        var world = inputWorld;
        battleThread.SendInput(() => world.RepairBuilding(buildingId));
        presentation.DeliverWood(buildingId);
    }

    /// <summary>Guide the current configured task without interpreting task identities.</summary>
    /// <param name="taskId">Current task configuration.</param>
    /// <returns>Whether its interaction could be started.</returns>
    public bool GuideTask(int taskId)
    {
        var task = Config.Excel.taskConfig[taskId];
        if (task.Condition == "CollectMail")
        {
            if (presentation.inbox && presentation.inbox.offer?.taskId == taskId)
                return OpenMail();

            return RequestMove(presentation.mailboxDestination);
        }

        if (task.Condition == "WaitForPeriod")
            return ShowTaskFeedback(TaskParameters.Read(taskId).caption);

        if (task.Condition == "TreatGuest" || task.Condition == "AdmitGuest")
        {
            var clinic = Config.Excel.facilityConfig[TaskParameters.Read(taskId).facilityId];

            return RequestMove(new Vector3(clinic.X, clinic.Y, clinic.Z));
        }

        if (task.Condition == "GatherHerb")
            return RequestMove(new Vector3(activity.pickupX, 0f, activity.pickupZ));

        if (task.Condition == "CollectResource" || task.Condition == "CollectRepairWood")
            return GuideWood();

        if (task.Condition == "IgniteCampfire" || task.Condition == "AddFuel")
            return GuideFire();

        if (task.Condition == "LearnSkill")
        {
            int skillId = TaskParameters.Read(taskId).skillId;
            if (hero.TryGetSkill(skillId, out var learned) && learned.level > 0)
                XPluginUtility.FireEvent(new TaskTalkFinished { taskId = taskId });
            else
                XPluginUtility.FireEvent(new ReqOpenSkill());

            return true;
        }

        if (!TaskParameters.IsFacility(task.Condition) && task.Condition != "ExtinguishFire"
            && task.Condition != "Expedition" && !TaskParameters.IsActivity(task.Condition))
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

        if (departure != null)
            return ShowTaskFeedback("出征中，请先结束战斗或撤退");

        presentation.CloseFormation();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var facility = Config.Excel.facilityConfig[facilityId];
        var name = CommonText.GetConfigured(facility.Name);
        CloseProduction();
        if (master.IsFacilityUnlocked(facilityId) && activity?.facilityId != facilityId)
        {
            if (facility.Function == "SpiritHealer")
                return RequestRevival(facility);

            if (!Recipes(master, facilityId).Any())
                return ShowTaskFeedback(name + "已解锁");
        }
        else
        {
            var task = master.tasks.GetCurrentTask();
            if (task == null || TaskParameters.Read(task.taskId).facilityId != facilityId)
                return ShowTaskFeedback("请先完成当前任务，再解锁" + name);

            if (master.tasks.GetStatus(task.taskId) == TaskStatus.Ready)
            {
                XPluginUtility.FireEvent(new TaskActionRequested());

                return true;
            }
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

    /// <summary>Restore workers from committed recruitment and facility access.</summary>
    private void RefreshWorkers(MasterEntity master)
    {
        var (taskId, job) = TaskParameters.Worker("GoldMine");
        var forge = Config.Excel.facilityConfig[job.requiredFacilityId];
        bool open = master.IsFacilityUnlocked(job.facilityId);
        presentation.goldMine.SetOpen(open, master.IsFacilityUnlocked(forge.ID));
        logic.miner.destinationId = forge.BuildingId;
        logic.miner.recruited = open && master.IsFacilityUnlocked(forge.ID)
            && master.tasks.GetStatus(taskId) == TaskStatus.Claimed;

        var (recruitId, mill) = TaskParameters.Worker("LumberMill");
        bool hired = master.IsFacilityUnlocked(mill.facilityId)
            && master.tasks.GetStatus(recruitId) == TaskStatus.Claimed;
        logic.SetLumberWork(Config.Excel.facilityConfig[mill.facilityId].BuildingId, hired ? mill.productionSeconds : 0);
    }

    /// <summary>Apply committed facility visibility without changing the battle building health.</summary>
    public void RefreshFacilities()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (requestedRepair != 0 && storyId != 0 && Config.Excel.taskConfig[storyId].Condition == "RepairFacility"
            && master.IsFacilityUnlocked(requestedRepair))
            presentation.DeliverFacilityWood(requestedRepair);

        int raid = 0;
        if (requestedRepair != 0 && activity != null && master.tasks.GetStatus(storyId) == TaskStatus.Claimed)
        {
            raid = activity.raidGroupId;
            if (activity.pickupRadius > 0)
            {
                var point = new Vector3(activity.pickupX, 0.75f, activity.pickupZ);
                presentation.FlyItem(point, chiefGround, true, Config.Excel.taskConfig[storyId].Rewards[0].Id);
            }

            foreach (var cost in activity.costs)
            {
                if (activity.autoDeliver || cost.id == 70001 || cost.id == Config.Excel.RESOURCE_WOOD
                    || cost.id == Config.Excel.RESOURCE_DIAMOND)
                    presentation.DeliverToNpc(requestedRepair, cost.id);
            }
        }

        requestedRepair = 0;
        presentation?.RefreshFacilities();
        logic?.SetUnlockedFacilities(master.GetUnlockedFacilities());
        RefreshWorkers(master);
        var task = master.tasks.GetCurrentTask();
        if (activeTaskId != task?.taskId)
            activeTaskId = 0;

        var condition = task == null ? null : Config.Excel.taskConfig[task.taskId].Condition;
        activity = TaskParameters.IsActivity(condition) || condition == "Expedition"
            ? TaskParameters.Read(task.taskId) : null;
        RefreshStory(master, task?.taskId ?? 0, condition);

        CloseProduction();
        RefreshDefenders();
        RefreshFireTask();
        if (fireRules != null)
            presentation.ShowHerb(activity?.pickupRadius > 0 ? activity : null);

        if (raid != 0)
            StartRaid(raid, "怪物来袭，和新伙伴一起守护小镇！");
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
        if (task != null && Config.Excel.taskConfig[task.taskId].Condition == "Expedition")
            return OpenFormation(master, facilityId);

        if (task != null && activity != null)
        {
            if (courier != null && courier.facilityId == facilityId)
                return ShowTaskFeedback("医师正在返回医院。");

            if (activity.dialogue != null && activeTaskId == 0
                && IsNearFacility(Config.Excel.facilityConfig[facilityId])
                && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
            {
                StopMove();
                int id = task.taskId;

                return hud.ShowDialogue(activity.dialogue, () =>
                {
                    if (storyId == id)
                        BeginActivity(id, facilityId, master);
                });
            }

            return BeginActivity(task.taskId, facilityId, master);
        }

        if (task != null && Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire")
            return CastAtFire(facilityId);

        if (task == null || Config.Excel.taskConfig[task.taskId].Condition != "RepairFacility")
            return false;

        var parameters = TaskParameters.Read(task.taskId);
        var facility = Config.Excel.facilityConfig[facilityId];
        if (parameters.facilityId != facilityId || !IsNearFacility(facility))
            return false;

        if (master.GetResourceValue(fireRules.resource) < fireRules.repairWood)
            return ShowTaskFeedback($"修复需要 {fireRules.repairWood} 份木材，请前往伐木场拾取。");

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
        if (care != null)
            carePhase = CarePhase.Inside;
        if (period == null && storyId != 0 && Config.Excel.taskConfig[storyId].Condition == "WaitForPeriod")
            period = TaskParameters.Read(storyId);

        if (activity?.clearSeconds > 0)
            presentation.ShowRescue(activity.rescueTaskId, false, false);

        RefreshFireTask();
    }

    /// <summary>Start a timed task or submit an instantaneous purchase or recruitment.</summary>
    /// <param name="taskId">Current task identity.</param>
    /// <param name="facilityId">Clicked scene anchor.</param>
    /// <param name="master">Committed resource balances.</param>
    /// <returns>Whether the action was started.</returns>
    private bool BeginActivity(int taskId, int facilityId, MasterEntity master)
    {
        if (activeTaskId != 0 || activity.facilityId != facilityId
            || !IsNearFacility(Config.Excel.facilityConfig[facilityId])
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || logic.actor.currentSkillExecution != null)
            return false;

        foreach (var cost in activity.costs)
        {
            if (master.GetResourceValue(cost.id) < cost.number)
                return ShowTaskFeedback(CommonText.Get(cost.id) + "不足");
        }

        StopMove();
        pendingFacility = 0;
        activeTaskId = taskId;
        workTime = f64.Zero;
        if (activity.clearSeconds + activity.duration == 0)
            CompleteActivity();

        return true;
    }

    /// <summary>Advance only while the hero remains alive and stationary at the work site.</summary>
    /// <param name="steps">Completed fixed steps in the batch.</param>
    private void AdvanceActivity(int steps)
    {
        if (activeTaskId == 0)
            return;

        if (!IsNearFacility(Config.Excel.facilityConfig[activity.facilityId])
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || logic.actor.currentSkillExecution != null)
        {
            CancelActivity();

            return;
        }

        var clear = f64.FromInt(activity.clearSeconds);
        var previous = workTime;
        workTime += logic.deltaTime * f64.FromInt(steps);
        if (previous < clear && workTime >= clear)
            presentation.ShowRescue(activity.rescueTaskId, true, false);

        if (workTime >= clear + f64.FromInt(activity.duration))
            CompleteActivity();
    }

    /// <summary>Revert transient work without changing inventory or task progress.</summary>
    private void CancelActivity()
    {
        if (activeTaskId != 0 && activity.clearSeconds > 0)
            presentation.ShowRescue(activity.rescueTaskId, false, false);

        activeTaskId = 0;
    }

    /// <summary>Submit once and wait for the committed snapshot before showing the next action.</summary>
    private void CompleteActivity()
    {
        int taskId = activeTaskId;
        activeTaskId = 0;
        requestedRepair = activity.facilityId;

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            taskId = taskId,
            facilityId = activity.facilityId,
            xRaw = logic.position.X.Raw,
            zRaw = logic.position.Z.Raw,
            durationRaw = workTime.Raw
        });
    }

    /// <summary>Submit a single interaction when the logical actor reaches the configured range.</summary>
    /// <returns>Whether a pending interaction was submitted.</returns>
    private bool UpdateFacilityInteraction()
    {
        if (departure != null)
            return false;

        if (presentation.formationOpen && (activity == null
            || !IsNearFacility(Config.Excel.facilityConfig[activity.facilityId])))
            presentation.CloseFormation();

        if (activity?.pickupRadius > 0 && requestedRepair == 0 && !menuVisible
            && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero)
        {
            float dx = logic.position.X.Float - activity.pickupX;
            float dz = logic.position.Z.Float - activity.pickupZ;
            if (dx * dx + dz * dz <= activity.pickupRadius * activity.pickupRadius)
            {
                activeTaskId = storyId;
                workTime = f64.Zero;
                CompleteActivity();
            }
        }

        if (activity != null && activity.autoDeliver && activeTaskId == 0 && requestedRepair == 0
            && courier == null && !menuVisible && IsNearFacility(Config.Excel.facilityConfig[activity.facilityId])
            && presentation.ClinicReady(activity.facilityId))
        {
            var player = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            BeginActivity(storyId, activity.facilityId, player);
        }

        UpdateRepairPrompt();

        if (pendingFacility == 0 || logic == null)
            return false;

        var facility = Config.Excel.facilityConfig[pendingFacility];
        if (facility.Function == "LumberMill" && !logic.millOperational)
            return false;

        var position = logic.position;
        float x = position.X.Float - facility.X;
        float z = position.Z.Float - facility.Z;
        float arrival = 0.9f;
        if (activity?.facilityId == facility.ID)
        {
            if (activity.clearSeconds > 0)
                arrival = 0.4f;
            else if (activity.partySize > 0)
                arrival = 0.65f;
        }

        if (x * x + z * z > facility.Radius * facility.Radius * arrival * arrival)
            return false;

        pendingFacility = 0;
        StopMove();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (master.IsFacilityUnlocked(facility.ID) && activity?.facilityId != facility.ID)
            return OpenProduction(master, facility.ID);

        var task = master.tasks.GetCurrentTask();
        if (task == null || master.tasks.GetStatus(task.taskId) != TaskStatus.Active)
            return false;

        if (activity != null || Config.Excel.taskConfig[task.taskId].Condition == "RepairFacility"
            || Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire")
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
        string caption = null;
        string action = "RepairFacility";

        if (activity != null && !activity.autoDeliver && activity.pickupRadius == 0)
        {
            if (IsNearFacility(Config.Excel.facilityConfig[activity.facilityId]))
                facilityId = activity.facilityId;

            bool clearing = activity.clearSeconds > 0
                && (activeTaskId == 0 || workTime < f64.FromInt(activity.clearSeconds));
            action = clearing ? "Clear" : Config.Excel.taskConfig[task.taskId].Condition;
            caption = CommonText.GetConfigured(clearing ? activity.clearCaption : activity.caption);
            if (activeTaskId != 0)
            {
                int end = clearing ? activity.clearSeconds : activity.clearSeconds + activity.duration;
                caption += " " + Mathf.CeilToInt(end - workTime.Float) + "s";
            }
        }
        else if (task != null && (Config.Excel.taskConfig[task.taskId].Condition == "RepairFacility"
            || Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire"))
        {
            var facility = Config.Excel.facilityConfig[TaskParameters.Read(task.taskId).facilityId];
            if (IsNearFacility(facility) && !master.IsFacilityUnlocked(facility.ID))
                facilityId = facility.ID;

            if (Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire")
            {
                bool ready = GetWeaponCondition() == SkillCastCondition.Staff;
                action = ready ? "CastHail" : "SwitchStaff";
                caption = CommonText.Get(ready ? Config.Excel.FIRE_CAST : Config.Excel.FIRE_SWITCH_STAFF);
            }
        }

        if (facilityId != 0 && action == "RepairFacility")
            caption = $"修复 · 木材 {fireRules.repairWood}";

        presentation?.ShowRepairPrompt(presentation.formationOpen ? 0 : facilityId,
            requestedRepair == 0 && weaponLoading == null && activeTaskId == 0
            && logic.actor.currentSkillExecution == null, cameraView, action, caption);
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
