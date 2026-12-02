using System.Collections.Generic;
using Oathx.Core;
using UnityEngine;

/// <summary>Moves actual dispatched world actors using the original Home navigation owner.</summary>
public sealed class HomeExploreDispatchRuntime
{
    /// <summary>Frozen identity of one actual world route, separate from the actor's current dispatch.</summary>
    private sealed class WorldRoute
    {
        /// <summary>Departure that installed this navigation route.</summary>
        public string dispatchId
        { get; set; }

        /// <summary>World phase that installed this route.</summary>
        public ExploreDispatchPhase phase
        { get; set; }
    }

    /// <summary>Existing Home scene and original NavMesh adapter.</summary>
    private readonly HomeScene scene;

    /// <summary>Actual route identities owned by this particular Home scene attachment.</summary>
    private readonly Dictionary<int, WorldRoute> routes = new Dictionary<int, WorldRoute>();

    /// <summary>Attaches actual exploration navigation to the existing scene.</summary>
    /// <param name="context">Existing ready Home scene.</param>
    public HomeExploreDispatchRuntime(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Installs current routes and reports only their actual endpoint arrival.</summary>
    /// <param name="home">Current authoritative actor and village aggregate.</param>
    public void Tick(HomeEntity home)
    {
        if (RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
        {
            foreach (int actorId in routes.Keys)
            {
                var actor = home.FindActor(actorId);
                actor.FollowRoute(new[] { actor.position });
            }
            routes.Clear();

            return;
        }
        var setting = Config.Excel.exploreDispatchSettingConfig[1];
        foreach (var hero in home.village.CaptureDispatches())
        {
            var definition = Config.Excel.exploreDispatchHeroConfig[hero.heroId];
            int actorId = definition.ActorID;
            if (hero.phase != ExploreDispatchPhase.Departing && hero.phase != ExploreDispatchPhase.Returning)
            {
                routes.Remove(actorId);
                continue;
            }
            var actor = home.FindActor(actorId);
            if (!routes.TryGetValue(actorId, out var route) || route.dispatchId != hero.dispatchId
                || route.phase != hero.phase)
            {
                var target = hero.phase == ExploreDispatchPhase.Departing
                    ? new Vector3(setting.ExitX, setting.ExitY, setting.ExitZ)
                    : new Vector3(definition.ReturnX, definition.ReturnY, definition.ReturnZ);
                Vector3[] corners;
                if (hero.phase == ExploreDispatchPhase.Departing)
                {
                    var transfer = new Vector3(setting.TransferX, setting.TransferY, setting.TransferZ);
                    var first = scene.CalculateActorRoute(actor.position, transfer);
                    var second = scene.CalculateActorRoute(transfer, target);
                    if (first.Length == 0 || second.Length == 0)
                        throw new System.InvalidOperationException(
                            "Dispatch transfer or exit is outside original navigation.");
                    var combined = new List<Vector3>(first);
                    combined.AddRange(second);
                    corners = combined.ToArray();
                }
                else
                    corners = scene.CalculateActorRoute(actor.position, target);
                if (corners.Length == 0 || !actor.FollowRoute(corners))
                    throw new System.InvalidOperationException(
                        "An actual dispatched actor rejected its original navigation route.");

                route = new WorldRoute { dispatchId = hero.dispatchId, phase = hero.phase };
                routes[actorId] = route;
            }
            if (actor.phase != ActorPhase.Waiting)
                continue;

            XPluginUtility.FireEvent(new ExploreDispatchArrived
            {
                heroId = hero.heroId,
                dispatchId = route.dispatchId,
                phase = route.phase
            });
        }
    }
}
