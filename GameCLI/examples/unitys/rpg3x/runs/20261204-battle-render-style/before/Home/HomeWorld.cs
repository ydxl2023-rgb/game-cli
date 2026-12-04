using System;
using Oathx.Core;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;
using Oathx.Pathfinder;
using Oathx.Battle.Render;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Connects Unity resources and input to the logical Home world and its frame renderer.</summary>
public sealed class HomeWorld : PlayWorld
{
    /// <summary>Configured Home defaults prepared before scene loading.</summary>
    private HomeRuntimeSetting setting;

    /// <summary>Presentation owner responsible for loading and unloading Unity resources.</summary>
    private HomeRenderWorld presentation;

    /// <summary>Last observed application focus.</summary>
    private bool focused = Application.isFocused;

    /// <summary>Pure logic owner for the loaded Home scene.</summary>
    private HomeLogicWorld logic;

    /// <summary>Current directional pointer control.</summary>
    private HomeJoystick joystick;

    /// <summary>Last observed input owner, used to stop obsolete navigation.</summary>
    private IInput previousInput;

    /// <summary>Persistent hero independent of the actor.</summary>
    private HeroEntity hero;

    /// <summary>Actor presentation transform.</summary>
    private Transform actorView;

    /// <summary>Home view controller.</summary>
    private HomeCamera cameraController;

    /// <summary>Projection used to interpret world clicks.</summary>
    private Camera cameraView;

    /// <summary>Latest camera-relative manual direction.</summary>
    private Vector3 steeringDirection;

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

    /// <summary>Submit a world destination through the current manual input.</summary>
    /// <param name="worldPosition">World point picked by the user.</param>
    /// <returns>Whether a walkable destination was accepted.</returns>
    public bool RequestMove(Vector3 worldPosition)
    {
        if (state != PlayWorldState.Fight || isClosing || isClosed || logic == null)
            return false;
        var target = F64Vector3D.FromRaw(ToFixed(worldPosition.x).Raw, 0, ToFixed(worldPosition.z).Raw);

        return logic.RequestMove(target);
    }

    /// <summary>Stop manual movement at the next fixed simulation tick.</summary>
    public void StopMove()
    {
        logic?.StopMove();
    }

    /// <summary>Prepare persistent actors before entering the loading state.</summary>
    protected override void PrepareActors()
    {
        setting = JsonConvert.DeserializeObject<HomeRuntimeSetting>(
            Config.Excel.propConstById(Config.Excel.CONST_HOME_RUNTIME).Value);
        if (setting.tickRate <= 0 || setting.tickRate > 120)
            throw new InvalidOperationException("Invalid Home fixed tick rate.");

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

    }

    /// <summary>Home enters interactive play immediately after loading dependencies complete.</summary>
    protected override void OnReadyEnter()
    {
        if (isClosing || isClosed)
        {
            base.OnReadyEnter();

            return;
        }
        Run();
        base.OnReadyEnter();
    }

    /// <summary>Enable manual control only after entering Fight.</summary>
    protected override void OnFightEnter()
    {
        logic.actor.SetInput(new AIMaster(logic.actor));
        previousInput = logic.actor.input;
        cameraController.Follow(actorView);
        joystick.pressedChanged += OnJoystickPressedChanged;
        cameraController.SetPointerBlocker(joystick.BlocksPointer);
    }

    /// <summary>Detach active controls while keeping loaded scene resources intact.</summary>
    protected override void OnFightExit()
    {
        if (joystick)
        {
            joystick.pressedChanged -= OnJoystickPressedChanged;
            joystick.Cancel();
        }
        if (cameraController)
        {
            cameraController.Follow(null);
            cameraController.SetPointerBlocker(null);
        }
        logic?.StopMove();
        if (logic != null)
            logic.actor?.SetInput(null);
        previousInput = null;
        pointerPressed = false;
        keyboardMoving = false;
        accumulated = 0;
    }

    /// <summary>Start asynchronous loading owned by this world.</summary>
    protected override void BeginLoad()
    {
        presentation = new HomeRenderWorld(setting.fightId, setting.actorId);
        renderWorld = presentation;
        presentation.failed += OnRenderFailed;
        presentation.closed += OnRenderClosed;
        presentation.Load(Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path,
            InstallLogic, BindControls);
    }

