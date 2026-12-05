using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;
using Oathx.Pathfinder;
using Oathx.Render;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Presentation parameter shared with the authored Home hero controller.</summary>
public static class HomeHeroAnimation
{
    /// <summary>Legacy locomotion speed parameter.</summary>
    public const string speed = "speed";
}

/// <summary>Owns the local Home fight, navigation, manual input, and scene presentation.</summary>
public sealed class HomeWorld : MonoBehaviour
{
    /// <summary>Independent original hero visual.</summary>
    [SerializeField]
    private GameObject actorPrefab;

    /// <summary>Grid derived from the approved source walkable region.</summary>
    [SerializeField]
    private GridMapAsset navigationAsset;

    /// <summary>Authored overlay control prefab.</summary>
    [SerializeField] private GameObject joystickPrefab;

    /// <summary>Owned overlay instance.</summary>
    private GameObject joystickRoot;

    /// <summary>Current directional pointer control.</summary>
    private HomeJoystick joystick;

    /// <summary>Scene-owned battle factory.</summary>
    private readonly XFightSystem battles = new XFightSystem();

    /// <summary>Actor registered in the owned Home runtime.</summary>
    private IActor controlledActor;

    /// <summary>Last observed input owner, used to stop obsolete navigation.</summary>
    private IInput previousInput;

    /// <summary>Scene navigation instance.</summary>
    private PathfinderService navigation;

    /// <summary>Ordered frame consumer.</summary>
    private XFightRenderer fightRenderer;

    /// <summary>Persistent hero independent of the actor.</summary>
    private HeroEntity hero;

    /// <summary>Owned visual root.</summary>
    private GameObject visualRoot;

    /// <summary>Actor presentation transform.</summary>
    private Transform actorView;

    /// <summary>Actor presentation animator.</summary>
    private Animator animator;

    /// <summary>Home view controller.</summary>
    private HomeCamera cameraController;

    /// <summary>Projection used to interpret world clicks.</summary>
    private Camera cameraView;

    /// <summary>Last fixed navigation position submitted to battle.</summary>
    private F64Vector3D position;

    /// <summary>Previous accepted position for presentation interpolation.</summary>
    private Vector3 previousViewPosition;

    /// <summary>Current accepted position for presentation interpolation.</summary>
    private Vector3 currentViewPosition;

    /// <summary>Presentation target heading, approached independently of the fixed simulation rate.</summary>
    private Quaternion targetViewRotation;

    /// <summary>Latest camera-relative manual direction.</summary>
    private Vector3 steeringDirection;

    /// <summary>Maximum presentation rotation rate in degrees per second.</summary>
    private const float turnSpeed = 720f;

    /// <summary>Short grace interval across navigation reservation handoffs.</summary>
    private float locomotionGrace;

    /// <summary>Configured legacy locomotion parameter value.</summary>
    private float locomotionSpeed;

    /// <summary>Fixed-timestep scheduling remainder.</summary>
    private double accumulated;

    /// <summary>Keyboard was commanding motion during the preceding frame.</summary>
    private bool keyboardMoving;

    /// <summary>Eligible world pointer press.</summary>
    private bool pointerPressed;

    /// <summary>Initial pointer coordinate for distinguishing pan from click.</summary>
    private Vector2 pointerOrigin;

    /// <summary>Largest pointer displacement during the current gesture.</summary>
    private float pointerTravel;

    /// <summary>Last accepted destination cell, preventing identical requests from restarting crowd planning.</summary>
    private GridCell? movementGoal;

    /// <summary>Registered Home actor identity.</summary>
    private int actorId;

    /// <summary>Read-only runtime handle for diagnostics and scene integration.</summary>
    public IFightRuntime runtime
    { get; private set; }

