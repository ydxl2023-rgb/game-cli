using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using Oathx.Core;
using Oathx.Bundle.Assets;
using Oathx.Widget;
using Oathx.Pathfinder;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Owns scene loading, presentation readiness and asynchronous unloading.
/// </summary>
public sealed partial class HomeDisplayWorld : DisplayWorld
{
    /// <summary>Building table identity of the bound spring.</summary>
    public int springBuildingId
    { get; private set; }

    /// <summary>Keep the combat repair button hidden until the first construction is paid.</summary>
    public bool springLocked { get; private set; }

    /// <summary>Capture the spring ground position before starting the battle thread.</summary>
    public F64Vector3D springCenter
    {
        get
        {
            var point = sceneBindings.springCenter;

            return F64Vector3D.FromFloat(point.x, 0, point.z);
        }
    }

    /// <summary>Emit a short pulse only for an ally that actually gained health.</summary>
    public void ShowSpringHealing(int id)
    {
        if (TryGetView(id, out var view))
            sceneBindings.ShowSpringHealing(view.position);
    }

    /// <summary>Static building geometry detached from the loaded scene.</summary>
    public IReadOnlyList<WorldBuildingConfigure> buildings
    { get; private set; }

    /// <summary>World input for restoring a destroyed building independently of facility tasks.</summary>
    public Func<int, bool> buildingRepairRequested;

    /// <summary>One projected action per destroyed building, including restored checkpoints.</summary>
    private readonly Dictionary<int, Button> buildingRepairs = new Dictionary<int, Button>();

    /// <summary>Interaction points indexed independently of the construction effect template.</summary>
    private readonly Dictionary<int, Config.Facility> repairSites = Config.Excel.facilityConfig.Values
        .Where(site => site.BuildingId != 0).ToDictionary(site => site.BuildingId);

    /// <summary>Last completed simulation position, absent while the chief is dead.</summary>
    private Vector2? repairOrigin;

    /// <summary>Independent construction effects for simultaneous village repairs.</summary>
    private readonly Dictionary<int, GameObject> constructionEffects = new Dictionary<int, GameObject>();

    /// <summary>Unarmed hand-to-mouth animation shared by the party.</summary>
    internal AnimationClip eatingMotion;

    /// <summary>Base motion sets for recruits who carry their equipment on their back.</summary>
    internal readonly Dictionary<int, AnimatorOverrideController> unarmedControllers
        = new Dictionary<int, AnimatorOverrideController>();

    /// <summary>Preloaded monster appearances cloned when spawn commands arrive.</summary>
    private readonly Dictionary<int, ActorShape> monsterTemplates = new Dictionary<int, ActorShape>();

    /// <summary>Detached metadata for configured battle presentation.</summary>
    public Oathx.Battle.Render.BattlePresentationCatalog battlePresentation
    { get; private set; }

    /// <summary>
    /// Detached appearance supplied by the entity owner.
    /// </summary>
    private readonly UnitAvatar avatar;

    /// <summary>
    /// Actor whose initial presentation is required.
    /// </summary>
    private int actorId;

    /// <summary>Last opponent in a confirmed hit involving the leader.</summary>
    private int opponentId;

    /// <summary>Presentation time of the most recent exchange.</summary>
    private float lastHit;

    /// <summary>Keep the combat controls during short gaps between attacks.</summary>
    public int recentOpponent => Time.time - lastHit < 4f ? opponentId : 0;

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
    /// Runtime walkable grid presentation.
    /// </summary>
    private HomeGridView gridView;

    /// <summary>
    /// Scene-owned navigation display settings.
    /// </summary>
    private HomeSceneBindings sceneBindings;

    /// <summary>Worker and cargo visuals owned by the loaded scene.</summary>
    public HomeMineView goldMine => sceneBindings.goldMine;

    /// <summary>
    /// Whether the scene requests navigation debug rendering.
    /// </summary>
    public bool showNavigation
    {
        get
        {
            return sceneBindings && sceneBindings.navigationVisible;
        }
    }


    /// <summary>Scene lighting driven only by received world time.</summary>
    private HomeDaylight daylight;

    /// <summary>Seasonal precipitation and snow cover for this scene.</summary>
    private HomeWeather weather;