    /// <summary>Release active resources and drain an unfinished scene load.</summary>
    protected override void BeginClose()
    {
        try
        {
            // Keep the renderer subscribed until the final despawn frame has been consumed.
            logic?.Shutdown();
        }
        finally
        {
            if (logic != null && presentation != null)
                logic.frameProduced -= presentation.Apply;
            logic = null;
            logicWorld = null;
            previousInput = null;
            try
            {
                hero?.Destroy();
            }
            finally
            {
                hero = null;
                accumulated = 0;
                keyboardMoving = false;
                pointerPressed = false;
                if (presentation != null)
                    presentation.Dispose();
                else
                    CompleteClose();
            }
        }
    }

    /// <summary>Sample Unity input and advance fixed simulation steps.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected override void Advance(float deltaTime)
    {
        if (logic == null)
            return;

        try
        {
            if (focused != Application.isFocused)
            {
                focused = Application.isFocused;
                OnApplicationFocus(focused);
            }
            ReadPointer();
            accumulated += Math.Min(deltaTime, 0.25f);
            var step = logic.deltaTime.Double;
            while (accumulated >= step)
            {
                SynchronizeInput();
                ReadDirectionalInput();
                Step();
                accumulated -= step;
            }
            renderWorld.Update(deltaTime, (float)(accumulated / step));
        }
        catch (Exception error)
        {
            Fail(error);
        }
    }

    /// <summary>Initialize simulation from pure navigation data supplied by scene loading.</summary>
    /// <param name="map">Baked navigation data without Unity objects.</param>
    private void InstallLogic(GridMap map)
    {
        if (isClosing || isClosed)
            return;
        var spawn = F64Vector3D.FromRaw(ToFixed(setting.spawnX).Raw, 0, ToFixed(setting.spawnZ).Raw);
        logic = new HomeLogicWorld(map, setting.fightId, setting.actorId,
            setting.campId, spawn, ToFixed(hero.GetBaseAttributes().Speed), f64.Ratio(1, setting.tickRate));
        logicWorld = logic;
        logic.frameProduced += presentation.Apply;
        logic.Startup();
        logic.actor.SetInput(null);
        previousInput = null;
    }

    /// <summary>Bind private input references after the presentation world has prepared them.</summary>
    /// <param name="control">Loaded directional control.</param>
    /// <param name="controller">Loaded camera controller.</param>
    /// <param name="view">Loaded local actor view.</param>
    private void BindControls(HomeJoystick control, HomeCamera controller, Transform view)
    {
        joystick = control;
        cameraController = controller;
        cameraView = controller.GetComponent<Camera>();
        actorView = view;
    }

    /// <summary>Forward presentation failures to the composition owner.</summary>
    /// <param name="error">Loading or rendering failure.</param>
    private void OnRenderFailed(Exception error)
    {
        Fail(error);
    }

    /// <summary>Release bridge references only after presentation has finished unloading.</summary>
    private void OnRenderClosed()
    {
        presentation.failed -= OnRenderFailed;
        presentation.closed -= OnRenderClosed;
        presentation = null;
        renderWorld = null;
        joystick = null;
        actorView = null;
        cameraController = null;
        cameraView = null;
        CompleteClose();
    }

    /// <summary>Discard gestures and navigation belonging to a replaced input.</summary>
    private void SynchronizeInput()
    {
        if (!ReferenceEquals(previousInput, logic.actor.input))
        {
            previousInput = logic.actor.input;
            pointerPressed = false;
            pointerTravel = 0f;
            keyboardMoving = false;
            joystick.Cancel();
        }
    }

    /// <summary>Advance navigation and submit only its accepted fixed-point displacement.</summary>
    private void Step()
    {
        logic.Update(logic.deltaTime);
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
        if (logic.actor.input is not AIMaster)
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
        logic.SetMoveDirection(F64Vector3D.FromRaw(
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
            var plane = new Plane(Vector3.up, new Vector3(0f, logic.position.Y.Float, 0f));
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

