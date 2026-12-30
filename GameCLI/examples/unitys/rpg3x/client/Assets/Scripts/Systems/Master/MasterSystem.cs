using System;
using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;
using UnityEngine;

/// <summary>
/// Coordinates configured Login and Home lifetimes through application events.
/// </summary>
public sealed class MasterSystem : RuntimeSystem
{
    /// <summary>
    /// Register the local navigation event boundary.
    /// </summary>
    /// <returns>True after subscriptions are installed.</returns>
    public override bool OnActive()
    {
        Subscribe<LoginSucceeded>(OnEntry);
        Subscribe<HomeReady>(OnReady);
        Subscribe<HomeLoadFailed>(OnCloseHome);
        Subscribe<ReturnToLogin>(OnCloseHome);
        Subscribe<HomeClosed>(OnClosed);
        Subscribe<ReqOpenCharacter>(OnCharacter);

        return true;
    }

    /// <summary>
    /// Release coordinator subscriptions before plugin teardown.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        CloseCharacter();
    }

    /// <summary>Retain acknowledged world state after Home has released its scene.</summary>
    /// <param name="code">Server storage outcome.</param>
    /// <param name="response">Committed checkpoint.</param>
    /// <returns>Whether the saved state was accepted.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool SaveWorld(int code, SaveWorldResponse response)
    {
        if (code != (int)ServerError.None)
        {
            Debug.LogWarning("Home world save failed: " + code);

            return false;
        }

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        master.homeWorld = response.checkpoint;
        master.kitchenRequest = response.kitchenRequest;
        master.accounts = response.accounts;

        if (response.scheduledTasks != null)
        {
            int resting = master.tasks.restingFacility;
            var previous = master.tasks.GetCurrentTask();
            master.tasks.Apply(response.scheduledTasks);

            var task = master.tasks.GetCurrentTask();
            if (response.customerStarted || previous?.taskId != task?.taskId || resting != master.tasks.restingFacility)
            {
                XPluginUtility.FireEvent(new TaskChanged
                {
                    task = task,
                    status = task == null ? TaskStatus.Claimed : master.tasks.GetStatus(task.taskId)
                });
            }
        }

        var rewards = response.rewards;
        if (rewards != null && rewards.revision > master.revision)
        {
            var player = master.GetHero(master.mainHeroId);
            int previousLevel = player.level;
            var promoted = master.ApplyRewards(rewards);
            XPluginUtility.FireEvent(new HomeKillsSettled
            {
                count = response.checkpoint.killCount,
                rewards = rewards
            });

            var ui = UISystem.GetSingleton();
            if (ui.TryGetWidget<UICharacter>(out var page))
                page.RefreshProgress(rewards);

            if (ui.TryGetWidget<UIHome>(out var hud))
                hud.ShowRewards(master, rewards, promoted);

            if (player.level > previousLevel)
                XPluginUtility.FireEvent(new HeroPromoted { heroId = player.heroId, previousLevel = previousLevel });
        }

        if (response.durability.Count > 0)
        {
            foreach (var hero in master.GetHeros())
                hero.ApplyDurability(response.durability);
        }

        if (response.clinic != null)
        {
            foreach (var balance in response.clinic.stock)
                master.ApplyBalance(balance);

            master.ApplyBalance(response.clinic.income);
            XPluginUtility.FireEvent(new HomeMedicineSold { sale = response.clinic });
        }

        foreach (var balance in response.stock)
            master.ApplyBalance(balance);

        if (response.revival != null)
            XPluginUtility.FireEvent(new HomeRevivalSettled { receipt = response.revival });

        if (response.food != null)
        {
            master.ApplyBalance(response.mealIncome);

            foreach (int id in response.diners)
                XPluginUtility.FireEvent(new HomeMealServed { heroId = id, productId = response.servings[id] });
        }

        if ((response.clinic != null || response.food != null)
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var shopHud))
            shopHud.RefreshCurrencies(master);

        if (response.balance != null)
        {
            master.ApplyBalance(response.balance);

            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
                widget.RefreshCurrencies(master);
        }

        return true;
    }

    /// <summary>Apply a committed learning result.</summary>
    /// <param name="code">Server outcome.</param>
    /// <param name="response">Committed skill progression.</param>
    /// <returns>True when the result was accepted.</returns>
    [RpcServerCallClient(XRpcType.Tcp)]
    public bool StudySkill(int code, SkillResponse response)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (!master)
            return false;

        bool success = code == (int)ServerError.None && master.ApplySkill(response);
        if (success)
            XPluginUtility.FireEvent(new HeroSkillsChanged { heroId = response.heroId });
        return success;
    }

    /// <summary>Open the shared character view without changing the controlled hero.</summary>
    private bool OnCharacter(ReqOpenCharacter request)
    {
        return UISystem.GetSingleton().OpenWidget<UICharacter>(widget =>
        {
            if (widget)
                widget.Show(XEntityManager.GetSingleton().QueryEntity<MasterEntity>());
        });
    }

    /// <summary>Dispose the model preview when leaving Home.</summary>
    public static void CloseCharacter()
    {
        System.Type[] widgets = { typeof(UITalent), typeof(UICharacter) };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>
    /// Activate Home after login succeeds.
    /// </summary>
    /// <param name="request">Successful login notification.</param>
    /// <returns>True when activation was scheduled.</returns>
    private bool OnEntry(LoginSucceeded request)
    {
        XCoroutine.Run(EnterHome());

        return true;
    }

    /// <summary>
    /// Activate Home outside the event dispatcher iteration.
    /// </summary>
    /// <returns>Deferred activation.</returns>
    private IEnumerator EnterHome()
    {
        yield return null;
        if (!IsActive())
            yield break;

        try
        {
            dispatcher.Load(Resolve(Config.Excel.SYSTEM_HOME));
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Home activation failed: " + exception.Message);
            XPluginUtility.FireEvent(new LoginEntryReset { failed = true });
        }
    }

    /// <summary>
    /// Close Login after Home reports readiness.
    /// </summary>
    /// <param name="result">Home readiness notification.</param>
    /// <returns>True when the handoff was scheduled.</returns>
    private bool OnReady(HomeReady result)
    {
        XCoroutine.Run(FinishEntry());

        return true;
    }

    /// <summary>
    /// Finish the handoff outside the event dispatcher iteration.
    /// </summary>
    /// <returns>Deferred Login removal.</returns>
    private IEnumerator FinishEntry()
    {
        yield return null;
        if (!IsActive())
            yield break;

        dispatcher.Unload(Resolve(Config.Excel.SYSTEM_LOGIN));
        XApp.GetSingleton().HideLaunch();

        // Unity destroys the closed login view at the end of the frame.
        yield return null;
        if (IsActive())
            XPluginUtility.FireEvent(new HomeEntered());
    }

    /// <summary>
    /// Unload Home after a return request or load failure.
    /// </summary>
    /// <param name="request">Return or failure notification.</param>
    /// <returns>True when unloading was scheduled.</returns>
    private bool OnCloseHome(IEvent request)
    {
        CloseCharacter();

        XCoroutine.Run(CloseHome());

        return true;
    }

    /// <summary>
    /// Deactivate Home outside the event dispatcher iteration.
    /// </summary>
    /// <returns>Deferred cleanup request.</returns>
    private IEnumerator CloseHome()
    {
        yield return null;
        if (!IsActive())
            yield break;

        dispatcher.Unload(Resolve(Config.Excel.SYSTEM_HOME));
    }

    /// <summary>
    /// Restore Login after Home has released its scene.
    /// </summary>
    /// <param name="result">Cleanup notification.</param>
    /// <returns>True when Login restoration was scheduled.</returns>
    private bool OnClosed(HomeClosed result)
    {
        RedPointSystem.GetSingleton().Clear();
        XCoroutine.Run(RestoreLogin());

        return true;
    }

    /// <summary>
    /// Reopen Login after the module registry has processed removal.
    /// </summary>
    /// <returns>Deferred restoration.</returns>
    private IEnumerator RestoreLogin()
    {
        yield return null;
        if (!IsActive())
            yield break;

        dispatcher.Load(Resolve(Config.Excel.SYSTEM_LOGIN));
        XPluginUtility.FireEvent(new LoginEntryReset());
    }

    /// <summary>
    /// Resolve a system through the exported product catalog.
    /// </summary>
    /// <param name="id">Configured system identifier.</param>
    /// <returns>The configured runtime module type.</returns>
    private static Type Resolve(int id)
    {
        return typeof(MasterSystem).Assembly.GetType(Config.Excel.propFunctionSystemById(id).ClassType, true);
    }
}

/// <summary>Confirmed meal at a village counter.</summary>
public sealed class HomeMealServed : IEvent
{
    /// <summary>Stock item delivered to this diner.</summary>
    public int productId;

    /// <summary>Roster identity of the diner.</summary>
    public int heroId;
}

/// <summary>Supply the simulation only after inventory and income have committed.</summary>
public sealed class HomeMedicineSold : IEvent
{
    /// <summary>Patients served in this batch.</summary>
    public ClinicSale sale;
}

/// <summary>Confirmed kill receipt for the Home simulation.</summary>
public sealed class HomeKillsSettled : IEvent
{
    /// <summary>Last durable kill number.</summary>
    public long count;

    /// <summary>Progress to publish to deployed heroes.</summary>
    public KillRewards rewards;
}

/// <summary>Server receipt for a single resurrection.</summary>
public sealed class HomeRevivalSettled : IEvent
{
    public RevivalResult receipt;
}
