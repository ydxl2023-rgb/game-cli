using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Core;
using Oathx.Pathfinder;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns scene loading, presentation readiness and asynchronous unloading.
/// </summary>
public sealed class HomeRenderWorld : XActionStateMachine, IRenderWorld
{
    /// <summary>
    /// Associated simulation identity.
    /// </summary>
    private readonly int fightId;

    /// <summary>
    /// Actor whose initial presentation is required.
    /// </summary>
    private readonly int actorId;

    /// <summary>
    /// Owned scene request.
    /// </summary>
    private AsyncOperation loading;

    /// <summary>
    /// Configured scene path.
    /// </summary>
    private string scenePath;

    /// <summary>
    /// Presentation root.
    /// </summary>
    private GameObject root;

    /// <summary>
    /// Owned controls root.
    /// </summary>
    private GameObject joystickRoot;

    /// <summary>
    /// Battle frame consumer.
    /// </summary>
    private XFightRenderer renderer;

    /// <summary>
    /// Cameras temporarily disabled by this owner.
    /// </summary>
    private readonly List<Camera> entryCameras = new List<Camera>();

    /// <summary>
    /// Listeners temporarily disabled by this owner.
    /// </summary>
    private readonly List<AudioListener> entryListeners = new List<AudioListener>();

    /// <summary>
    /// Logic installation callback.
    /// </summary>
    private Action<GridMap> installLogic;

    /// <summary>
    /// Input composition callback.
    /// </summary>
    private Action<UIJoystick, HomeCamera, Transform> bindControls;

    /// <summary>
    /// Current presentation phase.
    /// </summary>
    public RenderWorldState state
    {
        get
        {
            return (RenderWorldState)GetCurrentState().state;
        }
    }

    /// <summary>
    /// Resource unloading completion.
    /// </summary>
    public event Action closed;

    /// <summary>
    /// Loading failure.
    /// </summary>
    public event Action<Exception> failed;

    /// <summary>
    /// Register presentation lifecycle without acquiring resources.
    /// </summary>
    /// <param name="sourceFightId">Associated fight identity.</param>
    /// <param name="sourceActorId">Required actor identity.</param>
    public HomeRenderWorld(int sourceFightId, int sourceActorId)
    {
        fightId = sourceFightId;
        actorId = sourceActorId;
        foreach (RenderWorldState value in Enum.GetValues(typeof(RenderWorldState)))
            AddState(value, null);
        SetState(RenderWorldState.Created);
    }

    /// <summary>
    /// Begin loading the configured scene and its presentation dependencies.
    /// </summary>
    /// <param name="path">Scene path resolved by product configuration.</param>
    /// <param name="install">Initializes logic from the detached navigation map.</param>
    /// <param name="bind">Connects private input references after visual validation.</param>
    public void Load(string path, Action<GridMap> install, Action<UIJoystick, HomeCamera, Transform> bind)
    {
        if (state != RenderWorldState.Created)
            throw new InvalidOperationException("Presentation can only load once.");

        scenePath = path;
        installLogic = install ?? throw new ArgumentNullException(nameof(install));
        bindControls = bind ?? throw new ArgumentNullException(nameof(bind));

        SetState(RenderWorldState.Loading);
        XCoroutine.Run(LoadScene());
    }

    /// <summary>
    /// Enable presentation advancement after composition is ready.
    /// </summary>
    public void Run()
    {
        if (state != RenderWorldState.Ready)
            throw new InvalidOperationException("Presentation is not ready.");

        SetState(RenderWorldState.Running);
    }

    /// <summary>
    /// Suspend presentation advancement while retaining resources.
    /// </summary>
    public void Pause()
    {
        if (state == RenderWorldState.Running)
            SetState(RenderWorldState.Ready);
    }

    /// <summary>
    /// Consume ordered initialization or gameplay commands.
    /// </summary>
    /// <param name="frame">Ordered logic commands, including initial and final frames.</param>
    public void Apply(FightFrame frame)
    {
        if (renderer == null || state == RenderWorldState.Unloading || state == RenderWorldState.Closed)
            throw new InvalidOperationException("Presentation cannot accept frames.");

        renderer.Apply(frame);
    }

    /// <summary>
    /// Advance only a running presentation world.
    /// </summary>
    /// <param name="deltaTime">Elapsed display frame duration.</param>
    /// <param name="interpolation">Fixed-step remainder fraction.</param>
    public void Update(float deltaTime, float interpolation)
    {
        if (state == RenderWorldState.Running)
            renderer.Update(deltaTime, interpolation);
    }

    /// <summary>
    /// Find a loaded actor visual.
    /// </summary>
    /// <param name="id">Logical actor identity.</param>
    /// <param name="view">Loaded actor transform, or null.</param>
    /// <returns>Whether the actor presentation exists.</returns>
    public bool TryGetView(int id, out Transform view)
    {
        view = null;

        return renderer != null && renderer.TryGetView(id, out view);
    }

    /// <summary>
    /// Unload this owner's resources, including a late scene load.
    /// </summary>
    public void Dispose()
    {
        if (state == RenderWorldState.Unloading || state == RenderWorldState.Closed)
            return;

        SetState(RenderWorldState.Unloading);
        installLogic = null;
        bindControls = null;
        try
        {
            renderer?.Dispose();
        }
        finally
        {
            renderer = null;
            if (root)
                UnityEngine.Object.Destroy(root);
            if (joystickRoot)
                UnityEngine.Object.Destroy(joystickRoot);
            XCoroutine.Run(CloseScene());
        }
    }