    /// <summary>
    /// Owned controls root.
    /// </summary>
    private GameObject joystickRoot;

    /// <summary>Interactive pad on the separate joystick canvas.</summary>
    private RectTransform joystickPad;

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

    /// <summary>Detached window events for the equipped player model.</summary>
    public SkillTimeline hitTimeline
    { get; private set; }

    /// <summary>Authored timing detached from the loaded presentation resources.</summary>
    public IReadOnlyList<SkillPresentationDefinition> skillPresentations
    { get; private set; }

    /// <summary>
    /// Bind scene composition callbacks without acquiring resources.
    /// </summary>
    /// <param name="appearance">Resolved persistent hero appearance.</param>
    /// <param name="install">Simulation installation callback.</param>
    /// <param name="bind">Input binding callback.</param>
    public HomeDisplayWorld(UnitAvatar appearance, Action<GridMap> install,
        Action<UIJoystick, HomeCamera, Transform> bind)
    {
        avatar = appearance;
        installLogic = install;
        bindControls = bind;
    }

    /// <summary>
    /// Load the scene specified by the supplied Home configuration.
    /// </summary>
    protected override void OnStartup()
    {
        var setting = (HomeWorldConfigure)configure;
        actorId = setting.actorId;
        scenePath = setting.scenePath;

        XCoroutine.Run(LoadScene());
    }

    /// <summary>
    /// Unload Home resources after the base world has released its shapes.
    /// </summary>
    protected override void OnShutdown()
    {
        if (stock != null)
            HideRecipes();

        foreach (var speech in speeches)
        {
            if (speech.panel)
                UnityEngine.Object.Destroy(speech.panel.gameObject);
        }

        speeches.Clear();
        if (speechPanel)
        {
            UnityEngine.Object.Destroy(speechPanel.texture);
            UnityEngine.Object.Destroy(speechPanel);
        }

        guardFlashes.Clear();
        UnityEngine.Object.Destroy(guardMesh);
        UnityEngine.Object.Destroy(guardMaterial);
        installLogic = null;
        bindControls = null;
        ShapePool.GetSingleton().Clear();
        foreach (var template in monsterTemplates.Values)
            template.Dispose();

        monsterTemplates.Clear();
        unarmedControllers.Clear();
        foreach (var shopper in shoppers.Values)
            shopper.Dispose();

        shoppers.Clear();
        foreach (var visitor in buyers.Values)
            visitor.Dispose();

        buyers.Clear();
        foreach (var npc in facilityNpcs.Values)
            npc.Dispose();

        facilityNpcs.Clear();
        occupiedClinic = 0;
        clinics.Clear();
        clinicExits.Clear();
        stationRoutes.Clear();
        hireFlight = null;
        hireRider = null;
        taskTemplates.Clear();
        ClearActionEffect();
        flight = null;
        patientGrid = null;
        ShowRescue(0, false, false);
        foreach (var patient in patients.Values)
            patient.Dispose();

        patients.Clear();
        patientNames.Clear();
        foreach (var arrival in npcArrivals)
            EffectPool.GetSingleton().Release(arrival.gameObject);

        npcArrivals.Clear();
        foreach (var name in npcNames.Values)
            name.Dispose();

        npcNames.Clear();
        ClearFireEffects();
        EffectPool.GetSingleton().Clear();
        facilityBounds.Clear();
        foreach (var repair in facilityRepairs.Values)
            repair.Dispose();

        facilityRepairs.Clear();
        buildingRepairRequested = null;
        foreach (var button in buildingRepairs.Values)
        {
            if (button)
                UnityEngine.Object.Destroy(button.gameObject);
        }

        buildingRepairs.Clear();
        foreach (var effect in constructionEffects.Values)
            UnityEngine.Object.Destroy(effect);

        constructionEffects.Clear();
        CloseOffice();
        ReleasePickups();

        if (npcEntrance)
            UnityEngine.Object.Destroy(npcEntrance.gameObject);

        reviveRequested = null;
        if (reviveButton)
            UnityEngine.Object.Destroy(reviveButton.gameObject);

        repairRequested = null;
        if (repairWidget)
            UnityEngine.Object.Destroy(repairWidget);

        repairWidget = null;
        lumberMill?.ground.Dispose();
        gridView?.Dispose();
        gridView = null;
        weather?.Dispose();
        weather = null;
        daylight?.Dispose();
        daylight = null;

        if (root)
            UnityEngine.Object.Destroy(root);

        if (joystickRoot)
            UnityEngine.Object.Destroy(joystickRoot);

        XCoroutine.Run(CloseScene());
    }

