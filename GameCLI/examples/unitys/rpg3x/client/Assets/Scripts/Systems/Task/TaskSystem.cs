using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;

/// <summary>
/// Drives the task flow through committed progress, reward requests and guidance events.
/// </summary>
public sealed class TaskSystem : RuntimeSystem
{
    /// <summary>Subscribe to Home readiness and player task intentions.</summary>
    /// <returns>True after subscriptions are installed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<TaskTalkFinished>(OnTalkFinished);
        Subscribe<TaskActionRequested>(OnAction);
        Subscribe<TaskInteractRequested>(OnInteract);

        return true;
    }

    /// <summary>Release subscriptions with the system lifecycle.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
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
        if (string.IsNullOrEmpty(login.sessionToken))
            return false;

        Rpc.TaskInteract(new ReqTaskInteract
        {
            taskId = request.taskId,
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
        if (!master.ApplyTasks(response))
            return false;

        PublishCurrent();

        return true;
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
    private bool PublishCurrent()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();

        XPluginUtility.FireEvent(new TaskChanged
        {
            task = task,
            status = task == null ? TaskStatus.Claimed : master.tasks.GetStatus(task.taskId)
        });

        return true;
    }
}
