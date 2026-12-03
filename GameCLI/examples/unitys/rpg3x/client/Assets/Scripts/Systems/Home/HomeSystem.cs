using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns additive Home scene loading, camera handoff, and asynchronous cleanup.</summary>
public sealed class HomeSystem : RuntimeSystem
{
    /// <summary>Scene request owned by this activation.</summary>
    private AsyncOperation loading;

    /// <summary>Scene owned by this activation.</summary>
    private Scene scene;

    /// <summary>Configured scene asset path.</summary>
    private string scenePath;

    /// <summary>Scene-owned Home fight and player controller.</summary>
    private HomeWorld world;

    /// <summary>Previously enabled entry cameras to restore on exit.</summary>
    private readonly List<Camera> entryCameras = new List<Camera>();

    /// <summary>Previously enabled audio listeners to restore on exit.</summary>
    private readonly List<AudioListener> entryListeners = new List<AudioListener>();

    /// <summary>Begin a local scene load after activation completes.</summary>
    /// <returns>True when the lifecycle request was accepted.</returns>
    public override bool OnActive()
    {
        return InstallHome();
    }

    /// <summary>Drain an uncancellable Unity load before unloading the owned scene.</summary>
    public override void OnDetive()
    {
        UninstallHome();
    }

    /// <summary>Begin the owned Home loading sequence.</summary>
    /// <returns>True when loading is scheduled.</returns>
    private bool InstallHome()
    {
        XCoroutine.Run(LoadScene());

        return true;
    }

    /// <summary>Schedule release of both pending and loaded Home resources.</summary>
    private void UninstallHome()
    {
        if (world)
            world.Shutdown();

        XCoroutine.Run(CloseScene());
    }

    /// <summary>Load Home while keeping App and Login alive until readiness.</summary>
    /// <returns>The owned scene loading sequence.</returns>
    private IEnumerator LoadScene()
    {
        yield return null;
        if (!IsActive())
            yield break;

        string error = null;
        try
        {
            scenePath = Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path;
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
                throw new InvalidOperationException("Home scene is absent from Build Settings.");
            if (SceneManager.GetSceneByPath(scenePath).isLoaded)
                throw new InvalidOperationException("Home is already open outside its runtime owner.");

            // XRes only supports Single scene loading in this package snapshot.
            loading = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
        }
        catch (Exception exception)
        {
            error = exception.Message;
        }

        if (error != null || loading == null)
        {
            Fail(error ?? "Unity rejected the Home scene load.");
            yield break;
        }

        yield return loading;
        if (!IsActive())
            yield break;

        scene = SceneManager.GetSceneByPath(scenePath);
        HomeCamera controller = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            controller = root.GetComponentInChildren<HomeCamera>(true);
            if (controller)
                break;
        }

        if (!controller || !controller.GetComponent<Camera>())
        {
            Fail("Home camera is missing.");
            yield break;
        }

        foreach (Camera camera in UnityEngine.Object.FindObjectsOfType<Camera>())
        {
            if (camera.gameObject.scene != scene && camera.enabled && camera.CompareTag("MainCamera"))
            {
                entryCameras.Add(camera);
                camera.enabled = false;
            }
        }

        foreach (AudioListener listener in UnityEngine.Object.FindObjectsOfType<AudioListener>())
        {
            if (listener.gameObject.scene != scene && listener.enabled)
            {
                entryListeners.Add(listener);
                listener.enabled = false;
            }
        }

        SceneManager.SetActiveScene(scene);
        controller.ResetView();
        AudioListener homeListener = controller.GetComponent<AudioListener>();
        if (homeListener)
            homeListener.enabled = true;

        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                world = root.GetComponentInChildren<HomeWorld>(true);
                if (world)
                    break;
            }
            if (!world)
                throw new InvalidOperationException("Home runtime bindings are missing.");

            world.Initialize(controller);
        }
        catch (Exception exception)
        {
            error = exception.Message;
        }
        if (error != null)
        {
            Fail(error);
            yield break;
        }

        XPluginUtility.FireEvent(new HomeReady());
    }

    /// <summary>Unload only the scene created by this activation and restore entry rendering.</summary>
    /// <returns>The cleanup sequence, including late load completion.</returns>
    private IEnumerator CloseScene()
    {
        yield return null;
        if (loading != null)
        {
            yield return loading;
            scene = SceneManager.GetSceneByPath(scenePath);
            if (scene.IsValid() && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
        }

        foreach (Camera camera in entryCameras)
        {
            if (camera)
                camera.enabled = true;
        }

        foreach (AudioListener listener in entryListeners)
        {
            if (listener)
                listener.enabled = true;
        }

        entryCameras.Clear();
        entryListeners.Clear();
        world = null;
        XPluginUtility.FireEvent(new HomeClosed());
    }

    /// <summary>Report a recoverable failure without closing Login.</summary>
    /// <param name="message">Diagnostic reason.</param>
    private void Fail(string message)
    {
        Debug.LogWarning("Home load failed: " + message);
        if (IsActive())
            XPluginUtility.FireEvent(new HomeLoadFailed());
    }
}
