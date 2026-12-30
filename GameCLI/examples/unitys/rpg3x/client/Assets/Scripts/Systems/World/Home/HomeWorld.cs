using System;
using System.Linq;
using System.Collections.Generic;
using Oathx.Core;
using Oathx.Widget;
using Oathx.Entity;
using System.Globalization;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;
using Oathx.Pathfinder;
using Oathx.Battle.Render;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Connects Unity resources and input to the logical Home world and its frame renderer.
/// </summary>
public sealed partial class HomeWorld : PlayWorld
{
    /// <summary>
    /// Configured Home defaults prepared before scene loading.
    /// </summary>
    private HomeWorldConfigure setting;

    /// <summary>Village hour at which daytime attendants return.</summary>
    public int dayStartHour => setting.dayStartHour;

    /// <summary>
    /// Presentation owner responsible for loading and unloading Unity resources.
    /// </summary>
    private HomeDisplayWorld presentation;

    /// <summary>Last pickup batch included in a checkpoint.</summary>
    private int savedPickupRevision;

    /// <summary>
    /// Runtime display of the actual accepted navigation route.
    /// </summary>
    private HomePathView pathView;

    /// <summary>Player-facing task hints independent of the navigation debug overlay.</summary>
    private HomeTaskGuide taskGuide;

    /// <summary>
    /// Reused fixed-point route transfer buffer.
    /// </summary>
    private readonly System.Collections.Generic.List<F64Vector3D> pathPoints =
        new System.Collections.Generic.List<F64Vector3D>();

    /// <summary>
    /// Last observed application focus.
    /// </summary>
    private bool focused = Application.isFocused;

    /// <summary>
    /// Pure logic owner for the loaded Home scene.
    /// </summary>
    private HomeVirtualWorld logic => (HomeVirtualWorld)virtualWorld;

    /// <summary>Last event revision delivered to the main thread.</summary>
    private int presentedRevision;

    /// <summary>Elapsed presentation time since the last published fixed sample.</summary>
    private double sampleTime;

    /// <summary>
    /// Current directional pointer control.
    /// </summary>
    private UIJoystick joystick;

    /// <summary>Character and skill pages own input while displayed.</summary>
    private bool menuVisible;

    /// <summary>
    /// Last observed input owner, used to stop obsolete navigation.
    /// </summary>
    private IInput previousInput;

    /// <summary>
    /// Borrowed main hero owned by the application master entity.
    /// </summary>
    private HeroEntity hero;

    /// <summary>Unarmed and sword-and-shield appearances.</summary>
    private UnitAvatar[] weaponPreviews;

    /// <summary>Currently installed weapon preview.</summary>
    private int weaponIndex;

    /// <summary>Requested preview committed after its resources and old skill frame are ready.</summary>
    private int requestedWeaponIndex;

    /// <summary>Owned asynchronous appearance request.</summary>
    private Coroutine weaponLoading;

    /// <summary>Loaded appearance waiting for the next completed logic frame.</summary>
    private ActorShape loadedWeapon;

    /// <summary>
    /// Actor presentation transform.
    /// </summary>
    private Transform actorView;

    /// <summary>
    /// Home view controller.
    /// </summary>
    private HomeCamera cameraController;

    /// <summary>
    /// Projection used to interpret world clicks.
    /// </summary>
    private Camera cameraView;

    /// <summary>
    /// Fixed-timestep scheduling remainder.
    /// </summary>
    private double accumulated;

    /// <summary>
    /// Keyboard was commanding motion during the preceding frame.
    /// </summary>
    private bool keyboardMoving;

    /// <summary>
    /// Eligible world pointer press.
    /// </summary>
    private bool pointerPressed;

    /// <summary>Pointer shared by the floating control and its initial UI hit test.</summary>
    private PointerEventData pointer;

    /// <summary>Reuse the raycast buffer for presses and releases.</summary>
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();

    /// <summary>
    /// Initial pointer coordinate for distinguishing pan from click.
    /// </summary>
    private Vector2 pointerOrigin;

    /// <summary>
    /// Largest pointer displacement during the current gesture.
    /// </summary>
    private float pointerTravel;

    /// <summary>Last presented timeline and building revision.</summary>
    public int eventRevision
    {
        get
        {
            return presentedRevision;
        }
    }

    /// <summary>
    /// Prepare persistent actors before entering the loading state.
    /// </summary>
    protected override void PrepareActors()
    {
        setting = (HomeWorldConfigure)configure;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        hero = master.GetHero(master.mainHeroId);
    }

    /// <summary>
    /// Home enters interactive play immediately after loading dependencies complete.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected override bool OnReadyEnter()
    {
        if (isClosing || isClosed)
            return false;

        Run();

        return base.OnReadyEnter();
    }

    /// <summary>
    /// Enable manual control only after entering Fight.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected override bool OnFightEnter()
    {
        minerSample = logic.miner.Capture();
        lumberSample = logic.lumberjack.Capture();
        sampleHeight = logic.position.Y.Float;
        logic.actor.SetInput(new AIMaster(logic.actor));
        previousInput = logic.actor.input;
        logic.InstallTalents(logic.actor, hero.Capture().talents);

        RefreshDefenders();
        CaptureCheckpoint();
        cameraController.Follow(actorView);
        joystick.pressedChanged += OnJoystickPressedChanged;
        SyncChiefControls();

        return true;
    }

