using System;
using Newtonsoft.Json;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>
/// Owns only the application-facing Home world handle.
/// </summary>
public sealed partial class HomeSystem : RuntimeSystem
{
    /// <summary>
    /// World retained until asynchronous close completes.
    /// </summary>
    private HomeWorld world;

    /// <summary>Notify the visible expedition of its herb receipt.</summary>
    /// <param name="success">Whether storage accepted the herb.</param>
    internal void ReceivePlant(bool success)
    {
        world?.ReceivePlant(success);
    }

    /// <summary>Forward the server checkpoint before enabling the next camp.</summary>
    internal bool ReceiveLevelClear(TaskResponse result)
    {
        if (result?.chapter != null)
        {
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            if (!master)
                return false;

            master.UpdateChapter(result.chapter);
        }

        return world != null && world.ReceiveLevelClear(result);
    }

#if UNITY_EDITOR
    /// <summary>Request a detached sample at the next safe frame boundary.</summary>
    public PlayerStatistics StatisticsForEditor()
    {
        if (world == null)
            return null;

        world.statisticsRequested = true;

        return world.editorStatistics ?? submitted?.statistics;
    }
#endif

    /// <summary>Show a suspension once per shift without masking subsequent objective updates.</summary>
    private int notifiedFacility;

    /// <summary>Last immutable checkpoint submitted to the local session.</summary>
    private HomeWorldCheckpoint submitted;

    /// <summary>
    /// Create the world and subscribe to the application clock.
    /// </summary>
    /// <returns>Whether startup was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeEntered>(OnHomeEntered);
        Subscribe<HeroSkillsChanged>(OnHeroSkillsChanged);
        Subscribe<HomeKillsSettled>(OnKillsSettled);
        Subscribe<HomeRevivalSettled>(OnRevivalSettled);
        Subscribe<HomeMealServed>(OnMealServed);
        Subscribe<HomeMedicineSold>(OnMedicineSold);
        Subscribe<HeroTalentsChanged>(OnTalentsChanged);
        Subscribe<HeroEquipmentChanged>(OnEquipmentChanged);
        Subscribe<ProductionChanged>(OnProductionChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<TaskGuideRequested>(OnTaskGuide);
        Subscribe<TaskRequestFailed>(OnTaskFailed);
        Subscribe<ReqHomeTask>(OnTask);

        return InstallHome();
    }

