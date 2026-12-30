using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;

/// <summary>
/// Drives the task flow through committed progress, reward requests and guidance events.
/// </summary>
public sealed class TaskSystem : RuntimeSystem
{
    /// <summary>Time until the next local delivery check.</summary>
    private float deliveryTimer;

    /// <summary>Collect due orders even when the facility panel is closed.</summary>
    /// <param name="deltaTime">Elapsed application seconds.</param>
    public override void Update(float deltaTime)
    {
        deliveryTimer -= deltaTime;
        if (deliveryTimer <= 0)
        {
            deliveryTimer = 0.25f;
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            var order = master.GetDueProduction();
            if (order != null)
            {
                OnInteract(new TaskInteractRequested
                {
                    operation = TaskOperation.Collect,
                    taskId = order.taskId,
                    facilityId = order.facilityId
                });
            }
        }
    }

    /// <summary>Subscribe to Home readiness and player task intentions.</summary>
    /// <returns>True after subscriptions are installed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<TaskTalkFinished>(OnTalkFinished);
        Subscribe<TaskActionRequested>(OnAction);
        Subscribe<TaskInteractRequested>(OnInteract);
        Subscribe<HeroSkillsChanged>(OnSkillsChanged);

        return true;
    }

    /// <summary>Release subscriptions with the system lifecycle.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
    }

    /// <summary>Forward the fuel snapshot and only publish committed objective changes.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Atomic inventory and fire state.</param>
    /// <returns>Whether Home accepted the interaction.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool Campfire(int code, TaskResponse response)
    {
        var home = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        if (!home.ReceiveCampfire(code, response.campfire))
            return false;

        if (response.campfire.action == CampfireAction.Sync)
            return true;

        return ApplyResponse(code, response);
    }

    /// <summary>Apply the result of a scripted task interaction.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Committed task snapshot.</param>
    /// <returns>True when a new snapshot was applied.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool TaskFinishTalk(int code, TaskResponse response)
    {
        return ApplyResponse(code, response);
    }

    /// <summary>Apply a committed facility interaction.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Committed task and unlock snapshot.</param>
    /// <returns>Whether a new revision was applied.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool TaskInteract(int code, TaskResponse response)
    {
        if (response?.operation == TaskOperation.LevelGather)
        {
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            foreach (var pair in response.resources)
                master.ApplyBalance(new TaskResource { id = pair.Key, number = pair.Value });

            var home = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
            home.ReceivePlant(code == (int)ServerError.None);

            return true;
        }

        if (response?.operation == TaskOperation.LevelClear || response?.operation == TaskOperation.LevelCargo)
        {
            var home = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
            if (code != (int)ServerError.None)
                return home.ReceiveLevelClear(null);

            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            if (!master)
                return false;

            if (response.operation == TaskOperation.LevelCargo)
                master.tasks.Apply(response.tasks);
            else if (response.taskId > 0)
                master.ApplyTasks(response);
            else if (response.bag != null)
            {
                master.bag.Restore(response.bag);
                foreach (var pair in response.resources)
                    master.ApplyBalance(new TaskResource { id = pair.Key, number = pair.Value });
            }

            return home.ReceiveLevelClear(response);
        }

        if (response?.operation == TaskOperation.DrawWater)
            XEntityManager.GetSingleton().QueryEntity<MasterEntity>().tasks.awaitingWater = false;

        return ApplyResponse(code, response);
    }

    /// <summary>Apply a reward receipt and advance the current task.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Committed task and resource snapshot.</param>
    /// <returns>True when a new snapshot was applied.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool TaskReceive(int code, TaskResponse response)
    {
        return ApplyResponse(code, response);
    }

    /// <summary>Send the configured facility interaction through the generated RPC.</summary>
    /// <param name="request">Logical position and task target.</param>
    /// <returns>Whether an authenticated request was submitted.</returns>
    private bool OnInteract(TaskInteractRequested request)
    {
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (string.IsNullOrEmpty(login.sessionToken))
        {
            if (request.operation == TaskOperation.DrawWater)
                master.tasks.awaitingWater = false;

            return false;
        }

        Rpc.TaskInteract(new ReqTaskInteract
        {
            operation = request.operation,
            buildingId = request.buildingId,
            plotId = request.plotId,
            villageMinute = request.villageMinute,
            heroIds = request.heroIds,
            collectedMaterialId = request.collectedMaterialId,
            defeatedCount = request.defeatedCount,
            levelNumber = request.levelNumber,
            routeSeed = request.routeSeed,
            expeditionId = request.expeditionId,
            revision = master.revision,
            taskId = request.taskId,
            itemId = request.itemId,
            skillId = request.skillId,
            durationRaw = request.durationRaw,
            facilityId = request.facilityId,
            xRaw = request.xRaw,
            zRaw = request.zRaw,
            sessionToken = login.sessionToken
        });

        return true;
    }

    /// <summary>Apply authoritative data before notifying task consumers.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Committed task and resource snapshot.</param>
    /// <returns>True when the snapshot advances the player revision.</returns>
    private bool ApplyResponse(int code, TaskResponse response)
    {
        if (code != (int)ServerError.None)
        {
            XPluginUtility.FireEvent(new TaskRequestFailed { error = (ServerError)code });

            return false;
        }

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        int previous = master.tasks.foregroundId;
        int contract = response.hero?.recruitTaskId ?? 0;
        int hire = 0;
        if (contract > 0 && master.GetRecruitedHero(contract) == null && TaskParameters.Definition(contract).freeHire)
            hire = contract;
        else if (response.operation == TaskOperation.Objective)
        {
            foreach (var task in response.tasks)
            {
                if (task.claimed && master.tasks.GetStatus(task.taskId) != TaskStatus.Claimed
                    && Config.Excel.taskConfig.TryGetValue(task.taskId, out var row)
                    && row.Condition == "RecruitWorker")
                {
                    hire = task.taskId;
                    break;
                }
            }
        }

        if (!master.ApplyTasks(response))
            return false;

        if (response.operation == TaskOperation.Objective)
        {
            PublishCurrent(response.taskId, response.deliveredPortions, hire);
        }
        else
        {
            if (response.operation == TaskOperation.Sow)
                PublishCurrent();

            XPluginUtility.FireEvent(new ProductionChanged
            {
                productId = response.productId,
                deliveredPortions = response.deliveredPortions,
                operation = response.operation,
                buildingId = response.buildingId,
                taskId = response.taskId,
                facilityId = response.facilityId
            });

            if (response.operation == TaskOperation.BuyIngredient && response.taskId != 0
                || response.operation != TaskOperation.Sow && previous != master.tasks.foregroundId)
                PublishCurrent();
        }

        return true;
    }

    /// <summary>Ask the server to validate the current learning objective.</summary>
    /// <param name="change">Committed hero progression.</param>
    /// <returns>Whether a learning task was evaluated.</returns>
    private bool OnSkillsChanged(HeroSkillsChanged change)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task == null || Config.Excel.taskConfig[task.taskId].Condition != "LearnSkill")
            return false;

        return OnTalkFinished(new TaskTalkFinished { taskId = task.taskId });
    }

    /// <summary>Resume task-driven scene consumers after Home is available.</summary>
    /// <param name="result">Home readiness notification.</param>
    /// <returns>True after the current task is published.</returns>
    private bool OnHomeReady(HomeReady result)
    {
        return PublishCurrent();
    }

    /// <summary>Submit the original FinishTalk request after a story interaction.</summary>
    /// <param name="request">Completed scripted interaction.</param>
    /// <returns>True when the authenticated request was sent.</returns>
    private bool OnTalkFinished(TaskTalkFinished request)
    {
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (string.IsNullOrEmpty(login.sessionToken))
            return false;

        Rpc.TaskFinishTalk(new ReqTaskFinishTalk
        {
            villageMinute = request.villageMinute,
            taskId = request.taskId,
            sessionToken = login.sessionToken
        });

        return true;
    }

    /// <summary>Guide an active task or request its pending reward.</summary>
    /// <param name="request">Task action intent.</param>
    /// <returns>True when an action was available.</returns>
    private bool OnAction(TaskActionRequested request)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (task == null || string.IsNullOrEmpty(login.sessionToken))
            return false;

        if (master.tasks.GetStatus(task.taskId) == TaskStatus.Ready)
        {
            Rpc.TaskReceive(new ReqTaskReceive
            {
                taskId = task.taskId,
                sessionToken = login.sessionToken
            });
        }
        else
        {
            XPluginUtility.FireEvent(new TaskGuideRequested
            {
                taskId = task.taskId,
                guideId = Config.Excel.taskConfig[task.taskId].GuideID
            });
        }

        return true;
    }

    /// <summary>Publish a detached view for story, guidance and future task widgets.</summary>
    /// <returns>True after publishing the current task.</returns>
    /// <param name="expeditionId">Newly settled expedition or zero.</param>
    private bool PublishCurrent(int expeditionId = 0, long deliveredPortions = 0, int hireTaskId = 0)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();

        XPluginUtility.FireEvent(new TaskChanged
        {
            hireTaskId = hireTaskId,
            expeditionId = expeditionId,
            deliveredPortions = deliveredPortions,
            task = task,
            status = task == null ? TaskStatus.Claimed : master.tasks.GetStatus(task.taskId)
        });

        return true;
    }
}