    /// <summary>
    /// Advance actor presentation and the surrounding navigation patch.
    /// </summary>
    /// <param name="deltaTime">Display frame duration.</param>
    /// <param name="interpolation">Simulation remainder fraction.</param>
    public override void Update(float deltaTime, float interpolation)
    {
        base.Update(deltaTime, interpolation);
        UpdateBuildingRepairs();
        DrawNpcPrompt();
        UpdateRevivalButton();

        if (state == DisplayWorldState.Running || state == DisplayWorldState.Ready)
        {
            UpdateNpcNames();
            UpdatePatientCaption();
            UpdateRecoverySpeech();
        }

        if (state == DisplayWorldState.Running)
        {
            UpdateBucket();
            UpdateGuardFlashes(deltaTime);
            daylight?.Update(deltaTime);
            weather?.Update(deltaTime, worldTime);
            UpdateFacilityRepairs(deltaTime);
            UpdateFireEffects(deltaTime);
            UpdateNpcArrivals(deltaTime);

            if (rescueSite != 0 && patients[rescueSite].transform.gameObject.activeInHierarchy)
                patients[rescueSite].Update(deltaTime, interpolation);

            if (hireFlight != null && hireFlight.Update(deltaTime))
                hireFlight = null;

            if (flight != null && flight.Update(deltaTime))
                flight = null;

            if (buyer.transform.gameObject.activeInHierarchy)
                buyer.Update(deltaTime, interpolation);

            foreach (var shopper in shoppers.Values)
            {
                if (shopper.transform.gameObject.activeInHierarchy)
                    shopper.Update(deltaTime, interpolation);
            }

            foreach (var npc in facilityNpcs.Values)
            {
                if (npc.transform.gameObject.activeInHierarchy)
                    npc.Update(deltaTime, interpolation);
            }
        }

        if (state == DisplayWorldState.Running && TryGetView(actorId, out var view))
        {
            gridView?.Update(view.position, showNavigation);
            UpdatePickups(deltaTime, view.position);
        }
    }

    /// <summary>Show arrivals for newly spawned monsters after their complete pose is applied.</summary>
    /// <param name="frame">Ordered logical commands, including initial restoration.</param>
    public override void Apply(FightFrame frame)
    {
        base.Apply(frame);
        foreach (var command in frame.commands)
        {
            if (command.op == RenderOp.Hit && (command.actorId == actorId || command.sourceActorId == actorId))
            {
                opponentId = command.actorId == actorId ? command.sourceActorId : command.actorId;
                lastHit = Time.time;
            }

            if (command.op == RenderOp.Revive && TryGetView(command.actorId, out var heroView))
                PlayArrival(heroView.gameObject);

            if (command.op == RenderOp.Death && speeches.Count > 0)
                ClearRecoverySpeech(command.actorId);

            if (command.op == RenderOp.Death && Config.Excel.buildingConfig.ContainsKey(command.actorId))
            {
                buildingRepairs.TryAdd(command.actorId, null);
                RefreshBuildingState(command.actorId);
            }

            if (command.op == RenderOp.Health && command.health > f64.Zero
                && buildingRepairs.Remove(command.actorId, out var button))
            {
                RefreshBuildingState(command.actorId);
                if (button)
                    UnityEngine.Object.Destroy(button.gameObject);

                if (constructionEffects.Remove(command.actorId, out var effect))
                    UnityEngine.Object.Destroy(effect);
            }

            if (command.op == RenderOp.Spawn && command.actorId == joiningActor)
            {
                if (!string.IsNullOrEmpty(joiningSpeech))
                    ShowRecoverySpeech(joiningActor, CommonText.GetConfigured(joiningSpeech));

                joiningSpeech = null;
                joiningActor = 0;
                ShowRescue(0, true, true);

                continue;
            }

            if (frame.tick > 0 && command.op == RenderOp.Spawn
                && monsterTemplates.ContainsKey(TalentRules.Appearance(Math.Abs(command.actorType)))
                && TryGetView(command.actorId, out var view))
                PlayArrival(view.gameObject);
        }
    }