    /// <summary>Create the default configured hero and a new independent Home fight.</summary>
    /// <param name="controller">Loaded Home camera.</param>
    public void Initialize(HomeCamera controller)
    {
        if (runtime != null)
            throw new InvalidOperationException("Home runtime is already initialized.");
        if (!actorPrefab || !navigationAsset || !joystickPrefab)
            throw new InvalidOperationException("Home actor, navigation, or joystick asset is missing.");

        var setting = JsonConvert.DeserializeObject<HomeRuntimeSetting>(
            Config.Excel.propConstById(Config.Excel.CONST_HOME_RUNTIME).Value);
        if (setting.tickRate <= 0 || setting.tickRate > 120)
            throw new InvalidOperationException("Invalid Home fixed tick rate.");

        try
        {
            var savePath = Path.Combine(Application.persistentDataPath,
                StorageKey.For<HomeSystem, HeroEntity>(value => value.heroId), setting.heroId + ".json");
            if (File.Exists(savePath) || File.Exists(savePath + ".bak"))
            {
                hero = HeroStore.Load(savePath, out var recovered);
                if (hero.configurationId != setting.heroId)
                    throw new InvalidOperationException("Home save belongs to a different hero.");
                if (recovered)
                    Debug.LogWarning("Home hero recovered from its last-good backup.");
            }
            else
            {
                hero = new HeroEntity(setting.heroId, setting.heroId);
                hero.Unlock();
                HeroStore.Save(savePath, hero);
            }

            var map = navigationAsset.CreateMap();
            // Click routes use partitioned search; manual direction input still performs direct swept movement.
            navigation = new PathfinderService(map, new PathfinderOptions
            {
                algorithm = PathfinderAlgorithm.Partitioned,
                clusterSize = 32,
                smoothPaths = false
            });
            actorId = setting.actorId;
            var spawn = F64Vector3D.FromRaw(ToFixed(setting.spawnX).Raw, 0, ToFixed(setting.spawnZ).Raw);
            if (!navigation.TryAddAgent(actorId, spawn, ToFixed(hero.GetBaseAttributes().Speed)))
                throw new InvalidOperationException("Configured Home spawn is not walkable.");

            navigation.TryGetAgentState(actorId, out var initial);
            position = initial.position;
            locomotionSpeed = (float)hero.GetBaseAttributes().Speed;
            previousViewPosition = new Vector3(position.X.Float, position.Y.Float, position.Z.Float);
            currentViewPosition = previousViewPosition;
            runtime = battles.CreateFight(setting.fightId, Array.Empty<int>(), f64.Ratio(1, setting.tickRate));
            controlledActor = runtime.RegisterActor(actorId, setting.campId);
            controlledActor.SetInput(new AIMaster(controlledActor));
            previousInput = controlledActor.input;
            visualRoot = new GameObject("HomeActors");
            visualRoot.transform.SetParent(transform, false);
            fightRenderer = new XFightRenderer(runtime.fightId, visualRoot.transform, actorPrefab);
            fightRenderer.Apply(runtime.initialFrame);
            SubmitPosition(position);
            fightRenderer.TryGetView(actorId, out actorView);
            actorView.localPosition = new Vector3(position.X.Float, position.Y.Float, position.Z.Float);
            animator = actorView.GetComponentInChildren<Animator>();
            targetViewRotation = actorView.rotation;
            cameraController = controller;
            cameraView = controller.GetComponent<Camera>();
            controller.Follow(actorView);
            joystickRoot = Instantiate(joystickPrefab, transform);
            joystick = joystickRoot.GetComponentInChildren<HomeJoystick>();
            if (!joystick)
                throw new InvalidOperationException("Home joystick binding is missing.");
            joystick.pressedChanged += OnJoystickPressedChanged;
            controller.SetPointerBlocker(joystick.BlocksPointer);
        }
        catch
        {
            Shutdown();
            throw;
        }
    }

    /// <summary>Submit a world destination through the current manual input.</summary>
    /// <param name="worldPosition">World point picked by the user.</param>
    /// <returns>Whether a walkable destination was accepted.</returns>
    public bool RequestMove(Vector3 worldPosition)
    {
        if (runtime == null || controlledActor.input is not AIMaster manual)
            return false;

        var target = F64Vector3D.FromRaw(ToFixed(worldPosition.x).Raw, 0, ToFixed(worldPosition.z).Raw);
        if (!navigation.TryFindPath(position, target, out var path))
            return false;

        manual.SetDestination(target);

        return true;
    }

    /// <summary>Stop manual movement at the next fixed simulation tick.</summary>
    public void StopMove()
    {
        if (runtime != null && controlledActor.input is AIMaster manual)
            manual.StopMove();
    }

    /// <summary>Release the actor, input, navigation and presentation before unloading Home.</summary>
    public void Shutdown()
    {
        if (cameraController)
        {
            cameraController.Follow(null);
            cameraController.SetPointerBlocker(null);
        }
        try
        {
            if (runtime != null)
                battles.DestroyFight(runtime, out var frame);
        }
        finally
        {
            ReleaseSceneState();
        }
    }