    /// <summary>
    /// Detach active controls while keeping loaded scene resources intact.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected override bool OnFightExit()
    {
        if (level != null)
            ReturnToVillage();

        battleThread?.Pause();
        if (joystick)
        {
            joystick.pressedChanged -= OnJoystickPressedChanged;
            joystick.Cancel();
        }
        if (cameraController)
        {
            cameraController.Follow(null);
            cameraController.floatingJoystick = false;
        }

        CloseProduction();
        presentation?.CloseFormation();
        logic?.StopMove();
        if (logic != null)
            logic.actor?.SetInput(null);
        previousInput = null;
        pointerPressed = false;
        keyboardMoving = false;
        pendingFacility = 0;
        accumulated = 0;
        sampleTime = 0;

        return true;
    }

    /// <summary>
    /// Load the presentation using the hero initialized during login.
    /// </summary>
    protected override void BeginLoad()
    {
        LoadPresentation();
    }

    /// <summary>
    /// Release active resources and drain an unfinished scene load.
    /// </summary>
    protected override void BeginClose()
    {
        CancelActions();
        foreach (var dish in dishes.Values)
        {
            if (dish)
                UnityEngine.Object.Destroy(dish.gameObject);
        }

        dishes.Clear();
        loadedWeapon?.Dispose();
        loadedWeapon = null;
        weaponLoading = null;

        try
        {
            // Keep the renderer subscribed until the final despawn frame has been consumed.
            logic?.Shutdown();
        }
        finally
        {
            battleThread?.Dispose();
            battleThread = null;
            stopInput = null;
            inputWorld = null;
            StopLogging();
            taskGuide?.Dispose();
            taskGuide = null;
            guideRequested = false;
            guideTarget = null;
            guidePath = null;
            pathView?.Dispose();
            pathView = null;
            pathPoints.Clear();
            virtualWorld = null;
            previousInput = null;

            hero = null;
            accumulated = 0;
            keyboardMoving = false;
            pointerPressed = false;
            if (presentation != null)
                presentation.Shutdown();
            else
                CompleteClose();
        }
    }

    /// <summary>
    /// Sample Unity input and advance fixed simulation steps.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected override void Advance(float deltaTime)
    {
        if (pendingParty != null && weaponLoading == null)
        {
            var party = pendingParty;
            pendingParty = null;
            if (presentation.formationTask != 0)
                Depart(room, party);
        }

        if (level != null)
        {
            AdvanceExpedition(deltaTime);
            return;
        }

        accumulated += deltaTime;
        sampleTime += deltaTime;
        var step = setting.deltaTime.Double;

        if (focused != Application.isFocused)
        {
            focused = Application.isFocused;
            OnApplicationFocus(focused);
        }

        var ui = UISystem.GetSingleton();
        bool visible = presentation.officeOpen || presentation.formationOpen || productionSite != 0
            || presentation.stock != null
            || (ui.TryGetWidget<UIHome>(out var hud) && hud.dialogueOpen)
            || ui.TryGetWidget<UICharacter>(out _);
        if (menuVisible != visible)
        {
            menuVisible = visible;
            presentation.SetMenuVisible(visible);
            joystick.Cancel();
            pointerPressed = false;
            if (keyboardMoving)
            {
                keyboardMoving = false;
                StopMove();
            }
        }

        var direction = Vector2.zero;
        if (!menuVisible && cameraController.floatingJoystick)
        {
            ReadSkillInput();
            ReadPointer();
            direction = ReadMoveAxis();
            if (direction != Vector2.zero)
                CancelTaskRoute();
        }

        if (battleThread.ready)
        {
            battleThread.Complete();
            ApplyProgress();
            ApplyEquipment();
            ApplyTalents();
            SyncNpcPosts();
            UpdateFacilityInteraction();
            UpdateProduction();
            UpdateArrival();
            UpdateNpcVisit();
            UpdateCivilian();
            UpdateCampfire();
            UpdateFarm();
            UpdateForage();
            UpdatePickupPrompt();
            UpdateFarmHarvest();
            UpdateTaskGuide();
            if (accumulated >= step)
            {
                SynchronizeInput();
                if (!menuVisible && cameraController.floatingJoystick)
                    ReadDirectionalInput(direction);

                int limit = activeTaskId != 0 || departure != null || loadedWeapon != null ? 1 : 4;
                int count = Math.Min(limit, (int)(accumulated / step));
                accumulated -= count * step;
                battleThread.Submit(count);
                if (setting.threadMode == BattleThreadMode.SingleThread)
                    battleThread.Complete();
            }
        }

        // The worker publishes this frame's submitted steps on the next render update.
        // Sample at the matching input boundary so the view never runs ahead of its poses.
        double renderTime = setting.threadMode == BattleThreadMode.MultiThread ? sampleTime - deltaTime : sampleTime;
        float interpolation = Mathf.Clamp01((float)(renderTime / step));

        displayWorld.Update(deltaTime, interpolation);
        bool resting = displayWorld.worldTime.phase == WorldDayPhase.Night;
        presentation.goldMine.Present(minerSample, interpolation, deltaTime, resting);
        if (presentation.lumberMill.Present(lumberSample, interpolation, deltaTime, resting))
        {
            var mill = TaskParameters.Worker("LumberMill").job;
            var worker = presentation.lumberMill.worker;
            if (!string.IsNullOrEmpty(mill.speech))
                presentation.ShowRecoverySpeech(-mill.facilityId, mill.speech, worker);
        }

        // Cache the approach for navigation, but show both guide visuals only on request.
        Vector3? marker = null;
        if (guideRequested && !menuVisible)
            marker = forageSlot >= 0 ? BushPoint(forageSlot) : guideTarget;

        taskGuide?.Draw(marker);

        if (marker.HasValue && actorView && (pathPoints.Count > 1 || guidePath != null))
        {
            pathView ??= new HomePathView(actorView.parent);
            pathView.Update(pathPoints.Count > 1 ? pathPoints : guidePath.points, actorView.position);
        }
        else
            pathView?.Hide();
    }

