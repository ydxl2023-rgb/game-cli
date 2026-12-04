using System;
using System.Collections;
using Oathx.Core;
using UnityEngine;

/// <summary>
/// Coordinates configured Login and Home lifetimes through application events.
/// </summary>
public sealed class MasterSystem : RuntimeSystem
{
    /// <summary>
    /// Whether a Home activation has been accepted.
    /// </summary>
    private bool homeRequested;

    /// <summary>
    /// Whether the configured Home module was actually created.
    /// </summary>
    private bool homeCreated;

    /// <summary>
    /// Whether Home is completing its asynchronous cleanup.
    /// </summary>
    private bool closing;

    /// <summary>
    /// Failure result retained until cleanup completes.
    /// </summary>
    private bool failed;

    /// <summary>
    /// Register the local navigation event boundary.
    /// </summary>
    /// <returns>True after subscriptions are installed.</returns>
    public override bool OnActive()
    {
        Subscribe<LoginSucceeded>(OnEntry);
        Subscribe<HomeReady>(OnReady);
        Subscribe<HomeLoadFailed>(OnFailure);
        Subscribe<ReturnToLogin>(OnReturn);
        Subscribe<HomeClosed>(OnClosed);

        return true;
    }

    /// <summary>
    /// Invalidate pending coordinator work before plugin teardown.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        homeRequested = false;
        homeCreated = false;
        closing = false;
    }

    /// <summary>
    /// Accept at most one scene entry after successful login.
    /// </summary>
    /// <param name="request">Local entry intent.</param>
    private void OnEntry(LoginSucceeded request)
    {
        if (homeRequested || closing)
            return;

        homeRequested = true;
        failed = false;
        XCoroutine.Run(EnterHome());
    }

    /// <summary>
    /// Activate Home after dispatch iteration has finished.
    /// </summary>
    /// <returns>Deferred activation.</returns>
    private IEnumerator EnterHome()
    {
        yield return null;
        if (!IsActive() || !homeRequested || closing)
            yield break;

        try
        {
            dispatcher.Load(Resolve(Config.Excel.SYSTEM_HOME));
            homeCreated = true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Home activation failed: " + exception.Message);
            homeRequested = false;
            XPluginUtility.FireEvent(new LoginEntryReset { failed = true });
        }
    }

    /// <summary>
    /// Close Login only after Home has reported readiness.
    /// </summary>
    /// <param name="result">Scene readiness notification.</param>
    private void OnReady(HomeReady result)
    {
        if (homeRequested && !closing)
            XCoroutine.Run(FinishEntry());
    }

    /// <summary>
    /// Finish the handoff outside the event dispatcher iteration.
    /// </summary>
    /// <returns>Deferred Login removal.</returns>
    private IEnumerator FinishEntry()
    {
        yield return null;
        if (!IsActive() || !homeRequested || closing)
            yield break;

        dispatcher.Unload(Resolve(Config.Excel.SYSTEM_LOGIN));
        XApp.GetSingleton().HideLaunch();
    }

    /// <summary>
    /// Keep Login visible while failed Home resources are released.
    /// </summary>
    /// <param name="result">Load failure notification.</param>
    private void OnFailure(HomeLoadFailed result)
    {
        failed = true;
        OnReturn(new ReturnToLogin());
    }

    /// <summary>
    /// Request cleanup once, retaining the transition lock until completion.
    /// </summary>
    /// <param name="request">Return intent.</param>
    private void OnReturn(ReturnToLogin request)
    {
        if (!homeRequested || closing)
            return;

        closing = true;
        XCoroutine.Run(CloseHome());
    }

    /// <summary>
    /// Deactivate Home outside dispatcher iteration.
    /// </summary>
    /// <returns>Deferred cleanup request.</returns>
    private IEnumerator CloseHome()
    {
        yield return null;
        if (!IsActive())
            yield break;

        if (homeCreated)
            dispatcher.Unload(Resolve(Config.Excel.SYSTEM_HOME));
        else
            OnClosed(new HomeClosed());
    }

    /// <summary>
    /// Restore Login only after the owned scene has disappeared.
    /// </summary>
    /// <param name="result">Cleanup notification.</param>
    private void OnClosed(HomeClosed result)
    {
        if (closing)
            XCoroutine.Run(RestoreLogin());
    }

    /// <summary>
    /// Reopen Login and clear its busy state after registry removal.
    /// </summary>
    /// <returns>Deferred restoration.</returns>
    private IEnumerator RestoreLogin()
    {
        yield return null;
        if (!IsActive())
            yield break;

        homeRequested = false;
        homeCreated = false;
        closing = false;
        dispatcher.Load(Resolve(Config.Excel.SYSTEM_LOGIN));
        XPluginUtility.FireEvent(new LoginEntryReset { failed = failed });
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