    /// <summary>
    /// Stop ticking and request world-owned cleanup.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        startingMailTask = 0;
        mail = null;
        UninstallHome();
    }

    /// <summary>
    /// Forward the framework clock to the single owned world handle.
    /// </summary>
    /// <param name="deltaTime">Elapsed application frame duration.</param>
    public override void Update(float deltaTime)
    {
        world?.Update(deltaTime);
        UpdateMail(deltaTime);
        if (world != null && world.state == PlayWorldState.Fight && world.checkpoint != submitted)
            SaveCheckpoint(world.checkpoint);
    }

    /// <summary>
    /// Construct and start a single composed Home world.
    /// </summary>
    /// <returns>Whether asynchronous loading was started.</returns>
    private bool InstallHome()
    {
        var configure = JsonConvert.DeserializeObject<HomeWorldConfigure>(
            Config.Excel.propConstById(Config.Excel.CONST_HOME_RUNTIME).Value);
        if (configure.tickRate <= 0 || configure.tickRate > 120)
            throw new InvalidOperationException("Invalid Home fixed tick rate.");

        configure.scenePath = Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path;
        configure.deltaTime = f64.Ratio(1, configure.tickRate);

        submitted = null;
        world = new HomeWorld();
        world.ready += OnReady;
        world.failed += OnFailure;
        world.closed += OnClosed;
        world.Startup(configure);

        return true;
    }

    /// <summary>
    /// Keep the handle alive until its scene is completely unloaded.
    /// </summary>
    private void UninstallHome()
    {
        Type[] widgets = new Type[]
        {
            typeof(UIHome),
            typeof(UIWorldTime)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        SaveCheckpoint(world?.CaptureWorld());
        world?.Shutdown();
    }

    private bool OnRevivalSettled(HomeRevivalSettled message)
    {
        return world != null && world.FinishRevival(message.receipt);
    }

    /// <summary>Deliver the receipt to the active Home simulation.</summary>
    private bool OnMealServed(HomeMealServed receipt)
    {
        if (world == null)
            return false;

        SendMail(MailAction.Sync);

        return world.ShowMeal(receipt.heroId, receipt.productId);
    }

    /// <summary>Supply a waiting patient after the sale is confirmed.</summary>
    private bool OnMedicineSold(HomeMedicineSold receipt)
    {
        if (world == null)
            return false;

        SendMail(MailAction.Sync);

        return world.SupplyPatients(receipt.sale);
    }

    /// <summary>Forward the receipt to the simulation at its next completed frame.</summary>
    /// <param name="receipt">Settled kill batch.</param>
    /// <returns>Whether the world accepted the receipt.</returns>
    private bool OnKillsSettled(HomeKillsSettled receipt)
    {
        return world != null && world.QueueProgress(receipt);
    }

    /// <summary>Persist a complete simulation boundary through the shared RPC entry.</summary>
    /// <param name="checkpoint">Completed simulation snapshot.</param>
    /// <returns>Whether a checkpoint was available to send.</returns>
    private bool SaveCheckpoint(HomeWorldCheckpoint checkpoint)
    {
        if (checkpoint == null)
            return false;

        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        Rpc.SaveWorld(new ReqSaveWorld
        {
            sessionToken = login.sessionToken,
            checkpoint = checkpoint
        });
        submitted = checkpoint;

        return true;
    }

    /// <summary>Pass committed resource interactions to the current Home world.</summary>
    /// <param name="code">Server result.</param>
    /// <param name="data">Shared fire and pickup state.</param>
    /// <returns>Whether the response belongs to an active world.</returns>
    public bool ReceiveCampfire(int code, CampfireData data)
    {
        return world != null && world.ReceiveCampfire(code, data);
    }

    /// <summary>Show controls after the login handoff.</summary>
    private bool OnHomeEntered(HomeEntered result)
    {
        return world.ShowJoystick();
    }

    /// <summary>Open the HUD only after the Home scene is ready.</summary>
    /// <param name="result">Home readiness notification.</param>
    /// <returns>Whether widget loading was accepted.</returns>
    private bool OnHomeReady(HomeReady result)
    {
        world.RefreshFacilities();

        return UISystem.GetSingleton().OpenWidget<UIHome>(widget =>
        {
            if (widget && IsActive())
            {
                var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                widget.dayStartHour = world.dayStartHour;
                widget.cast = world.RequestSkillSlot;
                widget.openMail = world.OpenMail;
                widget.openExpedition = world.OpenExpedition;
                widget.openVillage = () => world.ShowTownReport(master, UITownStock.Page.Overview);
                InstallMail(widget, master);
                world.InstallCampfire(widget);
                widget.Invalidate(master);
                notifiedFacility = master.tasks.restingFacility;
                if (notifiedFacility != 0)
                    widget.ShowSkillFeedback(widget.RestNotice(notifiedFacility));

                UISystem.GetSingleton().OpenWidget<UIWorldTime>(clock =>
                {
                    if (clock && IsActive())
                        clock.ShowWorldTime(world.displayWorld.worldTime);
                });
            }
            else if (widget)
            {
                Type[] widgets = new Type[]
                {
                    typeof(UIHome),
                    typeof(UIWorldTime)
                };

                UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
            }
        });
    }

    /// <summary>Refresh balances without resetting the active objective.</summary>
    /// <param name="result">Committed facility transaction.</param>
    /// <returns>Whether the Home HUD received the change.</returns>
    private bool OnProductionChanged(ProductionChanged result)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        widget.Invalidate(master);
        if (result.operation == TaskOperation.GatherHerb)
        {
            world.ReceiveFlower(result.taskId);

            return true;
        }

        if (result.operation == TaskOperation.Repair)
        {
            world.Rebuild(result.buildingId);

            return true;
        }

        if (result.operation == TaskOperation.Sow || result.operation == TaskOperation.Harvest
            || result.operation == TaskOperation.DrawWater || result.operation == TaskOperation.WaterPlot)
            return world.ShowFarmReceipt(result.operation, master);

        if (result.operation == TaskOperation.BuyProduct || result.operation == TaskOperation.BuyIngredient
            || result.operation == TaskOperation.Purchase)
        {
            world.ShowPurchase(result);

            return widget.ShowSkillFeedback("购买成功");
        }

        if (result.operation == TaskOperation.Collect)
        {
            world.RefreshDining(master);

            var facility = Config.Excel.facilityConfig[result.facilityId];
            return widget.ShowSkillFeedback($"生产完成，已存入{CommonText.GetConfigured(facility.Name)}库存");
        }

        if (result.operation == TaskOperation.MakeProduct || result.operation == TaskOperation.Produce)
            world.FinishDelivery(result);

        return widget.ShowSkillFeedback("已加入生产队列");
    }

    /// <summary>Refresh the HUD after committed task progression.</summary>
    /// <param name="result">Task change notification.</param>
    /// <returns>True when an open HUD was refreshed.</returns>
    private bool OnTaskChanged(TaskChanged result)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        world?.RefreshFacilities(result.deliveredPortions, result.hireTaskId);
        int resting = master.tasks.restingFacility;
        if (mail && startingMailTask != 0 && result.task?.taskId != startingMailTask)
        {
            var letter = TaskParameters.Definition(startingMailTask);
            var step = master.tasks.PendingStep(letter);
            if (step?.waitingForNpc == true)
                resting = TaskParameters.Definition(step.taskId).facilityId;

            startingMailTask = 0;
            mail.FinishStart();
            mail.Close();
            if (result.task != null && (letter.followUps == null || step?.taskId == result.task.taskId))
                world.GuideTask(result.task.taskId);
        }

        if (mail)
        {
            if (result.task != null && Config.Excel.taskConfig[result.task.taskId].Condition == "CollectMail")
                mail.synchronized = false;

            SendMail(MailAction.Sync);
        }

        if (!UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            return false;

        widget.Invalidate(master);
        bool changed = resting != notifiedFacility;
        notifiedFacility = resting;
        if (result.expeditionId > 0)
        {
            var mission = TaskParameters.Definition(result.expeditionId);
            var shops = ((HomeDisplayWorld)world.displayWorld).tradeRoute.businesses;
            string rewards = UILevelExpedition.Rewards(result.expeditionId, shops);

            return widget.ShowSkillFeedback($"第 {mission.levelNumber} 关胜利    {rewards}");
        }

        if (resting != 0 && (changed || result.task == null
            || TaskParameters.Definition(result.task.taskId).guide == "Raid"))
            return widget.ShowSkillFeedback(widget.RestNotice(resting));

        if (result.status == TaskStatus.Ready)
            widget.ShowSkillFeedback("任务条件已完成，点击任务按钮领取奖励并解锁。");
        else if (result.task == null)
            widget.ShowSkillFeedback("暂时没有急事，留意来信和夜间火堆。");
        else
            widget.ShowSkillFeedback(CommonText.GetConfigured(Config.Excel.taskConfig[result.task.taskId].Description));

        return true;
    }

    /// <summary>Forward configured task guidance to the owned world.</summary>
    /// <param name="request">Current task guidance.</param>
    /// <returns>Whether the world accepted its target.</returns>
    private bool OnTaskGuide(TaskGuideRequested request)
    {
        return world != null && world.GuideTask(request.taskId, fromTaskBar: true);
    }

    /// <summary>Explain a rejected server interaction without changing task progress.</summary>
    /// <param name="result">Rejected task operation.</param>
    /// <returns>Whether the open HUD displayed the failure.</returns>
    private bool OnTaskFailed(TaskRequestFailed result)
    {
        if (mail && startingMailTask != 0)
        {
            startingMailTask = 0;
            mail.FinishStart();
        }

        world?.RejectRepair();

        return UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget)
            && widget.ShowSkillFeedback("任务条件未满足，请确认目标、距离和所需资源。");
    }

    /// <summary>Apply the new tree after the current simulation batch.</summary>
    /// <param name="result">Hero whose allocation changed.</param>
    /// <returns>Whether the hero was queued.</returns>
    private bool OnTalentsChanged(HeroTalentsChanged result)
    {
        return world != null && world.RefreshTalents(result.heroId);
    }

    /// <summary>Queue the outfit for application between simulation batches.</summary>
    private bool OnEquipmentChanged(HeroEquipmentChanged result)
    {
        return world != null && world.RefreshEquipment(result.heroId);
    }

    /// <summary>Apply committed learned skills to the active world.</summary>
    /// <param name="result">Changed hero identity.</param>
    /// <returns>Whether the active hero was refreshed.</returns>
    private bool OnHeroSkillsChanged(HeroSkillsChanged result)
    {
        return world != null && world.RefreshSkills(result.heroId);
    }

    /// <summary>Forward the task UI intention to the task system event boundary.</summary>
    /// <param name="request">HUD task action.</param>
    /// <returns>True after publishing the intention.</returns>
    private bool OnTask(ReqHomeTask request)
    {
        world?.StopLogging();

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task == null && master.tasks.restingFacility != 0)
            return UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget)
                && widget.ShowSkillFeedback(widget.RestNotice(master.tasks.restingFacility));

        if (task == null || Config.Excel.taskConfig[task.taskId].Condition == "ServeCustomers"
            && TaskParameters.Definition(task.taskId).senderRecruitId == 0)
            return world.ShowTownReport(master, UITownStock.Page.Inventory);

        XPluginUtility.FireEvent(new TaskActionRequested());

        return true;
    }

    /// <summary>
    /// Report readiness only after logic and render initialization.
    /// </summary>
    private void OnReady()
    {
        if (IsActive())
            XPluginUtility.FireEvent(new HomeReady());
    }

    /// <summary>
    /// Report a recoverable load or simulation failure.
    /// </summary>
    /// <param name="error">Failure cause.</param>
    private void OnFailure(Exception error)
    {
        Debug.LogWarning("Home world failed: " + error);
        if (IsActive())
            XPluginUtility.FireEvent(new HomeLoadFailed());
    }

    /// <summary>
    /// Release the handle after the world reports completed cleanup.
    /// </summary>
    private void OnClosed()
    {
        world.ready -= OnReady;
        world.failed -= OnFailure;
        world.closed -= OnClosed;
        world = null;
        XPluginUtility.FireEvent(new HomeClosed());
    }
}