    /// <summary>Use the facility's construction settings, or the shared unlock effect for standalone sites.</summary>
    /// <param name="buildingId">Building being restored.</param>
    /// <returns>Facility providing the construction duration and tools.</returns>
    private static Config.Facility GetConstruction(int buildingId)
    {
        return Config.Excel.facilityConfig.Values
            .Where(value => !string.IsNullOrEmpty(value.RepairModel))
            .OrderByDescending(value => value.BuildingId == buildingId)
            .ThenBy(value => value.ID)
            .First();
    }

    /// <summary>Display the last committed simulation sample for a destroyed building.</summary>
    /// <param name="buildingId">Building being restored.</param>
    /// <param name="remaining">Seconds left.</param>
    /// <param name="fraction">Fraction of construction time remaining.</param>
    public void ShowBuildingRepair(int buildingId, float remaining, float fraction)
    {
        if (!buildingRepairs.TryGetValue(buildingId, out var button) || !button)
            return;

        if (!constructionEffects.ContainsKey(buildingId))
        {
            var building = buildings.First(value => value.buildingId == buildingId);
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(building.min.X.Float, building.min.Y.Float, building.min.Z.Float),
                new Vector3(building.max.X.Float, building.max.Y.Float, building.max.Z.Float));

            // An intact roof obscures tools placed at ground level.
            bounds.center += Vector3.up * (bounds.size.y * 0.35f);
            var repair = facilityRepairs[GetConstruction(buildingId).ID];
            var effect = repair.CreateConstruction(bounds, buildingId.ToString());
            constructionEffects.Add(buildingId, effect);
        }