    /// <summary>
    /// Install authored presentation assets and initialize logic with detached navigation data.
    /// </summary>
    /// <param name="prefab">Authored actor visual template.</param>
    /// <param name="navigation">Authored baked grid asset.</param>
    /// <param name="controls">Authored directional control template.</param>
    /// <param name="parent">Scene-owned presentation parent.</param>
    /// <param name="camera">Loaded Home camera controller.</param>
    internal void InstallSceneResources(GameObject prefab, GridMapAsset navigation, GameObject controls,
        Transform parent, HomeCamera camera)
    {
        if (!prefab || !navigation || !controls)
            throw new InvalidOperationException("Home presentation assets are missing.");

        root = new GameObject("HomeActors");
        root.transform.SetParent(parent, false);
        renderer = new XFightRenderer(fightId, root.transform, prefab);
        joystickRoot = UnityEngine.Object.Instantiate(controls, parent);
        var joystick = joystickRoot.GetComponentInChildren<UIJoystick>();
        if (!joystick)
            throw new InvalidOperationException("Home joystick binding is missing.");

        installLogic(navigation.CreateMap());
        if (state != RenderWorldState.Loading)
            return;

        if (!TryGetView(actorId, out var view) || !view.GetComponentInChildren<Renderer>())
            throw new InvalidOperationException("Home actor model is missing.");

        var animator = view.GetComponentInChildren<Animator>();
        if (!animator || !animator.runtimeAnimatorController)
            throw new InvalidOperationException("Home actor animation controller is missing.");

        bindControls(joystick, camera, view);
        if (state != RenderWorldState.Loading)
            return;

        installLogic = null;
        bindControls = null;

        SetState(RenderWorldState.Ready);
    }

    /// <summary>
    /// Acquire the scene and complete presentation installation.
    /// </summary>
    /// <returns>The owned asynchronous loading sequence.</returns>
    private IEnumerator LoadScene()
    {
        yield return null;
        if (state != RenderWorldState.Loading)
            yield break;
        Exception error = null;
        try
        {
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
                throw new InvalidOperationException("Home scene is absent from Build Settings.");

            if (SceneManager.GetSceneByPath(scenePath).isLoaded)
                throw new InvalidOperationException("Home is already open outside its runtime owner.");

            loading = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            if (loading == null)
                throw new InvalidOperationException("Unity rejected the Home scene load.");
        }
        catch (Exception exception)
        {
            error = exception;
        }
        if (error != null)
        {
            Fail(error);
            yield break;
        }
        yield return loading;
        if (state != RenderWorldState.Loading)
            yield break;
        try
        {
            var scene = SceneManager.GetSceneByPath(scenePath);
            HomeCamera controller = null;
            HomeSceneBindings bindings = null;
            foreach (var item in scene.GetRootGameObjects())
            {
                if (!controller)
                    controller = item.GetComponentInChildren<HomeCamera>(true);
                if (!bindings)
                    bindings = item.GetComponentInChildren<HomeSceneBindings>(true);
            }
            if (!controller || !controller.GetComponent<Camera>() || !bindings)
                throw new InvalidOperationException("Home scene bindings or camera are missing.");

            foreach (var camera in UnityEngine.Object.FindObjectsOfType<Camera>())
            {
                if (camera.gameObject.scene != scene && camera.enabled && camera.CompareTag("MainCamera"))
                {
                    entryCameras.Add(camera);
                    camera.enabled = false;
                }
            }
            foreach (var listener in UnityEngine.Object.FindObjectsOfType<AudioListener>())
            {
                if (listener.gameObject.scene != scene && listener.enabled)
                {
                    entryListeners.Add(listener);
                    listener.enabled = false;
                }
            }

            SceneManager.SetActiveScene(scene);
            controller.ResetView();
            var homeListener = controller.GetComponent<AudioListener>();
            if (homeListener)
                homeListener.enabled = true;
            bindings.Bind(this, controller);
        }
        catch (Exception exception)
        {
            error = exception;
        }
        if (error != null)
            Fail(error);
    }

    /// <summary>
    /// Report failure and guarantee owned resource cleanup.
    /// </summary>
    /// <param name="error">Failure encountered during presentation preparation.</param>
    private void Fail(Exception error)
    {
        if (state != RenderWorldState.Loading)
            return;

        SetState(RenderWorldState.Failed);
        try
        {
            failed?.Invoke(error);
        }
        finally
        {
            Dispose();
        }
    }

    /// <summary>
    /// Drain loading and restore rendering only after scene unload.
    /// </summary>
    /// <returns>The owned asynchronous unloading sequence.</returns>
    private IEnumerator CloseScene()
    {
        yield return null;
        if (loading != null)
        {
            while (!loading.isDone)
                yield return null;
            var scene = SceneManager.GetSceneByPath(scenePath);
            if (scene.IsValid() && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
        }
        foreach (var camera in entryCameras)
        {
            if (camera)
                camera.enabled = true;
        }

        foreach (var listener in entryListeners)
        {
            if (listener)
                listener.enabled = true;
        }

        entryCameras.Clear();
        entryListeners.Clear();
        loading = null;

        SetState(RenderWorldState.Closed);
        try
        {
            closed?.Invoke();
        }
        finally
        {
            closed = null;
            failed = null;
        }
    }
}
