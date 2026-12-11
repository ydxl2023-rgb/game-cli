using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.AI;

/// <summary>External read-only diagnostics for a normal task-owned tax navigation request.</summary>
public static class TaxNavigationDiagnostics
{
    /// <summary>Reads the actual task, route, source target and current native path results without moving anything.</summary>
    /// <returns>Detached numeric diagnostics suitable for before/after ordinary pointer evidence.</returns>
    public static string Observe()
    {
        var plugins = Read(XPluginManager.GetSingleton(), "plugins") as IDictionary;
        var plugin = plugins != null && plugins.Contains("GamePlugin") ? plugins["GamePlugin"] : null;
        var modules = Read(plugin, "modules") as IDictionary;
        var homeSystem = modules != null && modules.Contains("HomeSystem") ? modules["HomeSystem"] : null;
        var taskSystem = modules != null && modules.Contains("TaskSystem") ? modules["TaskSystem"] : null;
        var guides = Read(taskSystem, "guides") as TaskGuideRunner;
        var running = Read(guides, "action") as ITaskAction;
        var owner = Read(homeSystem, "residentGuide") as TaskPresentationAction;
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var villageRuntime = Read(runtime, "village");
        var route = Read(villageRuntime, "navigationRoute") as Vector3[];
        var routeOwner = Read(villageRuntime, "residentAction") as TaskPresentationAction;
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var player = home.FindActor(4);
        var agent = Read(scene, "playerNavigation") as NavMeshAgent;
        var residents = Read(scene, "npcSelections") as HomeNpcSelection[];
        var resident = residents?.SingleOrDefault(item => item.Matches(60020));
        Vector3? target = resident != null ? resident.GetNavigationPosition() : (Vector3?)null;
        var hit = new NavMeshHit();
        bool sampled = target.HasValue && NavMesh.SamplePosition(target.Value, out hit, 3f, NavMesh.AllAreas);
        var residentRoute = scene && resident != null ? scene.CalculateResidentRoute(60020) : null;
        var actorRoute = scene && player && sampled ? scene.CalculateActorRoute(player.position, hit.position) : null;
        bool agentReady = agent && agent.isActiveAndEnabled && agent.isOnNavMesh;
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            guideNode = guides?.nodeId,
            runningAction = Action(running),
            homeGuide = Action(owner),
            routeOwner = Action(routeOwner),
            navigationRoute = route?.Select(Vector),
            navigationCorner = Read(villageRuntime, "navigationCorner"),
            residentDestination = Read(villageRuntime, "residentDestination"),
            player = player ? new
            {
                phase = player.phase.ToString(),
                position = Vector(player.position),
                input = Vector((Vector3)Read(player, "input"))
            } : null,
            originalTaxTarget = target.HasValue ? Vector(target.Value) : null,
            sampled,
            sampledTarget = sampled ? Vector(hit.position) : null,
            sampledDistance = sampled ? (float?)hit.distance : null,
            currentResidentRoute = residentRoute?.Select(Vector),
            currentActorRoute = actorRoute?.Select(Vector),
            agentReady,
            agentPosition = agentReady ? Vector(agent.nextPosition) : null,
            sceneInput = scene && scene.AcceptsInput(),
            facilityPages = Read(homeSystem, "facilityPages"),
            taxBalance = home.village.taxBalance
        });
    }

    /// <summary>Compares original tax anchors and collider geometry against the same native navigation filter.</summary>
    /// <returns>Every source target, actual path status and active original navigation obstacle.</returns>
    public static string Targets()
    {
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var player = home.FindActor(4);
        var agent = (NavMeshAgent)Read(scene, "playerNavigation");
        var residents = (HomeNpcSelection[])Read(scene, "npcSelections");
        var resident = residents.Single(item => item.Matches(60020));
        var entrance = (Transform)Read(resident, "entrance");
        var entryAnchor = (Transform)Read(resident, "entryAnchor");
        var bubble = (Transform)Read(resident, "titleAnchor");
        var center = (Vector3)Read(resident, "center");
        var size = (Vector3)Read(resident, "size");
        var collider = entrance.GetComponent<Collider>();
        var points = (Transform[])Read(scene, "taxPoints");
        var rows = new System.Collections.Generic.List<object>();
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        var start = new NavMeshHit();
        bool hasStart = NavMesh.SamplePosition(player.position, out start, 3f, filter);
        foreach (var point in points)
            Add(point.name, point.position);
        Add("EntranceBubble", entryAnchor.position);
        Add("Bubble", bubble.position);
        Add("ColliderTransform", entrance.position);
        Add("CurrentTransformedCenter", entrance.TransformPoint(center));
        if (collider)
            Add("ColliderClosestPoint", collider.ClosestPoint(player.position));

        Vector3 local = entrance.InverseTransformPoint(player.position) - center;
        Vector3 half = size * 0.5f;
        var closest = new Vector3(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y),
            Mathf.Clamp(local.z, -half.z, half.z));
        Add("AuthoredBoxClosestPoint", entrance.TransformPoint(closest + center));
        foreach (var current in residents)
        {
            int id = (int)Read(current, "buildingId");
            if (id != 60002 && id != 60017 && id != 60019 && id != 60020)
                continue;

            var anchor = (Transform)Read(current, "entrance");
            var currentCenter = (Vector3)Read(current, "center");
            Add("Resident" + id + "ColliderOrigin", anchor.position, current);
            Add("Resident" + id + "TransformedCenter", anchor.TransformPoint(currentCenter), current);
        }

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            player = Vector(player.position),
            agent = new
            {
                agent.areaMask,
                agent.agentTypeID,
                agent.radius,
                agent.height,
                agent.enabled,
                agent.isActiveAndEnabled,
                agent.isOnNavMesh,
                nextPosition = agent.isOnNavMesh ? Vector(agent.nextPosition) : null
            },
            originalBox = new
            {
                colliderExists = (bool)collider,
                colliderType = collider ? collider.GetType().Name : null,
                colliderEnabled = collider ? (bool?)collider.enabled : null,
                sourceCenter = Vector(center),
                sourceSize = Vector(size),
                transformPosition = Vector(entrance.position),
                transformRotation = new[] { entrance.rotation.x, entrance.rotation.y,
                    entrance.rotation.z, entrance.rotation.w }
            },
            hasStart,
            sampledStart = hasStart ? Vector(start.position) : null,
            targets = rows,
            obstacles = UnityEngine.Object.FindObjectsOfType<NavMeshObstacle>().Select(obstacle => new
            {
                obstacle.name,
                obstacle.enabled,
                obstacle.carving,
                shape = obstacle.shape.ToString(),
                position = Vector(obstacle.transform.position),
                center = Vector(obstacle.center),
                size = Vector(obstacle.size),
                obstacle.radius,
                obstacle.height
            })
        });

        void Add(string name, Vector3 target, HomeNpcSelection targetResident = null)
        {
            var end = new NavMeshHit();
            bool hasEnd = NavMesh.SamplePosition(target, out end, 3f, filter);
            var path = new NavMeshPath();
            bool calculated = hasStart && hasEnd && NavMesh.CalculatePath(start.position, end.position, filter, path);
            var native = new NavMeshPath();
            bool nativeCalculated = agent.isActiveAndEnabled && agent.isOnNavMesh && hasEnd
                && agent.CalculatePath(end.position, native);
            rows.Add(new
            {
                name,
                target = Vector(target),
                hasEnd,
                sampled = hasEnd ? Vector(end.position) : null,
                sampleDistance = hasEnd ? (float?)end.distance : null,
                calculated,
                status = path.status.ToString(),
                corners = path.corners.Select(Vector),
                nativeCalculated,
                nativeStatus = native.status.ToString(),
                nativeCorners = native.corners.Select(Vector),
                interactsAtSample = hasEnd
                    && (targetResident ?? resident).IsNearby(end.position, agent.radius, agent.height)
            });
        }
    }

    /// <summary>Describes existing action identity without mutating completion or cancellation.</summary>
    /// <param name="action">Actual private owner reference.</param>
    /// <returns>Detached owner description.</returns>
    private static object Action(ITaskAction action)
    {
        var presentation = action as TaskPresentationAction;
        return action == null ? null : new
        {
            identity = RuntimeHelpers.GetHashCode(action),
            status = action.status.ToString(),
            operation = presentation?.operation.ToString(),
            destination = presentation?.operation == TaskPresentation.Navigate
                ? (double?)presentation.argument.AsNumber() : null
        };
    }

    /// <summary>Reads an existing field through its declaring type and base classes.</summary>
    /// <param name="owner">Existing runtime object.</param>
    /// <param name="name">Existing field name.</param>
    /// <returns>The current field value, or null when its owner is unavailable.</returns>
    private static object Read(object owner, string name)
    {
        if (owner == null)
            return null;

        for (var type = owner.GetType(); type != null; type = type.BaseType)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
                | BindingFlags.DeclaredOnly);
            if (field != null)
                return field.GetValue(owner);
        }

        return null;
    }

    /// <summary>Expands Unity vectors into plain numeric arrays.</summary>
    /// <param name="value">Observed native or logical position.</param>
    /// <returns>Detached coordinates.</returns>
    private static float[] Vector(Vector3 value)
    {
        return new[] { value.x, value.y, value.z };
    }
}
