using System;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;

/// <summary>Route village correspondence through the authenticated Home session.</summary>
public sealed partial class HomeSystem
{
    /// <summary>Embedded mail page for the current Home HUD.</summary>
    private UIMail mail;

    /// <summary>Check scheduled completions and timber thresholds at most once a second.</summary>
    private float mailTimer;

    /// <summary>Mail objective awaiting confirmation before navigation.</summary>
    private int startingMailTask;

    /// <summary>Letter waiting for its pickup flight to finish.</summary>
    private VillageLetter storyLetter;

    /// <summary>Remaining flight time before showing a story receipt.</summary>
    private float storyDelay;

    /// <summary>Last synchronized timber available for village business.</summary>
    private long lastTimber;

    /// <summary>Apply committed balances and refresh the page even if closed during the request.</summary>
    /// <param name="code">RPC outcome.</param>
    /// <param name="response">Authoritative mail snapshot.</param>
    /// <returns>Whether the active HUD accepted the snapshot.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool VillageMail(int code, VillageMailResponse response)
    {
        if (!mail || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
            return false;

        if (code != 0)
        {
            ((HomeDisplayWorld)world.displayWorld).collectingMail = false;
            mail.Reject();

            return hud.ShowSkillFeedback("信箱暂时无法连接，请重试。");
        }

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var balance in response.balances)
            master.ApplyBalance(balance);

        world.ReceiveWallets(response);
        world.ReceiveOrder(response.order);
        world.ReceiveShops(response);
        if (response.payment != null)
            XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<TaskSystem>().TaskInteract(0, response.payment);

        lastTimber = master.GetResourceValue(Config.Excel.RESOURCE_WOOD);
        hud.RefreshCurrencies(master);
        bool received = mail.awaitingPickup && !response.letters.Any(item => item.stage == MailStage.Delivered);
        var previous = mail.offer;
        mail.Refresh(response);
        if (received)
            ((HomeDisplayWorld)world.displayWorld).ReceiveLetters();

        var task = master.tasks.GetCurrentTask();
        if (task != null && Config.Excel.taskConfig[task.taskId].Condition == "CollectMail")
        {
            var id = (VillageLetter)TaskParameters.Read(task.taskId).letterId;
            var letter = response.letters.Find(item => item.id == id && item.stage != MailStage.Delivered);
            if (letter != null && previous == null)
            {
                storyLetter = id;
                storyDelay = received || world.directDelivery ? HomeDisplayWorld.flightTime : 0f;
                if (letter.type == VillageMailType.Notice)
                    XPluginUtility.FireEvent(new TaskTalkFinished { taskId = task.taskId });
            }
        }
        else if (received)
        {
            hud.ShowSkillFeedback("已收到来信，点击邮件查看。");
        }

        return true;
    }

    /// <summary>Attach the authored page and query any stored requests.</summary>
    /// <param name="hud">Current Home controls.</param>
    /// <param name="master">Current player inventory.</param>
    private void InstallMail(UIHome hud, MasterEntity master)
    {
        var display = (HomeDisplayWorld)world.displayWorld;
        mail = UnityEngine.Object.Instantiate(hud.mailTemplate, hud.transform, false);
        display.inbox = mail;
        world.customerAction = action => SendMail(action);
        world.shopPayment = (id, opening) => SendMail(MailAction.ShopPayment, default, id, opening);
        mail.Bind(hud, master, SendMail, StartMailTask);
        lastTimber = master.GetResourceValue(Config.Excel.RESOURCE_WOOD);
        SendMail(MailAction.Sync);
    }

    /// <summary>Accept the active offer through the existing task protocol.</summary>
    /// <param name="taskId">Received story letter objective.</param>
    private void StartMailTask(int taskId)
    {
        startingMailTask = taskId;
        storyLetter = default;
        XPluginUtility.FireEvent(new TaskTalkFinished { taskId = taskId });
    }

    /// <summary>Refresh when a new order can become available or a job has finished.</summary>
    /// <param name="deltaTime">Application time step.</param>
    private void UpdateMail(float deltaTime)
    {
        if (mail && storyLetter != default)
        {
            storyDelay -= deltaTime;
            if (storyDelay <= 0f)
            {
                mail.ShowStory(world.displayWorld.worldTime, storyLetter);
                storyLetter = default;
            }
        }

        if (mail && world.TrySalaryPost(out int hero))
            SendMail(MailAction.RequestSalary, VillageMailData.SalaryLetter(hero));

        mailTimer -= deltaTime;
        if (mail && mailTimer <= 0f)
        {
            mailTimer = 1f;
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            long timber = master.GetResourceValue(Config.Excel.RESOURCE_WOOD);
            if ((mail.due > 0 && mail.due <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) || timber != lastTimber
                || world.VisitDue())
                SendMail(MailAction.Sync);
        }
    }

    /// <summary>Submit the exact previewed quantity to prevent changed sales.</summary>
    /// <param name="action">Mailbox operation.</param>
    /// <param name="id">Village letter identity.</param>
    /// <param name="option">One-based decision index.</param>
    /// <param name="quantity">Previewed change in timber.</param>
    private void SendMail(MailAction action, VillageLetter id = default, int option = 0, long quantity = 0)
    {
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();

        Rpc.VillageMail(new ReqVillageMail
        {
            sessionToken = login.sessionToken,
            villageMinute = world.displayWorld.worldTime.totalMinutes,
            serial = world.visitSerial,
            action = action,
            id = id,
            option = option,
            quantity = quantity
        });
    }
}