    /// <summary>Release presentation and host references even when custom input disposal fails.</summary>
    private void ReleaseSceneState()
    {
        if (joystick)
        {
            joystick.pressedChanged -= OnJoystickPressedChanged;
            joystick.Cancel();
        }
        if (joystickRoot)
            Destroy(joystickRoot);
        joystick = null;
        joystickRoot = null;
        fightRenderer?.Dispose();
        if (visualRoot)
            Destroy(visualRoot);
        if (hero != null)
            hero.Destroy();

        runtime = null;
        navigation = null;
        controlledActor = null;
        previousInput = null;
        fightRenderer = null;
        hero = null;
        visualRoot = null;
        actorView = null;
        animator = null;
        cameraController = null;
        cameraView = null;
        accumulated = 0;
        locomotionGrace = 0f;
        movementGoal = null;
        keyboardMoving = false;
        pointerPressed = false;
    }

    /// <summary>Sample Unity input and advance fixed simulation steps.</summary>
    private void Update()
    {
        if (runtime == null)
            return;

        try
        {
            ReadPointer();
            accumulated += Math.Min(Time.deltaTime, 0.25f);
            var step = runtime.deltaTime.Double;
            while (accumulated >= step)
            {
                SynchronizeInput();
                ReadDirectionalInput();
                Step();
                accumulated -= step;
            }
            actorView.localPosition = Vector3.Lerp(previousViewPosition, currentViewPosition,
                (float)(accumulated / step));
            actorView.rotation = Quaternion.RotateTowards(actorView.rotation, targetViewRotation,
                turnSpeed * Time.deltaTime);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            try
            {
                Shutdown();
            }
            finally
            {
                Oathx.Core.XPluginUtility.FireEvent(new HomeLoadFailed());
            }
        }
    }