    /// <summary>Capture a running world before application persistence.</summary>
    /// <returns>Detached checkpoint, or null while loading.</returns>
    public HomeWorldCheckpoint CaptureWorld()
    {
        if (logic == null || logic.scheduler == null)
            return null;

        var snapshot = logic.CaptureWorld();
        snapshot.collectedLoot = presentation?.CapturePickups();

        return snapshot;
    }

    /// <summary>Read collected letters anywhere in the village.</summary>
    /// <returns>Whether the inbox opened.</returns>
    public bool OpenMail()
    {
        if (menuVisible || presentation.officeOpen || !presentation.inbox)
            return false;

        pendingFacility = 0;
        StopMove();
        presentation.OpenOffice();

        return true;
    }

    /// <summary>Use the entrance selected by the player.</summary>
    /// <param name="destination">Entrance selected on the map.</param>
    /// <returns>Whether the route or inbox was accepted.</returns>
    private bool VisitOffice(Vector3 destination)
    {
        if (menuVisible || presentation.officeOpen)
            return false;

        if (presentation.nearOffice)
            return OpenMail();

        return RequestMove(destination);
    }

    /// <summary>
    /// Submit a world destination through the current manual input.
    /// </summary>
    /// <param name="worldPosition">World point picked by the user.</param>
    /// <returns>Whether the request was queued for validation by the simulation.</returns>
    public bool RequestMove(Vector3 worldPosition)
    {
        return RequestMove(worldPosition, false);
    }

    private bool RequestMove(Vector3 worldPosition, bool fromTaskBar, float radius = 0f)
    {
        StopLogging();
        CancelTaskRoute();

        return QueueMove(worldPosition, radius, fromTaskBar);
    }

    /// <summary>Resolve an uncached facility approach on the simulation thread.</summary>
    private bool QueueMove(Vector3 worldPosition, float radius, bool fromTaskBar = false, bool keepClear = false)
    {
        if (state != PlayWorldState.Fight || isClosing || isClosed || previousInput is not AIMaster)
            return false;

        pendingFacility = 0;
        var target = F64Vector3D.FromRaw(ToFixed(worldPosition.x).Raw, 0, ToFixed(worldPosition.z).Raw);

        var side = keepClear ? ApproachSide() : F64Vector3D.Zero;
        CancelFarm();
        var commands = fromTaskBar && objective?.onNavigate != null
            ? BattleEffectConfiguration.Navigation(objective.onNavigate) : null;
        int request = ++moveRequest;
        var world = inputWorld;
        var runner = battleThread;
        runner.SendInput(() =>
        {
            if (!world.RequestMove(target, commands, ToFixed(radius), side, request))
                runner.Dispatch(() => RejectMove(request));
        });

        CancelActivity();

        return true;
    }

    /// <summary>
    /// Stop manual movement at the next fixed simulation tick.
    /// </summary>
    public void StopMove()
    {
        CancelFarm();
        moveRequest++;
        if (battleThread != null)
            battleThread.SendInput(stopInput);
    }

    /// <summary>Queue an original catalog slot, preserving slots for unlearned skills.</summary>
    /// <param name="slot">Zero-based keyboard slot; nine corresponds to key zero.</param>
    /// <returns>Whether a configured skill request was queued.</returns>
    public bool RequestSkillSlot(int slot)
    {
        if (weaponLoading != null || previousInput is not AIMaster)
            return false;

        var catalog = Config.Excel.characterConfig[hero.configurationId].SkillList;
        if (slot < 0 || slot >= 10 || slot >= catalog.Count)
        {
            ShowSkillFeedback(CommonText.Get(Config.Excel.SKILL_SHORTCUT_EMPTY));

            return false;
        }

        int skillId = catalog[slot];
        int rank = hero.TryGetSkill(skillId, out var learned) ? learned.level : 0;
        if (level != null)
            return level.RequestSkill(skillId, rank);

        var world = inputWorld;
        battleThread.SendInput(() => world.RequestManualSkill(skillId, rank));

        return true;
    }

