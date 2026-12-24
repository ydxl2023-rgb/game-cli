using Oathx.Battle;
using Oathx.Battle.Maths;
using System.Linq;
using Oathx.Core;
using Oathx.Pathfinder;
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

    /// <summary>Allow an explicit move away to leave the pickup radius.</summary>
    private bool leavingPickup;

    /// <summary>Only the task bar opts the current objective into route guidance.</summary>
    private bool guideRequested;

    /// <summary>Resolve a logging request only at a completed simulation step.</summary>
    private bool seekTree;
    private int guidedTree = -1;
    private Vector3 routeSample;
    private f64 nextRouteSample;

    /// <summary>First construction can charge a site-specific amount.</summary>
    private int repairCost => objective?.repairWood > 0 ? objective.repairWood : fireRules.repairWood;

    /// <summary>Ground marker for the current destination.</summary>
    private Vector3? guideTarget;

    /// <summary>Preview used when the mayor has no active movement route.</summary>
    private GridPath guidePath;

    /// <summary>Cell where the last task route was calculated.</summary>
    private F64Vector3D guideOrigin;

    /// <summary>Original anchor corresponding to the cached approach.</summary>
    private Vector3? guideAnchor;

    /// <summary>Sync stationary NPCs after completed steps, releasing a courier's post for the trip.</summary>
    private void SyncNpcPosts()
    {
        bool changed = false;
        foreach (var post in logic.posts)
        {
            bool occupied = courier?.facilityId != post.facilityId && presentation.OccupiesPost(post.facilityId);
            changed |= logic.SetNpcPost(post.facilityId, post.point, occupied);
        }

        if (changed)
        {
            guideTarget = null;
            presentation.RefreshGrid(logic.npcCells.Values);
        }
    }

    /// <summary>Use the camera plane only to rank local approach candidates.</summary>
    private F64Vector3D ApproachSide()
    {
        var axis = cameraView.transform.right;
        return F64Vector3D.FromFloat(axis.x, 0f, axis.z);
    }

    /// <summary>Separate the interaction stand from an authored NPC post.</summary>
    private bool AtNpcAnchor(Vector3 point)
    {
        return objective != null && Config.Excel.facilityConfig.TryGetValue(objective.facilityId, out var site)
            && site.NpcCharacterId != 0 && point.x == site.X && point.z == site.Z;
    }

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
    /// <param name="fromTaskBar">Whether the player clicked the HUD objective.</param>
    /// <returns>Whether its interaction could be started.</returns>
    public bool GuideTask(int taskId, bool fromTaskBar = false)
    {
        if (fromTaskBar && loggingRequested)
            StopLogging();

        if (taskId != storyId)
            return ShowTaskFeedback("任务已更新，请查看当前目标。");

        if (activity?.useItemId > 0 && activity.rescueTaskId == taskId && logic.actor.currentSkillExecution != null)
            return ShowTaskFeedback("正在使用技能，请稍候。");

        var task = Config.Excel.taskConfig[taskId];
        if (objective.trigger == "HeroDeath" && logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return RepairFacility(objective.facilityId);

        if ((objective.guide == "Mailbox" || task.Condition == "CollectMail")
            && presentation.inbox && presentation.inbox.offer?.taskId == taskId)
            return OpenMail();

        if (objective.guide == "Description")
            return ShowTaskFeedback(CommonText.GetConfigured(task.Description));

        if (objective.counterWeapon is SkillCastCondition weapon && weaponLoading == null
            && logic.equippedWeapon != weapon)
        {
            return DrawCombatWeapon(weapon) && ShowTaskFeedback(objective.raidMessage);
        }

        if (task.Condition == "ReviveRecruit" && IsNearFacility(Config.Excel.facilityConfig[objective.facilityId]))
            return InteractFacility(objective.facilityId);

        if (objective.guide == "Raid")
            return ShowTaskFeedback(objective.raidMessage);

        if (objective.guide == "Caption")
            return ShowTaskFeedback(objective.caption);

        if (objective.guide == "Skill")
        {
            int skillId = objective.skillId;
            if (hero.TryGetSkill(skillId, out var learned) && learned.level > 0)
                XPluginUtility.FireEvent(new TaskTalkFinished { taskId = taskId });
            else
                XPluginUtility.FireEvent(new ReqOpenTalent { heroId = hero.heroId });

            return true;
        }

        if (objective.guide == "Field" && TryTaskPoint(out var field, out _, out _) && !NeedFarmWood())
        {
            var player = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            bool well = field.x == farmRules.wellX && field.z == farmRules.wellZ;
            bool moving = well ? VisitWell(player, fromTaskBar) : VisitPlot(field, fromTaskBar);
            guideRequested = moving && fromTaskBar;
            return moving;
        }

        if (objective.useBucket && NeedsWater())
        {
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            if (watering == wellStop || !VisitWell(master, fromTaskBar))
                return false;

            guideRequested = fromTaskBar;
            return ShowTaskFeedback("正在前往水井打水");
        }

        if (fromTaskBar && TaskGuideKind() == "Tree")
        {
            seekTree = true;
            guideRequested = true;
            return true;
        }

        if (fromTaskBar && objective.joinAtRescue && IsNearFacility(Config.Excel.facilityConfig[objective.facilityId]))
            return UseTaskPrompt(objective.facilityId);

        if (!TryTaskPoint(out var point, out float radius, out int facility))
            return ShowTaskFeedback(task.Condition == "CollectResource" || task.Condition == "CollectRepairWood"
                ? "正在准备木材。" : CommonText.GetConfigured(task.Description));

        if (facility != 0 && IsNearFacility(Config.Excel.facilityConfig[facility]))
        {
            if (fromTaskBar && (objective.useBucket || task.Condition == "RepairFacility"
                || activity != null && !activity.autoDeliver && activity.facilityId == facility))
                return UseTaskPrompt(facility);

            if (activity?.autoDeliver == true)
                return ShowTaskFeedback("已到达，请等待交付。");

            return ShowTaskFeedback(CommonText.GetConfigured(task.Description));
        }

        if ((task.Condition == "IgniteCampfire" || task.Condition == "AddFuel") && NearFire()
            && point.x == fireRules.x && point.z == fireRules.z)
        {
            if (ignitionBlocked)
                return ShowTaskFeedback("战斗中无法点燃火堆，请先脱战。");

            return ShowTaskFeedback("点击火堆上方的按钮投入木材。");
        }

        if (guideAnchor == point && guideTarget.HasValue)
            point = guideTarget.Value;

        if (!QueueMove(point, AtNpcAnchor(point) ? radius * 0.9f : 0f, fromTaskBar))
            return ShowTaskFeedback("现在无法前往任务地点。");

        guideRequested = fromTaskBar;

        return ShowTaskFeedback(facility == 0 ? CommonText.GetConfigured(task.Description)
            : "正在前往" + CommonText.GetConfigured(Config.Excel.facilityConfig[facility].Name));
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
        if (facilityId == farmRules.wellId)
            return VisitWell(master);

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

        if (rescuePoint?.facilityId == facilityId)
            return GuideTask(storyId);

        pendingFacility = facilityId;
        if (UpdateFacilityInteraction())
            return true;

        var destination = new Vector3(facility.X, facility.Y, facility.Z);
        if (QueueMove(destination, facility.NpcCharacterId > 0 ? facility.Radius * 0.9f : 0f))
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

    /// <summary>Apply committed unlocks and start the first spring reconstruction.</summary>
    public void RefreshFacilities()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (requestedRepair != 0 && storyId != 0 && Config.Excel.taskConfig[storyId].Condition == "RepairFacility"
            && master.IsFacilityUnlocked(requestedRepair))
            presentation.DeliverFacilityWood(requestedRepair);

        int completedTaskId = storyId;
        TaskParameters completed = null;
        int joinedTask = care != null && carePhase == CarePhase.CheckingOut
            && master.tasks.GetStatus(storyId) == TaskStatus.Claimed ? care.recruitTaskId : 0;
        if (requestedRepair != 0 && activity != null && master.tasks.GetStatus(storyId) == TaskStatus.Claimed)
        {
            completed = activity;
            if (activity.recruitTaskId == storyId)
                joinedTask = storyId;

            if (activity.pickupRadius > 0)
            {
                var point = gatheringPoint + Vector3.up * 0.75f;
                presentation.FlyItem(point, chiefGround, true, Config.Excel.taskConfig[storyId].Rewards[0].Id);
            }

            foreach (var cost in activity.costs)
            {
                if (Config.Excel.taskConfig[storyId].Condition == "StockOrder")
                    presentation.FlyItem(chiefGround + Vector3.up, presentation.yard + Vector3.up * 0.4f, false, cost.id);
                else if (activity.visitorTaskId != 0)
                    presentation.FlyItem(chiefGround + Vector3.up, presentation.PatientPosition(activity.visitorTaskId) + Vector3.up,
                        false, cost.id);
                else
                    presentation.DeliverToNpc(requestedRepair, cost.id);
            }
        }

        requestedRepair = 0;
        bool springLocked = presentation.springLocked;
        presentation.RefreshFacilities();
        if (springLocked && !presentation.springLocked)
        {
            var world = inputWorld;
            int id = presentation.springBuildingId;
            battleThread.SendInput(() => world.RepairBuilding(id));
        }

        logic?.SetUnlockedFacilities(master.GetUnlockedFacilities());
        RefreshWorkers(master);
        var task = master.tasks.GetCurrentTask();
        if (activeTaskId != task?.taskId)
            CancelActivity();

        var condition = task == null ? null : Config.Excel.taskConfig[task.taskId].Condition;
        activity = task != null && (TaskParameters.Definition(task.taskId).activity || condition == "Expedition")
            ? TaskParameters.Read(task.taskId) : null;
        if (activity?.pickupRadius > 0)
            activity.PreparePickups(XEntityManager.GetSingleton().QueryEntity<LoginEntity>().tmcreate, task.taskId);

        RefreshDefenders(joinedTask);
        RefreshStory(master, task?.taskId ?? 0, condition);

        RefreshDining(master);

        DispatchEarlyLetter(task);
        farmMinute = -1;

        CloseProduction();
        RefreshFireTask();
        if (fireRules != null)
            presentation.ShowPickup(storyId, activity);

        if (completed != null && Config.Excel.taskConfig[completedTaskId].Condition == "BrewMedicine")
        {
            var world = inputWorld;
            battleThread.SendInput(world.RefreshClinic);
        }

        if (completed?.trigger == "HeroDeath")
            RequestRevival(Config.Excel.facilityConfig[completed.facilityId], true);

        if (completed != null && completed.raidGroupId != 0)
            StartRaid(completed.raidGroupId, completed.raidMessage);
    }

    /// <summary>Commit a repair only after the building button is clicked in range.</summary>
    /// <param name="facilityId">Facility represented by the clicked button.</param>
    /// <returns>Whether a repair request was submitted.</returns>
    public bool RepairFacility(int facilityId)
    {
        if (state != PlayWorldState.Fight || requestedRepair != 0 || actions.Count > 0)
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task != null && Config.Excel.taskConfig[task.taskId].Condition == "Expedition")
            return OpenFormation(master, facilityId);

        if (task != null && activity != null)
        {
            if (courier != null && courier.facilityId == facilityId)
                return ShowTaskFeedback(CommonText.GetConfigured(Config.Excel.facilityConfig[facilityId].NpcName) + "正在返回。");

            if (activity.useItemId > 0 && activity.facilityId == facilityId)
                return UseItem(activity.useItemId, activity.rescueTaskId);

            if (activity.dialogue != null && activeTaskId == 0
                && (IsNearFacility(Config.Excel.facilityConfig[facilityId]) || CanCallSpirit())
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
            return objective.useBucket ? DouseFire(facilityId, master) : CastAtFire(facilityId);

        if (task == null || Config.Excel.taskConfig[task.taskId].Condition != "RepairFacility")
            return false;

        var parameters = TaskParameters.Read(task.taskId);
        var facility = Config.Excel.facilityConfig[facilityId];
        if (parameters.facilityId != facilityId || !IsNearFacility(facility))
            return false;

        if (master.GetResourceValue(fireRules.resource) < repairCost)
            return ShowTaskFeedback($"修复需要 {repairCost} 份木材，请到大门旁拾取。");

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
        if (storyId != 0 && Config.Excel.taskConfig[storyId].Condition == "DefendVillage")
            defense = objective;
        if (period == null && storyId != 0 && IsStoryPeriod(Config.Excel.taskConfig[storyId].Condition))
            period = TaskParameters.Read(storyId);

        if (activity?.clearSeconds > 0)
            presentation.ShowRescue(activity.rescueTaskId, false, false);

        RefreshFireTask();
    }

    /// <summary>Allow a fallen chief to answer the spirit without walking to the cemetery.</summary>
    /// <returns>Whether the current introduction allows remote help.</returns>
    private bool CanCallSpirit()
    {
        return activity?.trigger == "HeroDeath" && logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero;
    }

    /// <summary>Start a timed task or submit an instantaneous purchase or recruitment.</summary>
    /// <param name="taskId">Current task identity.</param>
    /// <param name="facilityId">Clicked scene anchor.</param>
    /// <param name="master">Committed resource balances.</param>
    /// <returns>Whether the action was started.</returns>
    private bool BeginActivity(int taskId, int facilityId, MasterEntity master)
    {
        if (activeTaskId != 0 || activity.pickupRadius > 0 || activity.facilityId != facilityId
            || (!CanCallSpirit() && (!IsNearFacility(Config.Excel.facilityConfig[facilityId])
                || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero))
            || logic.actor.currentSkillExecution != null)
            return false;

        foreach (var cost in activity.costs)
        {
            if (master.GetResourceValue(cost.id) < cost.number)
                return ShowTaskFeedback(CommonText.Get(cost.id) + "不足");
        }

        StopMove();
        pendingFacility = 0;
        StartWork(taskId);
        if (actions.Count == 0 && activity.clearSeconds + activity.duration == 0)
            CompleteActivity();

        return true;
    }

    /// <summary>Share the execution hook between building work and ground pickups.</summary>
    private void StartWork(int taskId)
    {
        activeTaskId = taskId;
        workTime = f64.Zero;
        if (activity.onExecute != null)
            EnqueueActions(activity, activity.onExecute);
    }

    /// <summary>Keep the same flower for the pose and reward flight.</summary>
    private Vector3 gatheringPoint;

    /// <summary>Ground resources use their own position, independent of the associated facility.</summary>
    private bool NearPickup()
    {
        return InPickupRange(logic.position.X.Float, logic.position.Z.Float);
    }

    /// <summary>Compare an actor or click position against the configured pickup circle.</summary>
    private bool InPickupRange(float x, float z)
    {
        var point = activity.NearestPickup(x, z);
        float dx = x - point.x;
        float dz = z - point.z;

        return dx * dx + dz * dz <= activity.pickupRadius * activity.pickupRadius;
    }

    /// <summary>Advance only while the hero remains alive and stationary at the work site.</summary>
    /// <param name="steps">Completed fixed steps in the batch.</param>
    private void AdvanceActivity(int steps)
    {
        if (activeTaskId == 0)
            return;

        bool gathering = activity.pickupRadius > 0;
        if (!(gathering ? NearPickup() : IsNearFacility(Config.Excel.facilityConfig[activity.facilityId]))
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || logic.actor.currentSkillExecution != null)
        {
            CancelActivity();

            return;
        }

        var clear = f64.FromInt(activity.clearSeconds);
        var previous = workTime;
        workTime += logic.deltaTime * f64.FromInt(steps);
        if (gathering)
            presentation.Gather(workTime.Float, activity.duration, gatheringPoint);

        if (previous < clear && workTime >= clear)
            presentation.ShowRescue(activity.rescueTaskId, true, false);

        if (workTime >= clear + f64.FromInt(activity.duration))
            CompleteActivity();
    }

    /// <summary>Revert transient work without changing inventory or task progress.</summary>
    private void CancelActivity()
    {
        if (activeTaskId != 0 && actions.Count > 0)
            CancelActions();

        if (activeTaskId != 0 && activity.pickupRadius > 0)
            presentation.EndGathering();

        if (activeTaskId != 0 && activity.clearSeconds > 0)
            presentation.ShowRescue(activity.rescueTaskId, false, false);

        activeTaskId = 0;
    }

    /// <summary>Submit once and wait for the committed snapshot before showing the next action.</summary>
    private void CompleteActivity()
    {
        int taskId = activeTaskId;
        if (activity.pickupRadius > 0)
            presentation.EndGathering();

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
        if (departure != null || actions.Count > 0 || pendingLetter != null)
            return false;

        if (presentation.formationOpen && (activity == null
            || !IsNearFacility(Config.Excel.facilityConfig[activity.facilityId])))
            presentation.CloseFormation();

        if (leavingPickup && (activity?.pickupRadius is not > 0 || !NearPickup()))
            leavingPickup = false;

        if (!leavingPickup && activity?.pickupRadius > 0 && activeTaskId == 0 && requestedRepair == 0 && !menuVisible
            && !keyboardMoving && joystick?.pressed != true && logic.actor.currentSkillExecution == null
            && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero && NearPickup())
        {
            var picked = activity.NearestPickup(logic.position.X.Float, logic.position.Z.Float);
            gatheringPoint = new Vector3(picked.x, 0f, picked.z);
            StopMove();
            StartWork(storyId);
        }

        if (activity != null && activity.autoDeliver && activeTaskId == 0 && requestedRepair == 0
            && courier == null && !menuVisible && IsNearFacility(Config.Excel.facilityConfig[activity.facilityId])
            && (activity.visitorTaskId != 0 || presentation.ClinicReady(activity.facilityId)))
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

    /// <summary>Read the cost from the same interaction used when spending wood.</summary>
    private int RequiredWood()
    {
        return fireRules.RequiredWood(Config.Excel.taskConfig[storyId].Condition, objective);
    }

    private string TaskGuideKind()
    {
        if (objective.shortageGuide == null)
            return objective.guide;

        bool shortage = objective.guide == "Field" ? NeedFarmWood() : woodBalance < RequiredWood();
        return shortage ? objective.shortageGuide : objective.guide;
    }

    /// <summary>Resolve one target for both manual navigation and the task shortcut.</summary>
    /// <param name="point">Destination in Home coordinates.</param>
    /// <param name="radius">Interaction range where navigation ends.</param>
    /// <param name="facility">Facility requiring an interaction after arrival.</param>
    /// <returns>Whether this objective has a physical destination.</returns>
    private bool TryTaskPoint(out Vector3 point, out float radius, out int facility)
    {
        point = Vector3.zero;
        radius = 0f;
        facility = 0;
        if (objective == null || fireRules == null)
            return false;

        if (objective.useBucket && NeedsWater())
        {
            point = new Vector3(farmRules.wellX, 0f, farmRules.wellZ);
            radius = 0.5f;
            return true;
        }

        string guide = TaskGuideKind();

        if (guide == "Field")
        {
            point = FieldDestination(out radius);
            return true;
        }

        if (rescuePoint != null)
        {
            point = new Vector3(rescuePoint.standX, 0f, rescuePoint.standZ);
            radius = rescuePoint.standRadius;

            return true;
        }

        switch (guide)
        {
            case "Tree":
                radius = fireRules.logging.reach;
                if (guidedTree >= 0 && guideRequested)
                {
                    point = TreePoint(guidedTree);
                    return true;
                }

                point = NearestTree(out int treeIndex);
                if (treeIndex >= 0 && InTreeReach(treeIndex))
                    point = chiefGround;

                return treeIndex >= 0;

            case "Mailbox":
                if (!presentation.inbox || presentation.inbox.offer?.taskId == storyId)
                    return false;

                point = presentation.mailboxDestination;
                radius = objective.guideRadius;
                return true;

            case "Pickup":
                var pickup = activity.NearestPickup(logic.position.X.Float, logic.position.Z.Float);
                point = new Vector3(pickup.x, 0f, pickup.z);
                radius = objective.pickupRadius;
                return true;

            case "Board":
                int index = ClosestBoard(out _);
                if (index < 0)
                    return false;

                var board = fireRules.points[index];
                point = new Vector3(board.x, 0f, board.z);
                radius = fireRules.pickupRadius;
                return true;

            case "Hearth":
                point = new Vector3(fireRules.x, 0f, fireRules.z);
                radius = fireRules.radius;
                return true;

            case "Description":
            case "Caption":
            case "Raid":
            case "Skill":
                return false;
        }

        if (!Config.Excel.facilityConfig.TryGetValue(objective.facilityId, out var site))
            return false;

        point = new Vector3(site.X, site.Y, site.Z);
        radius = site.Radius;
        if (guide != "Approach")
            facility = site.ID;

        return true;
    }

    /// <summary>Drop manual guidance without removing the objective marker.</summary>
    private void CancelTaskRoute()
    {
        seekTree = false;
        guidedTree = -1;
        if (guideRequested)
        {
            guideRequested = false;
            battleThread?.SendInput(inputWorld.EndTaskNavigation);
            guidePath = null;
            pathPoints.Clear();
            pathView?.Hide();
        }
    }

    /// <summary>Pin the chosen stand until arrival, cancellation or loss of the stand.</summary>
    private void UpdateTreeRoute()
    {
        if (!seekTree && guidedTree < 0)
            return;

        if (!guideRequested || objective == null || TaskGuideKind() != "Tree" || cutting >= 0)
        {
            CancelTaskRoute();
            return;
        }

        if (menuVisible || grove == null)
            return;

        if (seekTree || !grove.Available(guidedTree))
        {
            seekTree = false;
            NearestTree(out int slot);
            if (slot >= 0 && InTreeReach(slot))
            {
                CancelTaskRoute();
                return;
            }

            guidedTree = logic.FindTimberStand(grove);
            if (guidedTree < 0 || !QueueMove(TreePoint(guidedTree), 0f, true))
            {
                CancelTaskRoute();
                ShowTaskFeedback("暂时没有可到达的空闲树木。");
                return;
            }

            if (objective.helperRecruitId > 0 && partnerSite < 0)
                InviteLogger(guidedTree);

            routeSample = chiefGround;
            nextRouteSample = logic.clock.elapsedSeconds + f64.Ratio(2, 5);
            return;
        }

        var point = TreePoint(guidedTree);
        if (InTreeReach(guidedTree))
        {
            CancelTaskRoute();
            return;
        }

        if (logic.clock.elapsedSeconds < nextRouteSample || logic.actor.currentSkillExecution != null)
            return;

        nextRouteSample = logic.clock.elapsedSeconds + f64.Ratio(2, 5);
        if ((chiefGround - routeSample).sqrMagnitude < 0.01f
            && !logic.ResumeTaskMove(F64Vector3D.FromFloat(point.x, 0f, point.z)))
            seekTree = true;

        routeSample = chiefGround;
    }

    /// <summary>Keep the destination visible until an interaction takes over.</summary>
    private void UpdateTaskGuide()
    {
        UpdateTreeRoute();
        if (menuVisible || departure != null || activeTaskId != 0 || requestedRepair != 0
            || (logic.chiefInRange && storyId != 0 && Config.Excel.taskConfig[storyId].Condition == "DefendVillage")
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || !TryTaskPoint(out var target, out float radius, out _)
            || (chiefGround - target).sqrMagnitude <= radius * radius && (!AtNpcAnchor(target)
                || (chiefGround - target).sqrMagnitude >= 1f))
        {
            guideTarget = null;
            guidePath = null;

            return;
        }

        bool changed = guideAnchor != target || !guideTarget.HasValue;
        if (changed)
        {
            guideAnchor = target;
            bool post = AtNpcAnchor(target);
            var point = logic.TaskApproach(F64Vector3D.FromFloat(target.x, 0f, target.z),
                ToFixed(post ? radius * 0.9f : radius), post, side: post ? ApproachSide() : F64Vector3D.Zero);
            guideTarget = new Vector3(point.X.Float, point.Y.Float, point.Z.Float);
        }

        if (!guideRequested || pathPoints.Count > 1)
        {
            guidePath = null;

            return;
        }

        if (changed || guidePath == null || !logic.OnPost(guideOrigin))
        {
            guideOrigin = logic.position;
            var end = guideTarget.Value;
            logic.TryGuestPath(guideOrigin, F64Vector3D.FromFloat(end.x, end.y, end.z), out guidePath);
        }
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
            if (activity.trigger == "HeroDeath")
                action = "Awaken";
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

            if (objective.useBucket)
            {
                action = "DouseFire";
                caption = CommonText.GetConfigured(objective.caption);
                if (NeedsWater() || watering == fireStop)
                    facilityId = 0;
            }
            else if (Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire")
            {
                bool ready = GetWeaponCondition() == SkillCastCondition.Staff;
                action = ready ? "CastHail" : "SwitchStaff";
                caption = CommonText.Get(ready ? Config.Excel.FIRE_CAST : Config.Excel.FIRE_SWITCH_STAFF);
            }
        }

        if (facilityId != 0 && action == "RepairFacility")
            caption = string.Format(CommonText.GetConfigured(objective.caption), repairCost);

        bool available = CanUsePrompt();
        if (objective?.counterWeapon != null && UISystem.GetSingleton().TryGetWidget<UIHome>(out var weaponHud))
        {
            bool drawn = logic.equippedWeapon == objective.counterWeapon;
            weaponHud.ShowFacilityAction(true, drawn ? objective.readyLabel : objective.actionLabel);
        }
        else if (action == "DouseFire" && UISystem.GetSingleton().TryGetWidget<UIHome>(out var fireHud))
            fireHud.ShowFacilityAction(facilityId != 0 && available, caption);

        if (action == "PurchaseItem" && UISystem.GetSingleton().TryGetWidget<UIHome>(out var actionHud))
            actionHud.ShowFacilityAction(facilityId != 0 && available, "购买");

        if (task != null && (action == "RepairFacility" || action == "UnlockFacility")
            && objective?.facilityAction == true
            && master.tasks.GetStatus(task.taskId) == TaskStatus.Active
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            bool unlock = action == "UnlockFacility";
            hud.ShowFacilityAction(facilityId != 0 && available && (unlock || woodBalance >= repairCost),
                CommonText.GetConfigured(objective.readyLabel));
        }

        presentation?.ShowRepairPrompt(presentation.formationOpen ? 0 : facilityId,
            available, cameraView, action, caption);
    }

    /// <summary>Dispatch the same action as the nearby world prompt, with feedback while busy.</summary>
    private bool UseTaskPrompt(int facilityId)
    {
        if (!CanUsePrompt())
            return ShowTaskFeedback("正在操作中，请稍候。");

        return RepairFacility(facilityId) || ShowTaskFeedback("当前无法操作，请确认交互条件。");
    }

    /// <summary>Both the roof button and the task bar respect the same interaction locks.</summary>
    private bool CanUsePrompt()
    {
        return watering == 0 && !presentation.formationOpen && requestedRepair == 0 && weaponLoading == null
            && activeTaskId == 0 && logic.actor.currentSkillExecution == null;
    }

    /// <summary>Check the current logical position against the configured interaction radius.</summary>
    /// <param name="facility">Requested facility.</param>
    /// <returns>Whether the hero is inside its interaction radius.</returns>
    private bool IsNearFacility(Config.Facility facility)
    {
        var position = logic.position;
        float x = position.X.Float - facility.X;
        float z = position.Z.Float - facility.Z;

        if (rescuePoint?.facilityId == facility.ID)
        {
            x = position.X.Float - rescuePoint.standX;
            z = position.Z.Float - rescuePoint.standZ;

            return x * x + z * z <= rescuePoint.standRadius * rescuePoint.standRadius;
        }

        float distance = x * x + z * z;
        return distance <= facility.Radius * facility.Radius && (facility.NpcCharacterId == 0
            || distance >= 1f && !logic.OnPost(F64Vector3D.FromFloat(facility.X, 0f, facility.Z)));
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