    /// <summary>Discard gestures and navigation belonging to a replaced input.</summary>
    private void SynchronizeInput()
    {
        if (!ReferenceEquals(previousInput, controlledActor.input))
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            previousInput = controlledActor.input;
            pointerPressed = false;
            pointerTravel = 0f;
            keyboardMoving = false;
            joystick.Cancel();
        }
    }

    /// <summary>Advance navigation and submit only its accepted fixed-point displacement.</summary>
    private void Step()
    {
        if (controlledActor.input is AIMaster manual)
        {
            if (manual.TryTakeStop())
            {
                navigation.StopAgentImmediately(actorId);
                movementGoal = null;
            }
            if (manual.TryTakeDestination(out var target))
                ApplyDestination(target);
            if (manual.TryGetMoveDirection(out var moveDirection))
            {
                movementGoal = null;
                navigation.MoveAgent(actorId, moveDirection, runtime.deltaTime);
            }
        }

        navigation.Update(runtime.deltaTime, 1);
        navigation.TryGetAgentState(actorId, out var state);
        var before = position;
        SubmitPosition(state.position);
        position = state.position;
        var direction = new Vector3((position.X - before.X).Float, 0f, (position.Z - before.Z).Float);
        previousViewPosition = currentViewPosition;
        currentViewPosition = new Vector3(position.X.Float, position.Y.Float, position.Z.Float);
        if (direction.sqrMagnitude > 0.000001f)
            targetViewRotation = Quaternion.LookRotation(keyboardMoving ? steeringDirection : direction);
        bool moved = direction.sqrMagnitude > 0.000001f;
        locomotionGrace = moved ? 0.15f : Mathf.Max(0f, locomotionGrace - runtime.deltaTime.Float);
        bool walking = moved || (locomotionGrace > 0f && navigation.HasDestination(actorId));
        if (animator)
            animator.SetFloat(HomeHeroAnimation.speed, walking ? locomotionSpeed : 0f);
    }

    /// <summary>Accept an input destination without searching twice or preserving an invalid manual route.</summary>
    /// <param name="target">Fixed-point input destination.</param>
    private void ApplyDestination(F64Vector3D target)
    {
        if (navigation.TryWorldToCell(target, out var cell))
        {
            bool changed = !movementGoal.HasValue || movementGoal.Value.x != cell.x
                || movementGoal.Value.z != cell.z;
            if (!changed && navigation.HasDestination(actorId))
                return;
            if (navigation.TrySetDestination(actorId, cell))
            {
                movementGoal = cell;

                return;
            }
        }
        if (keyboardMoving)
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
        }
    }

    /// <summary>Convert an accepted absolute navigation position into a battle frame.</summary>
    /// <param name="next">New fixed-point world position.</param>
    private void SubmitPosition(F64Vector3D next)
    {
        var previous = runtime.currentTick == 0 ? F64Vector3D.Zero : position;
        runtime.SubmitInputs(checked((int)runtime.currentTick + 1), new[] {
            new FightInput(actorId, next.X - previous.X, next.Z - previous.Z)
        });
        if (!runtime.TryStep(out var frame))
            throw new InvalidOperationException("Home simulation did not accept its local frame.");

        fightRenderer.Apply(frame);
    }

    /// <summary>Stop obsolete routes even when a complete pointer gesture falls between fixed ticks.</summary>
    /// <param name="pressed">Whether the joystick acquired a pointer.</param>
    private void OnJoystickPressedChanged(bool pressed)
    {
        if (pressed)
            pointerPressed = false;
        StopMove();
    }

    /// <summary>Submit joystick or keyboard directions without constructing path destinations.</summary>
    private void ReadDirectionalInput()
    {
        if (controlledActor.input is not AIMaster manual)
            return;

        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
            - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float z = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
            - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        if (joystick.pressed)
        {
            x = joystick.axis.x;
            z = joystick.axis.y;
        }
        if (x == 0f && z == 0f)
        {
            if (keyboardMoving || joystick.pressed)
                StopMove();
            keyboardMoving = false;

            return;
        }

        keyboardMoving = true;
        var forward = cameraView.transform.forward;
        forward.y = 0f;
        var right = cameraView.transform.right;
        right.y = 0f;
        steeringDirection = (right.normalized * x + forward.normalized * z).normalized;
        manual.SetMoveDirection(F64Vector3D.FromRaw(
            ToFixed(steeringDirection.x).Raw, 0, ToFixed(steeringDirection.z).Raw));
    }

    /// <summary>Accept clicks or taps while retaining drag and pinch gestures for the camera.</summary>
    private void ReadPointer()
    {
        if (Input.touchCount > 1)
        {
            pointerPressed = false;

            return;
        }

        bool begin = Input.GetMouseButtonDown(0);
        bool end = Input.GetMouseButtonUp(0);
        Vector2 point = Input.mousePosition;
        int pointerId = -1;
        if (Input.touchCount == 1)
        {
            var touch = Input.GetTouch(0);
            begin = touch.phase == TouchPhase.Began;
            end = touch.phase == TouchPhase.Ended;
            point = touch.position;
            pointerId = touch.fingerId;
            if (touch.phase == TouchPhase.Canceled)
                pointerPressed = false;
        }

        bool overUi = joystick.BlocksPointer(pointerId, point)
            || (EventSystem.current && EventSystem.current.IsPointerOverGameObject(pointerId));
        if (begin)
        {
            pointerPressed = !overUi;
            pointerOrigin = point;
            pointerTravel = 0f;
        }
        if (pointerPressed)
            pointerTravel = Mathf.Max(pointerTravel, Vector2.Distance(pointerOrigin, point));
        if (!end)
            return;

        if (pointerPressed && pointerTravel < 8f && !overUi)
        {
            var plane = new Plane(Vector3.up, new Vector3(0f, position.Y.Float, 0f));
            var ray = cameraView.ScreenPointToRay(point);
            if (plane.Raycast(ray, out var distance))
                RequestMove(ray.GetPoint(distance));
        }

        pointerPressed = false;
    }

    /// <summary>Drop pending motion when application focus is lost.</summary>
    /// <param name="focused">Whether the application regained focus.</param>
    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            pointerPressed = false;
            if (joystick)
                joystick.Cancel();
            keyboardMoving = false;
            StopMove();
        }
    }

    /// <summary>Release owned runtime state if the scene is destroyed externally.</summary>
    private void OnDestroy()
    {
        Shutdown();
    }

    /// <summary>Quantize host coordinates once at the deterministic simulation boundary.</summary>
    /// <param name="value">Finite configuration or Unity coordinate.</param>
    /// <returns>Checked fixed-point value.</returns>
    private static f64 ToFixed(double value)
    {
        return ExpressionFixed.Parse(value.ToString("R", CultureInfo.InvariantCulture));
    }
}

/// <summary>Local Home defaults exported from the product constant table.</summary>
public sealed class HomeRuntimeSetting
{
    /// <summary>Default playable hero configuration.</summary>
    public int heroId
    { get; set; }

    /// <summary>Local actor identity.</summary>
    public int actorId
    { get; set; }

    /// <summary>Local fight identity.</summary>
    public int fightId
    { get; set; }

    /// <summary>Player camp.</summary>
    public int campId
    { get; set; }

    /// <summary>Configured spawn X.</summary>
    public double spawnX
    { get; set; }

    /// <summary>Configured spawn Z.</summary>
    public double spawnZ
    { get; set; }

    /// <summary>Fixed logic frames per second.</summary>
    public int tickRate
    { get; set; }
}

