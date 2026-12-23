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
        Subscribe<ReqOpenSkill>(OnOpenSkill);
        Subscribe<ReqCloseSkill>(OnCloseSkill);
        Subscribe<ReqSelectSkillHero>(OnSelectSkillHero);
        Subscribe<ReqLearnSkill>(OnLearnSkill);

        return true;
    }

    /// <summary>
    /// Release coordinator subscriptions before plugin teardown.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        CloseSkills();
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

        if (response.scheduledTasks != null)
        {
            int resting = master.tasks.restingFacility;
            var previous = master.tasks.GetCurrentTask();
            master.tasks.Apply(response.scheduledTasks);

            var task = master.tasks.GetCurrentTask();
            if (previous?.taskId != task?.taskId || resting != master.tasks.restingFacility)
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
        }

        if (response.clinic != null)
        {
            master.ApplyBalance(response.clinic.medicine);
            master.ApplyBalance(response.clinic.income);
            XPluginUtility.FireEvent(new HomeMedicineSold { sale = response.clinic });
        }

        if (response.food != null)
        {
            master.ApplyBalance(response.food);
            master.ApplyBalance(response.mealIncome);

            foreach (int id in response.diners)
                XPluginUtility.FireEvent(new HomeMealServed { heroId = id });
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

    /// <summary>Apply a committed learning result and refresh the open skill page.</summary>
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
        if (UISystem.GetSingleton().TryGetWidget<UISkill>(out var widget))
        {
            widget.Invalidate(master);
            widget.ShowResult(success ? Config.Excel.SKILL_LEARN_SUCCESS : Config.Excel.SKILL_LEARN_FAILED);
        }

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

    /// <summary>Open the skill catalog for the main hero.</summary>
    /// <param name="request">Home learning entry.</param>
    /// <returns>Whether loading was accepted.</returns>
    private bool OnOpenSkill(ReqOpenSkill request)
    {
        return UISystem.GetSingleton().OpenWidget<UISkill>(widget =>
        {
            if (widget)
            {
                var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                if (master)
                    widget.Invalidate(master, request.heroId);
            }
        });
    }

    /// <summary>Show another owned hero without changing the Home actor.</summary>
    /// <param name="request">Selected persistent hero identity.</param>
    /// <returns>Whether the open page was refreshed.</returns>
    private bool OnSelectSkillHero(ReqSelectSkillHero request)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (!master)
            return false;

        return UISystem.GetSingleton().TryGetWidget<UISkill>(out var widget)
            && widget.Invalidate(master, request.heroId);
    }

    /// <summary>Request learning through the configured server session.</summary>
    /// <param name="request">Hero and skill selected by the page.</param>
    /// <returns>True when an authenticated request was sent.</returns>
    private bool OnLearnSkill(ReqLearnSkill request)
    {
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        if (string.IsNullOrEmpty(login.sessionToken))
            return false;

        Rpc.StudySkill(new ReqStudySkill
        {
            heroId = request.heroId,
            skillId = request.skillId,
            sessionToken = login.sessionToken
        });

        return true;
    }

    /// <summary>Close the learning page.</summary>
    /// <param name="request">Page close intent.</param>
    /// <returns>True after requesting closure.</returns>
    private bool OnCloseSkill(ReqCloseSkill request)
    {
        CloseSkills();

        return true;
    }

    /// <summary>Dispose the model preview when leaving Home.</summary>
    public static void CloseCharacter()
    {
        System.Type[] widgets = { typeof(UITalent), typeof(UICharacter) };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Release the learning page and cancel pending loading.</summary>
    private void CloseSkills()
    {
        Type[] widgets = new Type[]
        {
            typeof(UISkill)
        };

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
        CloseSkills();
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