    /// <summary>Synchronize learned skills and the current weapon's automatic combat repertoire.</summary>
    /// <param name="heroId">Persistent hero whose progression changed.</param>
    /// <returns>Whether this world's hero was refreshed.</returns>
    public bool RefreshSkills(int heroId)
    {
        if (logic == null || hero.heroId != heroId)
            return false;

        var learned = hero.GetSkills().ToDictionary(value => value.configurationId, value => value.level);

        foreach (var skill in logic.actor.GetSkills())
            skill.isEnabled = learned.ContainsKey(skill.skillId);

        foreach (var pair in learned)
        {
            if (logic.actor.TryGetSkill(pair.Key, out var existing) && existing.level == pair.Value)
                continue;

            var skill = logic.CreateSkill(pair.Key, pair.Value);
            if (existing != null)
                skill.remainingCooldown = existing.remainingCooldown;
            logic.actor.RemoveSkill(pair.Key);
            logic.actor.AddSkill(skill);
        }

        return true;
    }

    /// <summary>Submit village repairs at the next simulation boundary.</summary>
    /// <param name="buildingId">Destroyed building selected on the HUD.</param>
    /// <returns>Whether the running world accepted the input.</returns>
    private bool RequestBuildingRepair(int buildingId)
    {
        if (state != PlayWorldState.Fight || !presentation.CanRepairBuilding(buildingId))
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (master.GetResourceValue(fireRules.resource) < fireRules.repairWood)
            return ShowTaskFeedback($"修复需要 {fireRules.repairWood} 份木材，请到大门旁拾取。");

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            buildingId = buildingId,
            operation = TaskOperation.Repair
        });

        return true;
    }

    /// <summary>
    /// Begin presentation loading from the initialized out-of-battle hero.
    /// </summary>
    private void LoadPresentation()
    {
        weaponPreviews = HomeWeaponPreview.Create(hero);
        weaponIndex = 0;
        combatArmed = false;
        presentation = new HomeDisplayWorld(weaponPreviews[weaponIndex], InstallLogic, BindControls);
        presentation.repairRequested = RepairFacility;
        presentation.reviveRequested = InteractFacility;
        presentation.buildingRepairRequested = RequestBuildingRepair;
        displayWorld = presentation;

        presentation.failed += Fail;
        presentation.closed += OnRenderClosed;

        presentation.Startup(setting);
    }

    /// <summary>
    /// Bring saved positions on removed land back to the nearest edge of the Home grid.
    /// </summary>
    /// <param name="map">Current navigation surface.</param>
    /// <param name="checkpoint">Home positions retained from the previous visit.</param>
    private static void FitCheckpoint(GridMap map, HomeWorldCheckpoint checkpoint)
    {
        var min = map.GetCenter(0, 0);
        var max = map.GetCenter(map.width - 1, map.height - 1);

        (long, long) Fit(long x, long z)
        {
            if (map.TryWorldToCell(F64Vector3D.FromRaw(x, 0, z), out _, out _))
                return (x, z);

            return (Math.Clamp(x, min.RawX, max.RawX), Math.Clamp(z, min.RawZ, max.RawZ));
        }

        foreach (var enemy in checkpoint.monsters)
            (enemy.xRaw, enemy.zRaw) = Fit(enemy.xRaw, enemy.zRaw);

        foreach (var hero in checkpoint.recoveries)
            (hero.xRaw, hero.zRaw) = Fit(hero.xRaw, hero.zRaw);

        foreach (var item in checkpoint.groundLoot)
            (item.xRaw, item.zRaw) = Fit(item.xRaw, item.zRaw);
    }

    /// <summary>
    /// Initialize simulation from pure navigation data supplied by scene loading.
    /// </summary>
    /// <param name="map">Baked navigation data without Unity objects.</param>
    private void InstallLogic(GridMap map)
    {
        if (isClosing || isClosed)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (master.homeWorld != null)
            FitCheckpoint(map, master.homeWorld);

        var posts = Config.Excel.facilityConfig.Values.Where(value => value.NpcCharacterId > 0)
            .Select(value => (facilityId: value.ID, buildingId: value.BuildingId,
                point: new F64Vector3D(f64.FromFloat(value.X), f64.FromFloat(value.Y), f64.FromFloat(value.Z))))
            .ToArray();

        if (posts.Length > 1)
        {
            var center = posts.Aggregate(F64Vector3D.Zero, (sum, post) => sum + post.point) / f64.FromInt(posts.Length);
            posts = posts.OrderBy(post => f64.Atan2(post.point.X - center.X, post.point.Z - center.Z))
                .ThenBy(post => post.facilityId)
                .ToArray();
        }

        var roles = TaskParameters.Bindings();
        mealTaskId = roles["HeroMeals"];
        var meals = TaskParameters.Definition(mealTaskId);
        mealOffer = meals;

        var configuration = new HomeVirtualWorldConfigure
        {
            fightId = setting.fightId,
            products = TownProducts.current ?? TownProducts.Read(),
            portions = TownProducts.current.products.ToDictionary(pair => pair.Key, pair => master.GetResourceValue(pair.Value.bagId)),
            fireRules = CampfireRules.Load(),
            statistics = StatisticsPolicy.Read(),
            retryDuration = presentation.TryGetShape(setting.actorId, out var chief)
                ? ToFixed(chief.rebirthDuration) : f64.Zero,
            defenses = Config.Excel.taskConfig.Values.Where(task => task.Condition == "DefendVillage")
                .ToDictionary(task => task.ID, task =>
                {
                    var wave = TaskParameters.Read(task.ID);
                    return (wave.raidHealthPercent, wave.raidAttackPercent, wave.raidScalePercent, wave.raidBuildingId,
                        wave.raidCasualtyRecruitId, wave.raidGroupId, wave.raidRetry);
                }),
            threadMode = setting.threadMode,
            deltaTime = setting.deltaTime,
            actorId = setting.actorId,
            campId = setting.campId,
            canBlock = weaponPreviews[weaponIndex].canBlock,
            bodyRadius = ToFixed(Config.Excel.characterConfig[hero.configurationId].BodyRadius),
            detectionRadius = ToFixed(WorldEventConfiguration.GetAI(hero.configurationId).DetectionRadius),
            guard = WorldEventConfiguration.GetGuard(hero.configurationId),
            time = setting.CreateCalendar(),
            events = WorldEventConfiguration.BuildEvents(setting.fightId),
            spawnGroups = WorldEventConfiguration.BuildSpawnGroups(presentation.GetMonsterTemplate),
            chiefHeroId = master.mainHeroId,
            chiefSatietyMax = hero.satietyMax,
            checkpoint = master.homeWorld,
            buildings = presentation.buildings.ToArray(),
            repairObstacles = presentation.repairObstacles.Where(pair => !master.IsFacilityUnlocked(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value),
            springCenter = presentation.springCenter,
            springRadius = ToFixed(setting.springRadius),
            walkSpeed = ToFixed(setting.walkSpeed),
            springInterval = setting.tickRate,
            springHealPercent = setting.springHealPercent,
            springRetreatPercent = setting.springRetreatPercent,
            springResumePercent = setting.springResumePercent,
            reviveWeaknessPercent = setting.reviveWeaknessPercent,
            heroRevivePercent = setting.heroRevivePercent,
            heroSurgeryPercent = setting.heroSurgeryPercent,
            surgeryTicks = setting.heroSurgerySeconds * setting.tickRate,
            diningPost = posts.First(value => value.facilityId == meals.facilityId),
            diningRules = meals,
            salaryPost = F64Vector3D.FromFloat(presentation.mailboxDestination.x, 0f, presentation.mailboxDestination.z),
            mealTicks = meals.mealSeconds * setting.tickRate,
            mealRadius = ToFixed(meals.mealRadius),
            clinic = posts.First(value => Config.Excel.facilityConfig[value.facilityId].Function == "Heal"),
            timberPoints = presentation.lumberMill.timberPoints,
            millPoint = presentation.unloadingPoint,
            minePoint = presentation.goldMine.minePoint,
            forgePoint = presentation.goldMine.forgePoint,
            patrolPosts = posts,
            invasionBuildingId = presentation.springBuildingId,
            springLockedOnEntry = presentation.springLocked,
            map = map,
            spawn = F64Vector3D.FromRaw(ToFixed(setting.spawnX).Raw, 0, ToFixed(setting.spawnZ).Raw),
            speed = ToFixed(hero.GetPropertyValue(UnitProperty.Speed))
        };

        if (setting.travelSpeed > 0 && configuration.speed > f64.Zero)
            configuration.travelScale = ToFixed(setting.travelSpeed) / configuration.speed;

        foreach (var building in configuration.buildings)
        {
            var site = Config.Excel.facilityConfig.Values.FirstOrDefault(value => value.BuildingId == building.buildingId);
            if (building.buildingId != configuration.invasionBuildingId && site != null && !master.IsFacilityUnlocked(site.ID))
            {
                building.pendingFacilityId = site.ID;

                continue;
            }

            building.hp = master.GetOrCreateBuilding(building.buildingId, building.maxHp).hp;
            if (building.buildingId == configuration.invasionBuildingId && presentation.springLocked)
                building.hp = f64.Zero;
        }

        configuration.hitTimeline = presentation.hitTimeline;
        configuration.skillTimelines = presentation.skillPresentations.ToDictionary(
            authored => authored.animation,
            authored => new SkillTimeline(ToFixed(authored.duration), authored.events.Select(
                value => new SkillFrameEvent(ToFixed(value.time), value.kind, value.dataId, value.checkType))));

        configuration.properties = Enum.GetValues(typeof(UnitProperty)).Cast<UnitProperty>()
            .ToDictionary(value => (int)value, value => ToFixed(hero.GetPropertyValue(value)));
        configuration.buffs = BattleEffectConfiguration.BuildBuffs();
        PrepareSkills(configuration);

        virtualWorld = new HomeVirtualWorld();
        battleThread = new BattleThread(logic, setting.threadMode, presentation.Apply);
        battleThread.completed += OnSimulationCompleted;
        logic.skillRequested += (id, result) => battleThread.Dispatch(() => OnSkillRequested(id, result));
        inputWorld = logic;
        stopInput = logic.StopMove;
        logic.guardVisual += (source, target, skill) =>
            battleThread.Dispatch(() => presentation.ShowGuardAction(source, target, skill));
        logic.springHealed += id => battleThread.Dispatch(() => presentation.ShowSpringHealing(id));
        var medicine = TaskParameters.Definition(roles["ClinicSupply"]);
        logic.recoveryStarted += (id, surgery) => battleThread.Dispatch(() =>
            presentation.ShowRecoverySpeech(id, surgery ? medicine.caption : setting.heroSpringSpeech));
        logic.treatmentChanged += (id, active) => battleThread.Dispatch(() => presentation.SetSurgery(id, active));
        logic.Startup(configuration);
        logic.actor.skillEnded += (_, _) => battleThread.Dispatch(ReturnToUnarmed);
        logic.SetPlayerWeapon(GetWeaponCondition());
        logic.environmentStarted += (id, center) =>
            battleThread.Dispatch(() => presentation.PlayEnvironmentSkill(id, center));
        logic.environmentEnded += interrupted =>
            battleThread.Dispatch(() => presentation.EndEnvironmentSkill(interrupted));
        logic.itemSkillHit += (item, skill, duration, source, target) =>
            battleThread.Dispatch(() => OnItemSkillHit(item, skill, duration, source, target));
        logic.fireExtinguished += (facility, skill, duration) =>
            battleThread.Dispatch(() => OnFireExtinguished(facility, skill, duration));
        RefreshFireTask();
        RefreshSkills(hero.heroId);

        logic.actor.SetInput(null);
        previousInput = null;
    }

    /// <summary>Enable the joystick when Home owns the screen.</summary>
    internal bool ShowJoystick()
    {
        if (state != PlayWorldState.Fight)
            return false;

        presentation.ShowJoystick();

        return true;
    }

    /// <summary>
    /// Bind private input references after the presentation world has prepared them.
    /// </summary>
    /// <param name="control">Loaded directional control.</param>
    /// <param name="controller">Loaded camera controller.</param>
    /// <param name="view">Loaded local actor view.</param>
    private void BindControls(UIJoystick control, HomeCamera controller, Transform view)
    {
        joystick = control;
        joystick.gameObject.SetActive(false);
        cameraController = controller;
        cameraView = controller.GetComponent<Camera>();
        actorView = view;
    }

    /// <summary>
    /// Release bridge references only after presentation has finished unloading.
    /// </summary>
    private void OnRenderClosed()
    {
        presentation.failed -= Fail;
        presentation.closed -= OnRenderClosed;
        presentation = null;
        displayWorld = null;
        joystick = null;
        actorView = null;
        cameraController = null;
        cameraView = null;

        CompleteClose();
    }

    /// <summary>Hand primary drags to the camera while the chief is fallen.</summary>
    private void SyncChiefControls()
    {
        bool alive = logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        presentation.UpdateRepairOrigin(alive ? new Vector2(logic.position.X.Float, logic.position.Z.Float) : null);

        if (cameraController.floatingJoystick == alive)
            return;

        cameraController.floatingJoystick = alive;
        pointerPressed = false;
        keyboardMoving = false;
        joystick.Cancel();
        if (!alive)
        {
            CancelTaskRoute();
            pendingFacility = 0;
            logic.actor.input?.Reset();
        }
    }

    /// <summary>
    /// Discard gestures and navigation belonging to a replaced input.
    /// </summary>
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

    /// <summary>
    /// Stop obsolete routes even when a complete pointer gesture falls between fixed ticks.
    /// </summary>
    /// <param name="pressed">Whether the joystick acquired a pointer.</param>
    private void OnJoystickPressedChanged(bool pressed)
    {
        if (level != null)
        {
            if (!pressed)
                joystick.gameObject.SetActive(false);

            return;
        }

        if (pressed)
        {
            StopLogging();
            CancelTaskRoute();
        }
        else
        {
            keyboardMoving = false;
            joystick.gameObject.SetActive(false);
        }

        StopMove();
    }

    /// <summary>Stop the old skill and transfer appearance ownership at the next frame boundary.</summary>
    /// <param name="shape">Fully loaded replacement.</param>
    /// <returns>Whether this world accepts ownership.</returns>
    private bool OnWeaponLoaded(ActorShape shape)
    {
        if (isClosing || isClosed)
            return false;

        shape.transform.gameObject.SetActive(false);
        if (requestedWeaponIndex == 0)
            HomeWeaponPreview.CarryOnBack(shape);

        loadedWeapon = shape;

        return true;
    }

    /// <summary>Keep the previous appearance when preview loading fails.</summary>
    /// <param name="error">Resource loading error.</param>
    private void OnWeaponLoadFailed(Exception error)
    {
        weaponLoading = null;
        Debug.LogException(error);
    }

    /// <summary>Remember entry even when the chief was already holding a weapon.</summary>
    private bool combatArmed;

    /// <summary>Apply the current encounter's stance at a completed simulation boundary.</summary>
    private void RefreshCombatWeapon()
    {
        if (weaponLoading != null || departure != null
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return;

        if (logic.chiefInRange || presentation.formationOpen)
        {
            combatArmed = true;
            if (weaponIndex == 0 && logic.actor.currentSkillExecution == null)
                DrawCombatWeapon(objective?.counterWeapon ?? SkillCastCondition.Any);
        }
        else if (combatArmed)
        {
            combatArmed = false;
            if (objective?.counterWeapon == null || logic.actor.enemies.Any(enemy =>
                enemy.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero))
                LoadWeapon(0);
        }
    }

    /// <summary>Prefer the authored task form, otherwise use the hero's equipped loadout.</summary>
    private bool DrawCombatWeapon(SkillCastCondition weapon)
    {
        return (weapon == SkillCastCondition.Any || weapon == GetWeaponCondition(weaponPreviews[1]))
            && LoadWeapon(1);
    }

    /// <summary>Load appearance and skill timelines without changing movement input.</summary>
    private bool LoadWeapon(int index)
    {
        if (weaponIndex == index || weaponLoading != null)
            return false;

        requestedWeaponIndex = index;
        weaponLoading = presentation.LoadAppearance(weaponPreviews[index], OnWeaponLoaded, OnWeaponLoadFailed);
        return true;
    }

    /// <summary>Keep the combat form across skill endings and joystick interruptions.</summary>
    private void ReturnToUnarmed()
    {
        if (state == PlayWorldState.Fight && !logic.chiefInRange && objective?.counterWeapon == null)
            LoadWeapon(0);
    }

    /// <summary>Commit model, controller, timing and camera after old skill commands are consumed.</summary>
    private void OnWeaponFrame()
    {
        // A pending appearance starts in Idle and would replace the fallen model.
        if (logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
        {
            loadedWeapon.Dispose();
            loadedWeapon = null;
            weaponLoading = null;

            return;
        }

        if (logic.actor.isReacting || !logic.actor.attackWindowOpen)
            return;

        if (logic.actor.currentSkillExecution != null)
        {
            if (requestedWeaponIndex != 0)
                logic.actor.InterruptSkill();

            return;
        }

        presentation.ReplaceAppearance(loadedWeapon);
        logic.SetSkillTimelines(presentation.hitTimeline, presentation.skillPresentations.ToDictionary(
            authored => authored.animation,
            authored => new SkillTimeline(ToFixed(authored.duration), authored.events.Select(
                value => new SkillFrameEvent(ToFixed(value.time), value.kind, value.dataId, value.checkType)))));
        actorView = loadedWeapon.transform;
        cameraController.Follow(actorView, true);
        loadedWeapon = null;
        weaponLoading = null;
        weaponIndex = requestedWeaponIndex;
        logic.SetPlayerBlock(weaponPreviews[weaponIndex].canBlock);
        logic.SetPlayerWeapon(GetWeaponCondition());
        RefreshSkills(hero.heroId);
    }

    /// <summary>Translate number key edges once per rendered frame.</summary>
    private void ReadSkillInput()
    {
        if (!Application.isFocused || previousInput is not AIMaster)
            return;

        if (EventSystem.current && EventSystem.current.currentSelectedGameObject
            && EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>())
            return;

        for (int slot = 0; slot < 10; slot++)
        {
            var key = slot == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + slot;
            var keypad = slot == 9 ? KeyCode.Keypad0 : KeyCode.Keypad1 + slot;
            if (Input.GetKeyDown(key) || Input.GetKeyDown(keypad))
            {
                RequestSkillSlot(slot);
                break;
            }
        }
    }

    /// <summary>Show the logical outcome without changing skill ownership.</summary>
    /// <param name="skillId">Requested skill identity.</param>
    /// <param name="result">Authoritative simulation outcome.</param>
    private void OnSkillRequested(int skillId, SkillCastResult result)
    {
        if (result == SkillCastResult.Accepted && activity?.useItemId > 0
            && ItemUtility.TryGetSkill(activity.useItemId, out int itemSkill) && itemSkill == skillId)
            return;

        int textId = result switch
        {
            SkillCastResult.Accepted => Config.Excel.SKILL_CAST_ACCEPTED,
            SkillCastResult.NotLearned => Config.Excel.SKILL_CAST_NOT_LEARNED,
            SkillCastResult.CoolingDown => Config.Excel.SKILL_CAST_COOLDOWN,
            SkillCastResult.NoTarget => Config.Excel.SKILL_CAST_NO_TARGET,
            SkillCastResult.ConditionNotMet => Config.Excel.SKILL_CAST_CONDITION,
            _ => Config.Excel.SKILL_CAST_UNAVAILABLE
        };
        ShowSkillFeedback(CommonText.Get(textId,
            CommonText.GetLegacy(Config.Excel.skillConfig[skillId].Name)));
    }

    /// <summary>Display the latest shortcut outcome on the Home HUD.</summary>
    /// <param name="message">Localized feedback.</param>
    /// <returns>Whether the HUD received the feedback.</returns>
    private bool ShowSkillFeedback(string message)
    {
        return UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget)
            && widget.ShowSkillFeedback(message);
    }

    /// <summary>Sample steering on the render frame so manual input hides the route immediately.</summary>
    private Vector2 ReadMoveAxis()
    {
        if (joystick.pressed)
            return joystick.axis;

        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
            - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float z = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
            - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);

        return new Vector2(x, z);
    }

    /// <summary>Submit the sampled steering direction at the simulation input boundary.</summary>
    /// <param name="direction">Joystick or keyboard input in camera space.</param>
    private void ReadDirectionalInput(Vector2 direction)
    {
        if (logic.actor.input is not AIMaster)
            return;

        if (direction == Vector2.zero)
        {
            if (joystick.pressed)
                QueueDirection(F64Vector3D.Zero);
            else if (keyboardMoving)
                StopMove();
            keyboardMoving = false;

            return;
        }

        CancelFarm();
        keyboardMoving = true;
        StopLogging();
        pendingFacility = 0;
        CancelActivity();
        var forward = cameraView.transform.forward;
        forward.y = 0f;
        var right = cameraView.transform.right;
        right.y = 0f;
        var steeringDirection = (right.normalized * direction.x + forward.normalized * direction.y).normalized;
        QueueDirection(F64Vector3D.FromRaw(
            ToFixed(steeringDirection.x).Raw, 0, ToFixed(steeringDirection.z).Raw));
    }

    /// <summary>
    /// Reserve HUD controls using the current press position, even before EventSystem.Update.
    /// </summary>
    private bool HitInterface()
    {
        EventSystem.current.RaycastAll(pointer, pointerHits);

        return pointerHits.Count > 0 && pointerHits[0].module is UnityEngine.UI.GraphicRaycaster;
    }

    /// <summary>Keep a tap available for world interactions and hand two fingers to the camera.</summary>
    private void ReadPointer()
    {
        if (Input.touchCount > 1)
        {
            pointerPressed = false;
            joystick.Cancel();

            return;
        }

        if (Input.touchCount == 1)
        {
            var touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Canceled)
            {
                pointerPressed = false;
                joystick.Cancel();

                return;
            }

            HandlePointer(touch.fingerId, touch.position, touch.phase == TouchPhase.Began, touch.phase == TouchPhase.Ended);
        }
        else if (pointerPressed || Input.GetMouseButtonDown(0))
        {
            HandlePointer(-1, Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0));
        }
    }

    /// <summary>Anchor the shared joystick at an unobstructed press on the Home canvas.</summary>
    private void HandlePointer(int pointerId, Vector2 point, bool begin, bool end)
    {
        if (begin)
        {
            pointer = new PointerEventData(EventSystem.current) { pointerId = pointerId, position = point };
            pointerPressed = !HitInterface();
            if (!pointerPressed)
                return;

            pointerOrigin = point;
            pointerTravel = 0f;
            var ray = cameraView.ScreenPointToRay(point);
            bool free = level != null || (!presentation.TryPickResource(ray, out _)
                && !presentation.TryGetOfficeDestination(ray, out _) && !presentation.TryGetFacility(ray, out _));
            if (free && joystick.transform.parent.gameObject.activeInHierarchy)
            {
                joystick.gameObject.SetActive(true);
                joystick.transform.position = point;
                joystick.OnPointerDown(pointer);
            }
        }

        if (!pointerPressed || pointer.pointerId != pointerId)
            return;

        pointer.position = point;
        pointerTravel = Mathf.Max(pointerTravel, Vector2.Distance(pointerOrigin, point));
        if (!end)
        {
            if (joystick.pressed)
                joystick.OnDrag(pointer);

            return;
        }

        pointerPressed = false;
        joystick.OnPointerUp(pointer);
        if (pointerTravel < 8f && !HitInterface())
        {
            if (level != null)
            {
                CancelPicking();
                level.MoveTo(point);

                return;
            }

            var plane = new Plane(Vector3.up, new Vector3(0f, sampleHeight, 0f));
            var ray = cameraView.ScreenPointToRay(point);
            if (presentation.TryPickResource(ray, out var pickup))
                selectedPickup = pickup;
            else if (presentation.TryGetOfficeDestination(ray, out var destination))
                VisitOffice(destination);
            else if (presentation.TryGetFacility(ray, out var facilityId))
            {
                CancelTaskRoute();
                InteractFacility(facilityId);
            }
            else if (plane.Raycast(ray, out var distance))
            {
                pendingFacility = 0;
                var ground = ray.GetPoint(distance);
                if (!VisitPlot(ground))
                    RequestMove(ground);
            }
        }
    }

    /// <summary>
    /// Drop pending motion when application focus is lost.
    /// </summary>
    /// <param name="focused">Whether the application regained focus.</param>
    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            pointerPressed = false;
            if (joystick)
                joystick.Cancel();
            keyboardMoving = false;
            var world = inputWorld;
            battleThread.SendInput(() => world.actor.input?.Reset());
            StopMove();
        }
    }

    /// <summary>
    /// Quantize host coordinates once at the deterministic simulation boundary.
    /// </summary>
    /// <param name="value">Finite configuration or Unity coordinate.</param>
    /// <returns>Checked fixed-point value.</returns>
    private static f64 ToFixed(double value)
    {
        return ExpressionFixed.Parse(value.ToString("R", CultureInfo.InvariantCulture));
    }
}