        ShowRepairCountdown(button, remaining, fraction);
    }

    /// <summary>Refresh repair access even when a task pauses its prompt updates.</summary>
    /// <param name="origin">Living chief's ground position.</param>
    internal void UpdateRepairOrigin(Vector2? origin)
    {
        repairOrigin = origin;
        if (displayedAction == "RepairFacility" && repairTarget != 0 && !CanRepair(Config.Excel.facilityConfig[repairTarget]))
            repairWidget.SetActive(false);
    }

    /// <summary>Check the entrance shared with the task guide.</summary>
    /// <param name="site">Facility being repaired.</param>
    /// <returns>Whether the living chief is within interaction range.</returns>
    internal bool CanRepair(Config.Facility site)
    {
        return repairOrigin.HasValue && (repairOrigin.Value - new Vector2(site.X, site.Z)).sqrMagnitude <= site.Radius * site.Radius;
    }

    /// <summary>Resolve the actual entrance or the campfire's own interaction circle.</summary>
    /// <param name="id">Damaged building.</param>
    /// <returns>Whether its repair button is in reach.</returns>
    internal bool CanRepairBuilding(int id)
    {
        if (id != hearthRules.buildingId)
            return repairSites.TryGetValue(id, out var site) && CanRepair(site);

        var fire = new Vector2(hearthRules.x, hearthRules.z);

        return repairOrigin.HasValue && (repairOrigin.Value - fire).sqrMagnitude <= hearthRules.radius * hearthRules.radius;
    }

    /// <summary>Keep repair actions attached to their buildings while the camera moves.</summary>
    private void UpdateBuildingRepairs()
    {
        if (buildingRepairs.Count == 0 || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
            return;

        foreach (var building in buildings)
        {
            int id = building.buildingId;
            if (!buildingRepairs.TryGetValue(id, out var button))
                continue;

            if (springLocked && id == springBuildingId)
                continue;

            if (!button)
            {
                var template = repairWidgetTemplate.transform.Find("RoundRepair").GetComponent<Button>();
                button = UnityEngine.Object.Instantiate(template, hud.transform, false);
                button.name = "BuildingRepair_" + id;
                var label = ActionLabel(button);
                label.text = $"修复 · 木材 {hearthRules.repairWood}";
                label.font = hud.GetComponentInChildren<Text>(true).font;
                button.transform.SetAsFirstSibling();

                button.onClick.AddListener(() => buildingRepairRequested(id));

                buildingRepairs[id] = button;
            }

            if (!CanRepairBuilding(id))
            {
                button.gameObject.SetActive(false);

                continue;
            }

            var anchor = new Vector3(building.position.X.Float, building.max.Y.Float + 1f, building.position.Z.Float);
            var screen = npcCamera.WorldToScreenPoint(anchor);
            PositionFacilityButton(hud, button, screen, repairOffsetY);
        }
    }

    /// <summary>Apply the authored vertical offset after projecting into the parent canvas.</summary>
    /// <param name="hud">Foreground controls with input priority.</param>
    /// <param name="button">Action above the building.</param>
    /// <param name="screen">Projected building anchor in screen pixels.</param>
    /// <param name="offsetY">Additional height in canvas units.</param>
    private void PositionFacilityButton(UIHome hud, Button button, Vector3 screen, float offsetY)
    {
        var rect = (RectTransform)button.transform;
        var parent = (RectTransform)rect.parent;
        var canvas = parent.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, camera, out var point);
        rect.localPosition = new Vector3(point.x, point.y + offsetY, 0f);

        bool visible = state == DisplayWorldState.Running && !formationOpen
            && screen.z > 0f && npcCamera.pixelRect.Contains(screen) && hud.CanShowMarker(rect, joystickPad);

        button.gameObject.SetActive(visible);
    }

    /// <summary>Load a replacement appearance under the existing world owner.</summary>
    /// <param name="appearance">Detached preview appearance.</param>
    /// <param name="complete">Transfer the loaded shape to the frame-boundary callback.</param>
    /// <param name="failed">Report a load failure without closing the existing world.</param>
    /// <returns>The current load operation.</returns>
    public Coroutine LoadAppearance(UnitAvatar appearance, Func<ActorShape, bool> complete, Action<Exception> failed)
    {
        return ActorShapeFactory.LoadAsync(appearance, root.transform, complete, failed);
    }

    /// <summary>Install the loaded weapon and its authored animation metadata together.</summary>
    /// <param name="shape">Loaded replacement shape.</param>
    public void ReplaceAppearance(ActorShape shape)
    {
        ReplaceShape(actorId, shape);
        shape.controlled = true;
        hitTimeline = shape.hitTimeline;
        skillPresentations = shape.skillPresentations;
        battlePresentation = shape.battlePresentation;
    }

    /// <summary>Read a prepared character template for detached logic configuration.</summary>
    /// <param name="characterId">Original character identity.</param>
    /// <returns>World-owned presentation template.</returns>
    public ActorShape GetMonsterTemplate(int characterId)
    {
        return monsterTemplates[TalentRules.Appearance(characterId)];
    }

    /// <summary>
    /// Install authored presentation assets and initialize logic with detached navigation data.
    /// </summary>
    /// <param name="navigation">Authored baked grid asset.</param>
    /// <param name="controls">Authored directional control template.</param>
    /// <param name="parent">Scene-owned presentation parent.</param>
    /// <param name="camera">Loaded Home camera controller.</param>
    /// <param name="bindings">Scene navigation display settings.</param>
    internal void InstallSceneResources(GridMapAsset navigation, GameObject controls,
        Transform parent, HomeCamera camera, HomeSceneBindings bindings)
    {
        if (!navigation || !controls)
            throw new InvalidOperationException("Home presentation assets are missing.");

        sceneBindings = bindings;
        sceneBindings.SetStreetLights(false);
        camera.GetComponent<Camera>().GetUniversalAdditionalCameraData().requiresColorTexture = true;

        root = new GameObject("HomeActors");
        root.transform.SetParent(parent, false);
        joystickRoot = UnityEngine.Object.Instantiate(controls, parent);
        joystickRoot.SetActive(false);
        joystickRoot.GetComponent<GraphicRaycaster>().enabled = false;

        var joystick = joystickRoot.GetComponentInChildren<UIJoystick>(true);
        if (!joystick)
            throw new InvalidOperationException("Home joystick binding is missing.");

        joystickPad = (RectTransform)joystick.transform;
        ActorShapeFactory.LoadAsync(avatar, root.transform, shape =>
        {
            if (state != DisplayWorldState.Loading)
                return false;

            HomeWeaponPreview.CarryOnBack(shape);
            AddShape(actorId, shape);
            shape.controlled = true;
            hitTimeline = shape.hitTimeline;
            battlePresentation = shape.battlePresentation;
            InstallBattlePresentation(shape.battlePresentation, shape.battleResources);
            skillPresentations = shape.skillPresentations;
            XCoroutine.Run(ReportPreparationErrors(PrepareMonsters(navigation, joystick, camera, shape)));

            return true;
        }, Fail);
    }

    /// <summary>Show the scene controls after the login handoff.</summary>
    internal void ShowJoystick()
    {
        joystickRoot.SetActive(true);
    }

    /// <summary>Suppress the scene overlay while the roster or skill book owns input.</summary>
    internal void SetMenuVisible(bool visible)
    {
        joystickRoot.SetActive(!visible);
    }

    /// <summary>Cancel any pending reveal before reassigning the model to another actor.</summary>
    protected override void ReleaseShape(ActorShape shape)
    {
        CancelArrival(shape.transform.gameObject);
        base.ReleaseShape(shape);
    }

    /// <summary>Prevent a delayed reveal after an actor leaves or its workplace falls.</summary>
    private void CancelArrival(GameObject target)
    {
        for (int index = npcArrivals.Count - 1; index >= 0; index--)
        {
            var arrival = npcArrivals[index];
            if (arrival.IsWaitingFor(target))
            {
                EffectPool.GetSingleton().Release(arrival.gameObject);
                npcArrivals.RemoveAt(index);
            }
        }
    }

    /// <summary>Create a view only after its logical spawn command has arrived.</summary>
    /// <param name="actorType">Original character identity.</param>
    /// <returns>Owned presentation clone.</returns>
    protected override ActorShape CreateShape(int actorType)
    {
        return ShapePool.GetSingleton().Rent(GetMonsterTemplate(Math.Abs(actorType)), root.transform);
    }

    /// <summary>Display time delivered by the logical frame stream.</summary>
    /// <param name="value">Authoritative calendar sample.</param>
    protected override void OnWorldTimeChanged(WorldTime value)
    {
        daylight?.SetTime(value);
        weather?.SetTime(value);
        bool visible = value.phase != WorldDayPhase.Night;
        if (daytimeNpcs.activeSelf != visible)
        {
            RefreshWindowLights();
            sceneBindings.SetStreetLights(!visible);
            daytimeNpcs.SetActive(visible);
        }

        if (UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var widget))
            widget.ShowWorldTime(value);
    }

    /// <summary>Forward preparation errors to the existing world failure lifecycle.</summary>
    /// <param name="preparation">Owned preparation sequence.</param>
    /// <returns>Sequence with explicit failure reporting.</returns>
    private IEnumerator ReportPreparationErrors(IEnumerator preparation)
    {
        while (true)
        {
            object pending;
            try
            {
                if (!preparation.MoveNext())
                    yield break;

                pending = preparation.Current;
            }
            catch (Exception error)
            {
                Fail(error);
                yield break;
            }

            yield return pending;
        }
    }

    /// <summary>Bind configured scene buildings without cloning or repositioning them.</summary>
    private void PrepareBuildings()
    {
        var result = new List<WorldBuildingConfigure>();
        var scene = SceneManager.GetSceneByPath(scenePath);
        foreach (var row in Config.Excel.buildingConfig.Values.Where(value => value.WorldId == configure.fightId))
        {
            var parts = row.ScenePath.Split(new[] { '/' }, 2);
            var sceneRoot = scene.GetRootGameObjects().Single(value => value.name == parts[0]).transform;
            var target = parts.Length == 1 ? sceneRoot : sceneRoot.Find(parts[1]);
            if (target == sceneBindings.springBuilding)
                springBuildingId = row.ID;

            var renderers = target.GetComponentsInChildren<MeshRenderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            result.Add(new WorldBuildingConfigure
            {
                buildingId = row.ID,
                repairDuration = f64.FromFloat(GetConstruction(row.ID).RepairDuration),
                campId = row.CampId,
                position = new F64Vector3D(f64.FromFloat(bounds.center.x),
                    f64.FromFloat(bounds.min.y), f64.FromFloat(bounds.center.z)),
                min = new F64Vector3D(f64.FromFloat(bounds.min.x),
                    f64.FromFloat(bounds.min.y), f64.FromFloat(bounds.min.z)),
                max = new F64Vector3D(f64.FromFloat(bounds.max.x),
                    f64.FromFloat(bounds.max.y), f64.FromFloat(bounds.max.z)),
                maxHp = f64.FromFloat(row.MaxHp),
                defense = f64.FromFloat(row.Defense)
            });
            AddShape(row.ID, new BuildingShape(target.gameObject, bounds));
        }

        buildings = result;
    }

    /// <summary>Preload every configured monster before starting the logical timeline.</summary>
    /// <param name="navigation">Authored navigation asset.</param>
    /// <param name="joystick">Loaded manual input.</param>
    /// <param name="camera">Scene camera.</param>
    /// <param name="hero">Loaded player shape.</param>
    /// <returns>Resource preparation sequence.</returns>
    private IEnumerator PrepareMonsters(GridMapAsset navigation, UIJoystick joystick,
        HomeCamera camera, ActorShape hero)
    {
        var recruits = TalentRules.Contracts.Values;
        foreach (int id in recruits.Select(task => task.appearanceId).Distinct())
        {
            var path = Config.Excel.characterConfig[id].OverrideController;
            yield return XRes.LoadAsync<AnimatorOverrideController>(path,
                asset => unarmedControllers[id] = (AnimatorOverrideController)asset);
        }

        eatingMotion = unarmedControllers.Values.Select(controller => controller["Drink"])
            .FirstOrDefault(clip => clip && clip.length > 0.5f);

        var characters = recruits.Select(task => task.appearanceId);
        foreach (int characterId in Config.Excel.worldSpawnConfig.Values
            .SelectMany(value => value.CharacterIds).Concat(characters).Distinct())
        {
            yield return ActorShapeFactory.LoadAsync(WorldEventConfiguration.BuildAvatar(characterId), root.transform,
                shape =>
                {
                    if (state != DisplayWorldState.Loading)
                        return false;

                    shape.transform.gameObject.SetActive(false);
                    // Shared prefabs can represent multiple character definitions.
                    shape.transform.GetComponent<Oathx.Avatar.XAvatarActor>().cid = characterId;
                    monsterTemplates.Add(characterId, shape);
                    ShapePool.GetSingleton().Warm(shape, root.transform);

                    return true;
                }, Fail);
            if (state != DisplayWorldState.Loading)
                yield break;
        }

        var forest = CampfireRules.Load().logging.sites;
        var map = navigation.CreateMap(forest.SelectMany(HomeGrove.Footprint));
        PrepareMailbox(map);
        gridView = new HomeGridView(map, root.transform);
        gridView.Update(hero.transform.position, showNavigation);
        PrepareBuildings();
        yield return PrepareFacilities(camera.GetComponent<Camera>(), map);
        if (state != DisplayWorldState.Loading)
            yield break;

        yield return PreparePatients(map);
        if (state != DisplayWorldState.Loading)
            yield break;

        installLogic(map);
        bindControls(joystick, camera, hero.transform);
        installLogic = null;
        bindControls = null;
        SetState(DisplayWorldState.Ready);
    }

    /// <summary>
    /// Acquire the scene and complete presentation installation.
    /// </summary>
    /// <returns>The owned asynchronous loading sequence.</returns>
    private IEnumerator LoadScene()
    {
        yield return null;
        if (state != DisplayWorldState.Loading)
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
        if (state != DisplayWorldState.Loading)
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
            Light sun = null;
            foreach (var item in scene.GetRootGameObjects())
            {
                foreach (var light in item.GetComponentsInChildren<Light>())
                {
                    if (light.type == LightType.Directional && light.enabled
                        && (!sun || light.intensity > sun.intensity))
                        sun = light;
                }
            }

            if (!sun)
                throw new InvalidOperationException("Home directional light is missing.");

            daylight = new HomeDaylight(sun, (HomeWorldConfigure)configure);
            controller.ResetView();
            weather = new HomeWeather(controller.transform, ((HomeWorldConfigure)configure).weather);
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

        CompleteClose();
    }

}
