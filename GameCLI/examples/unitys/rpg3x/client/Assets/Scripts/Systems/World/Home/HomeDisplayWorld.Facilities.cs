using System;
using System.Collections;
using Oathx.Pathfinder;
using Oathx.Bundle.Assets;
using Oathx.Widget;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Render;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns configured facility NPC appearances independently from attackable building actors.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Preloaded NPCs indexed by facility identity.</summary>
    private readonly Dictionary<int, ActorShape> facilityNpcs = new Dictionary<int, ActorShape>();

    /// <summary>Captions following the configured facility NPCs.</summary>
    private readonly Dictionary<int, NpcNameView> npcNames = new Dictionary<int, NpcNameView>();

    /// <summary>One-shot NPC and monster arrival effects currently playing.</summary>
    private readonly List<NpcArrivalView> npcArrivals = new List<NpcArrivalView>();

    /// <summary>Shared arrival effect loaded with the world.</summary>
    private GameObject npcArrivalTemplate;

    /// <summary>Shared noninteractive name prefab.</summary>
    private GameObject npcNameTemplate;

    /// <summary>Home camera projecting NPC captions.</summary>
    private Camera npcCamera;

    /// <summary>Scene building bounds used by pointer interaction.</summary>
    private readonly Dictionary<int, Bounds> facilityBounds = new Dictionary<int, Bounds>();

    /// <summary>Construction views sharing the existing building renderers.</summary>
    private readonly Dictionary<int, FacilityRepairView> facilityRepairs = new Dictionary<int, FacilityRepairView>();

    /// <summary>Preloaded reusable repair-button prefab.</summary>
    private GameObject repairWidgetTemplate;

    /// <summary>World-owned overlay instance parented under the Home HUD.</summary>
    private GameObject repairWidget;

    /// <summary>Projected building action.</summary>
    private Button repairButton;

    /// <summary>Label showing the configured building and resource costs.</summary>
    private Text repairLabel;

    /// <summary>Facility currently represented by the button.</summary>
    private int repairTarget;

    /// <summary>Work site whose moving worker replaces a stationary vendor.</summary>
    private Config.Facility mineFacility;

    /// <summary>World input boundary for clicking the repair button.</summary>
    public Func<int, bool> repairRequested;

    /// <summary>Show NPCs only after the server has committed their facility unlock.</summary>
    /// <param name="animate">Play construction for newly committed repairs.</param>
    public void RefreshFacilities(bool animate = true)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        gridView.SetDebris(repairObstacles.Where(pair => !master.IsFacilityUnlocked(pair.Key))
            .SelectMany(pair => pair.Value));

        foreach (var pair in facilityNpcs)
        {
            bool unlocked = master.IsFacilityUnlocked(pair.Key);
            if (unlocked && facilityRepairs.TryGetValue(pair.Key, out var repair))
            {
                if (!repair.isComplete && !repair.isRepairing)
                {
                    if (animate)
                    {
                        repair.Begin();
                        repair.SetPaused(state != DisplayWorldState.Running);
                    }
                    else
                    {
                        repair.Complete();
                    }
                }

                unlocked = repair.isComplete;
            }

            var npc = pair.Value.transform.gameObject;
            if (unlocked && npcArrivals.Any(arrival => arrival.IsWaitingFor(npc)))
                unlocked = false;

            npc.SetActive(unlocked);
        }
    }

    /// <summary>Resume NPC animation with the presentation clock.</summary>
    public override void Run()
    {
        base.Run();
        PauseFireEffects(false);
        daylight?.SetPaused(false);
        foreach (var arrival in npcArrivals)
            arrival.SetPaused(false);

        foreach (var repair in facilityRepairs.Values)
            repair.SetPaused(false);

        foreach (var npc in facilityNpcs.Values)
            npc.EnableAnimator(true);
        if (rescueSite != 0)
            patients[rescueSite].EnableAnimator(true);
    }

    /// <summary>Freeze NPC animators while preserving their scene instances.</summary>
    public override void Pause()
    {
        base.Pause();
        PauseFireEffects(true);
        daylight?.SetPaused(true);
        foreach (var arrival in npcArrivals)
            arrival.SetPaused(true);

        if (repairWidget)
            repairWidget.SetActive(false);
        foreach (var repair in facilityRepairs.Values)
            repair.SetPaused(true);

        foreach (var npc in facilityNpcs.Values)
            npc.EnableAnimator(false);
        if (rescueSite != 0)
            patients[rescueSite].EnableAnimator(false);
    }

    /// <summary>Resolve the nearest configured building or visible NPC under a pointer ray.</summary>
    /// <param name="ray">World-space pointer ray.</param>
    /// <param name="facilityId">Nearest facility identity.</param>
    /// <returns>Whether the ray intersects a configured interaction target.</returns>
    public bool TryGetFacility(Ray ray, out int facilityId)
    {
        facilityId = 0;
        float nearest = float.MaxValue;
        foreach (var pair in facilityBounds)
        {
            if (pair.Value.IntersectRay(ray, out var distance) && distance < nearest)
            {
                facilityId = pair.Key;
                nearest = distance;
            }

            if (!facilityNpcs.TryGetValue(pair.Key, out var shape))
                continue;

            var npc = shape.transform;
            var bounds = new Bounds(npc.position + Vector3.up, new Vector3(1.2f, 2f, 1.2f));
            if (npc.gameObject.activeSelf && bounds.IntersectRay(ray, out distance) && distance < nearest)
            {
                facilityId = pair.Key;
                nearest = distance;
            }
        }

        if (rescueSite != 0)
        {
            var patient = patients[rescueSite].transform;
            var area = new Bounds(patient.position + Vector3.up * 0.7f, new Vector3(1.6f, 1.8f, 1.6f));
            if (area.IntersectRay(ray, out var distance) && distance < nearest)
                facilityId = rescueSite;
        }

        return facilityId != 0;
    }

    /// <summary>Project the reusable action above a nearby building.</summary>
    /// <param name="facilityId">Nearby repair target, or zero to hide.</param>
    /// <param name="available">Whether a protocol request can be submitted.</param>
    /// <param name="camera">Current world camera.</param>
    /// <param name="caption">Optional task action replacing the repair label.</param>
    public void ShowRepairPrompt(int facilityId, bool available, Camera camera, string caption = null)
    {
        repairTarget = facilityId;
        if (facilityId == 0)
        {
            if (repairWidget)
                repairWidget.SetActive(false);
        }
        else if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            if (!repairWidget)
            {
                repairWidget = UnityEngine.Object.Instantiate(repairWidgetTemplate, hud.transform, false);
                repairWidget.name = "FacilityRepairWidget";
                repairButton = repairWidget.GetComponentInChildren<Button>(true);
                repairLabel = repairButton.GetComponentInChildren<Text>(true);
                repairLabel.font = hud.GetComponentInChildren<Text>(true).font;
                repairButton.onClick.AddListener(OnRepairClicked);
            }

            var facility = Config.Excel.facilityConfig[facilityId];
            var bounds = facilityBounds[facilityId];
            var screen = camera.WorldToScreenPoint(new Vector3(bounds.center.x,
                bounds.max.y + facility.RepairButtonHeight, bounds.center.z));
            repairWidget.SetActive(screen.z > 0f && state == DisplayWorldState.Running);
            var parent = (RectTransform)repairButton.transform.parent;
            var canvas = repairWidget.GetComponentInParent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screen, uiCamera, out var point);
            repairButton.transform.position = point;
            repairButton.interactable = available;
            repairLabel.text = caption ?? "修复" + CommonText.GetConfigured(facility.Name);
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            var task = master.tasks.GetCurrentTask();
            if (task != null && master.tasks.GetStatus(task.taskId) == TaskStatus.Active)
            {
                foreach (var cost in TaskParameters.Read(task.taskId).costs)
                    repairLabel.text += "\n" + CommonText.Get(cost.id) + " " + cost.number;
            }
        }
    }

    /// <summary>Preload NPCs before Home becomes interactive and bind their authored locations.</summary>
    /// <returns>World-owned preparation sequence.</returns>
    /// <param name="camera">Loaded Home view camera.</param>
    /// <param name="map">Static map excluding removable debris.</param>
    private IEnumerator PrepareFacilities(Camera camera, GridMap map)
    {
        npcCamera = camera;
        var namePath = Config.Excel.propConstById(Config.Excel.CONST_FACILITY_NPC_NAME_WIDGET).Value;
        yield return XRes.LoadAsync<GameObject>(namePath, value => npcNameTemplate = (GameObject)value);
        if (state != DisplayWorldState.Loading)
            yield break;

        var arrivalPath = Config.Excel.propConstById(Config.Excel.CONST_FACILITY_NPC_ARRIVAL_EFFECT).Value;
        yield return XRes.LoadAsync<GameObject>(arrivalPath, value => npcArrivalTemplate = (GameObject)value);
        EffectPool.GetSingleton().Warm(npcArrivalTemplate, 3);
        if (state != DisplayWorldState.Loading)
            yield break;

        var widgetPath = Config.Excel.propConstById(Config.Excel.CONST_FACILITY_REPAIR_WIDGET).Value;
        yield return XRes.LoadAsync<GameObject>(widgetPath, value => repairWidgetTemplate = (GameObject)value);
        if (state != DisplayWorldState.Loading)
            yield break;

        var scene = SceneManager.GetSceneByPath(scenePath);
        foreach (var facility in Config.Excel.facilityConfig.Values)
        {
            var parts = facility.ScenePath.Split(new[] { '/' }, 2);
            var sceneRoot = scene.GetRootGameObjects().Single(value => value.name == parts[0]).transform;
            var target = sceneRoot.Find(parts[1]);
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            facilityBounds.Add(facility.ID, bounds);
            if (!string.IsNullOrEmpty(facility.RepairModel))
            {
                UnityEngine.Object[] assets = null;
                yield return XRes.LoadMutliAsync(new[] { facility.RepairModel, facility.RepairEffect },
                    values => assets = values);
                if (state != DisplayWorldState.Loading)
                    yield break;

                if (!assets[0] || !assets[1])
                {
                    Fail(new InvalidOperationException("Missing facility repair resource: " + facility.ID));
                    yield break;
                }

                var remnants = facility.RepairHidePaths.Select(path =>
                {
                    var nodes = path.Split(new[] { '/' }, 2);
                    var owner = scene.GetRootGameObjects().Single(value => value.name == nodes[0]);

                    return owner.transform.Find(nodes[1]).gameObject;
                }).ToArray();

                if (remnants.Length > 0)
                    repairObstacles.Add(facility.ID, GetDebrisCells(map, remnants));

                facilityRepairs.Add(facility.ID, new FacilityRepairView(target,
                    (GameObject)assets[0], (GameObject)assets[1], root.transform, bounds,
                    facility.RepairDuration, remnants));
            }
            if (facility.NpcCharacterId == 0)
            {
                if (facility.Function == "GoldMine")
                    mineFacility = facility;

                continue;
            }

            var appearance = WorldEventConfiguration.BuildAvatar(facility.NpcCharacterId);
            appearance.attachments.Clear();
            appearance.overrideController = Config.Excel.characterConfig[facility.NpcCharacterId].OverrideController;
            appearance.armed = false;
            appearance.dissolve = null;
            yield return ActorShapeFactory.LoadAsync(appearance, root.transform, shape =>
            {
                if (state != DisplayWorldState.Loading)
                    return false;

                shape.transform.name = "FacilityNpc_" + facility.ID;
                shape.SetPosition(new Vector3(facility.X, facility.Y, facility.Z));
                shape.SetEulerAngles(new Vector3(0f, facility.Yaw, 0f));
                shape.transform.gameObject.SetActive(false);
                facilityNpcs.Add(facility.ID, shape);

                return true;
            }, Fail);
            if (state != DisplayWorldState.Loading)
                yield break;
        }

        yield return PrepareFireEffects();
        RefreshFacilities(false);
    }

    /// <summary>Temporary blockers owned by each repairable facility.</summary>
    public Dictionary<int, GridCell[]> repairObstacles { get; } = new Dictionary<int, GridCell[]>();

    /// <summary>Rasterize the damaged parts using the same bounds and origin as HomeGrid.</summary>
    private static GridCell[] GetDebrisCells(GridMap map, GameObject[] remnants)
    {
        var cells = new HashSet<GridCell>();

        foreach (var part in remnants)
        {
            var bounds = part.GetComponent<Renderer>().bounds;
            int left = Mathf.FloorToInt((bounds.min.x - map.origin.X.Float) / map.cellSize.Float);
            int right = Mathf.FloorToInt((bounds.max.x - map.origin.X.Float) / map.cellSize.Float);
            int bottom = Mathf.FloorToInt((bounds.min.z - map.origin.Z.Float) / map.cellSize.Float);
            int top = Mathf.FloorToInt((bounds.max.z - map.origin.Z.Float) / map.cellSize.Float);

            for (int z = bottom; z <= top; z++)
            {
                for (int x = left; x <= right; x++)
                {
                    if (map.IsWalkable(x, z))
                        cells.Add(new GridCell(x, z));
                }
            }
        }

        return cells.OrderBy(cell => cell.z).ThenBy(cell => cell.x).ToArray();
    }

    /// <summary>Forward the visible button's target to the world input boundary.</summary>
    private void OnRepairClicked()
    {
        repairRequested?.Invoke(repairTarget);
    }

    /// <summary>Finish construction before exposing its NPC.</summary>
    /// <param name="deltaTime">Running presentation duration.</param>
    private void UpdateFacilityRepairs(float deltaTime)
    {
        foreach (var pair in facilityRepairs)
        {
            if (pair.Value.isRepairing)
            {
                pair.Value.Update(deltaTime);
                if (pair.Value.isComplete)
                {
                    PlayArrival(facilityNpcs[pair.Key].transform.gameObject);
                }
            }
        }
    }

    /// <summary>Start the shared appearance burst at a prepared character.</summary>
    /// <param name="target">NPC or monster whose position has been applied.</param>
    private void PlayArrival(GameObject target)
    {
        var effect = EffectPool.GetSingleton().Rent(npcArrivalTemplate, root.transform);
        var arrival = effect.GetComponent<NpcArrivalView>();
        effect.SetActive(true);
        arrival.Begin(target);
        arrival.SetPaused(state != DisplayWorldState.Running);
        npcArrivals.Add(arrival);
    }

    /// <summary>Reveal NPCs and release finished arrival effects.</summary>
    /// <param name="deltaTime">Running presentation duration.</param>
    private void UpdateNpcArrivals(float deltaTime)
    {
        for (int index = npcArrivals.Count - 1; index >= 0; index--)
        {
            var arrival = npcArrivals[index];
            if (!arrival.Advance(deltaTime))
            {
                EffectPool.GetSingleton().Release(arrival.gameObject);
                npcArrivals.RemoveAt(index);
            }
        }
    }

    /// <summary>Create captions after the HUD is ready and follow visible NPCs.</summary>
    private void UpdateNpcNames()
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            if (mineFacility != null && goldMine.workerView.gameObject.activeSelf
                && !npcNames.ContainsKey(mineFacility.ID))
            {
                npcNames.Add(mineFacility.ID, new NpcNameView(npcNameTemplate, hud.transform,
                    goldMine.workerView, npcCamera, CommonText.GetConfigured(mineFacility.NpcName)));
            }

            foreach (var pair in facilityNpcs)
            {
                if (!npcNames.TryGetValue(pair.Key, out var name))
                {
                    name = new NpcNameView(npcNameTemplate, hud.transform, pair.Value.transform, npcCamera,
                        CommonText.GetConfigured(Config.Excel.facilityConfig[pair.Key].NpcName));
                    npcNames.Add(pair.Key, name);
                }
            }
        }
    }

}
