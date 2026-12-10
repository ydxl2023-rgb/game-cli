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
public sealed class HomeSystem : RuntimeSystem
{
    /// <summary>
    /// World retained until asynchronous close completes.
    /// </summary>
    private HomeWorld world;

    /// <summary>Last checkpoint hour, used to avoid per-frame SQL writes.</summary>
    private long savedHour;

    /// <summary>Last checkpoint event revision.</summary>
    private int savedEventRevision;

    /// <summary>
    /// Create the world and subscribe to the application clock.
    /// </summary>
    /// <returns>Whether startup was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HeroSkillsChanged>(OnHeroSkillsChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<ReqHomeTask>(OnTask);

        return InstallHome();
    }

    /// <summary>
    /// Stop ticking and request world-owned cleanup.
    /// </summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        UninstallHome();
    }

    /// <summary>
    /// Forward the framework clock to the single owned world handle.
    /// </summary>
    /// <param name="deltaTime">Elapsed application frame duration.</param>
    public override void Update(float deltaTime)
    {
        world?.Update(deltaTime);
        if (world != null && world.state == PlayWorldState.Fight)
        {
            long hour = world.displayWorld.worldTime.totalMinutes / 60;
            if (hour != savedHour || world.eventRevision != savedEventRevision)
                SaveCheckpoint();
        }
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

        savedHour = -1;
        savedEventRevision = -1;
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
        SaveCheckpoint();
        world?.Shutdown();
    }

    /// <summary>Persist a complete simulation boundary through the shared RPC entry.</summary>
    /// <returns>Whether a checkpoint was available to send.</returns>
    private bool SaveCheckpoint()
    {
        var checkpoint = world?.CaptureWorld();
        if (checkpoint == null)
            return false;

        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
        Rpc.SaveWorld(new ReqSaveWorld
        {
            sessionToken = login.sessionToken,
            checkpoint = checkpoint
        });
        savedHour = world.displayWorld.worldTime.totalMinutes / 60;
        savedEventRevision = world.eventRevision;

        return true;
    }

    /// <summary>Open the HUD only after the Home scene is ready.</summary>
    /// <param name="result">Home readiness notification.</param>
    /// <returns>Whether widget loading was accepted.</returns>
    private bool OnHomeReady(HomeReady result)
    {
        return UISystem.GetSingleton().OpenWidget<UIHome>(widget =>
        {
            if (widget && IsActive())
            {
                var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                widget.Invalidate(master);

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

    /// <summary>Refresh the HUD after committed task progression.</summary>
    /// <param name="result">Task change notification.</param>
    /// <returns>True when an open HUD was refreshed.</returns>
    private bool OnTaskChanged(TaskChanged result)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();

        return UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget) && widget.Invalidate(master);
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
        Debug.LogWarning("Home world failed: " + error.Message);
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
