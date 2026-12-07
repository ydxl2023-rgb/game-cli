using System;
using Newtonsoft.Json;
using Oathx.Battle.Maths;
using Oathx.Core;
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

    /// <summary>
    /// Create the world and subscribe to the application clock.
    /// </summary>
    /// <returns>Whether startup was accepted.</returns>
    public override bool OnActive()
    {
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
        world?.Shutdown();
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
