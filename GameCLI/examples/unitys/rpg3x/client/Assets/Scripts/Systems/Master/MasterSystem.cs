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

        return true;
    }

    /// <summary>
    /// Release coordinator subscriptions before plugin teardown.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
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
    }

    /// <summary>
    /// Unload Home after a return request or load failure.
    /// </summary>
    /// <param name="request">Return or failure notification.</param>
    /// <returns>True when unloading was scheduled.</returns>
    private bool OnCloseHome(IEvent request)
    {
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
