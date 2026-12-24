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

        /// <summary>Actual final navigation corner that must be reached before an arrival notification.</summary>
        public Vector3 destination
        { get; set; }
    }

    /// <summary>Existing Home scene and original NavMesh adapter.</summary>
    private readonly HomeScene scene;

    /// <summary>Actual route identities owned by this particular Home scene attachment.</summary>
    private readonly Dictionary<int, WorldRoute> routes = new Dictionary<int, WorldRoute>();

    /// <summary>Recruit presentation slots in the same order as the authored recruitment scene.</summary>
    private readonly Dictionary<int, int> recruitSlots = new Dictionary<int, int>();

    /// <summary>Original entrance offset sequence for interrupted map heroes.</summary>
    private int entranceIndex;

    /// <summary>Original low-discrepancy transfer position sequence.</summary>
    private int transferIndex;

    /// <summary>Attaches actual exploration navigation to the existing scene.</summary>
    /// <param name="context">Existing ready Home scene.</param>
    public HomeExploreDispatchRuntime(HomeScene context)
    {
        scene = context;
        foreach (var definition in Config.Excel.recruitHeroConfig.Values)
        {
            if (definition.ActorID != 0)
                recruitSlots.Add(definition.ActorID, recruitSlots.Count);
        }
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
        foreach (var hero in home.village.CaptureRoutes())
        {
            var definition = Config.Excel.exploreDispatchHeroConfig[hero.heroId];
            int actorId = definition.ActorID;
            if (hero.phase != ExploreDispatchPhase.Departing && hero.phase != ExploreDispatchPhase.Returning
                && hero.phase != ExploreDispatchPhase.Recalling)
            {
                if (routes.ContainsKey(actorId))
                {
                    var retired = home.FindActor(actorId);
                    retired.FollowRoute(new[] { retired.position });
                }
                routes.Remove(actorId);
                continue;
            }

            if (!IsPresentationReady(actorId))
                continue;

            var actor = home.FindActor(actorId);
            if (!routes.TryGetValue(actorId, out var route) || route.dispatchId != hero.dispatchId
                || route.phase != hero.phase)
            {
                var target = new Vector3(setting.ExitX, setting.ExitY, setting.ExitZ);
                Vector3[] corners;
                if (hero.phase == ExploreDispatchPhase.Recalling || hero.phase == ExploreDispatchPhase.Returning)
                {
                    if (hero.phase == ExploreDispatchPhase.Recalling)
                    {
                        int index = entranceIndex++ % 15;
                        var exit = new Vector3(setting.ExitX + (index % 3 - 2) * .3f
                            + Random.Range(-.1f, .1f), setting.ExitY,
                            setting.ExitZ + index / 3 * .4f + Random.Range(-.2f, .2f));
                        actor.WarpTo(exit);
                    }
                    target = GetTransferPosition(setting);
                    corners = scene.CalculateActorRoute(actor.position, target);
                }
                else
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
                float speed = hero.phase == ExploreDispatchPhase.Recalling
                    ? Config.Excel.blacksmithSettingConfig[60002].PurchaseMoveSpeed
                    : hero.phase == ExploreDispatchPhase.Returning ? setting.ReturnMoveSpeed : 1f;
                float sourceSpeed = hero.phase == ExploreDispatchPhase.Returning
                    || hero.phase == ExploreDispatchPhase.Recalling ? setting.WorldHeroMoveSpeed : 0f;
                if (corners.Length == 0 || !actor.FollowRoute(corners, speed, sourceSpeed))
                    throw new System.InvalidOperationException(
                        "An actual dispatched actor rejected its original navigation route.");

                route = new WorldRoute
                {
                    dispatchId = hero.dispatchId,
                    phase = hero.phase,
                    destination = corners[corners.Length - 1]
                };

                routes[actorId] = route;
            }
            if (!HasArrived(actor, route))
                continue;

            XPluginUtility.FireEvent(new ExploreDispatchArrived
            {
                routeOwner = this,
                route = route,
                heroId = hero.heroId,
                dispatchId = route.dispatchId,
                phase = route.phase
            });
            routes.Remove(actorId);
        }
    }

    /// <summary>Stops only this world's exploration routes while keeping durable dispatch intent.</summary>
    /// <param name="home">Existing actor owner before the scene is released.</param>
    public void Clear(HomeEntity home)
    {
        foreach (int actorId in routes.Keys)
        {
            var actor = home.FindActor(actorId);
            if (actor)
                actor.FollowRoute(new[] { actor.position });
        }

        routes.Clear();
    }

    /// <summary>Accepts only the current route instance after its actor actually reaches the endpoint.</summary>
    /// <param name="home">Current authoritative actor owner.</param>
    /// <param name="arrival">World route and frozen dispatch identity carried by the notification.</param>
    /// <returns>Whether the exact route is still owned and physically complete.</returns>
    public bool IsCurrentArrival(HomeEntity home, ExploreDispatchArrived arrival)
    {
        int actorId = Config.Excel.exploreDispatchHeroConfig[arrival.heroId].ActorID;

        return IsPresentationReady(actorId) && routes.TryGetValue(actorId, out var route)
            && ReferenceEquals(route, arrival.route)
            && route.dispatchId == arrival.dispatchId && route.phase == arrival.phase
            && HasArrived(home.FindActor(actorId), route);
    }

    /// <summary>Defers world movement until a returning recruit has a live visual again.</summary>
    /// <param name="actorId">World actor identity, including the permanently mounted primary hero.</param>
    /// <returns>Whether dispatch can issue or complete the world route.</returns>
    private bool IsPresentationReady(int actorId)
    {
        return !recruitSlots.TryGetValue(actorId, out int slot) || scene.GetRecruitment().IsActorReady(slot);
    }

    /// <summary>Uses the existing world navigation completion condition for both sending and accepting arrival.</summary>
    /// <param name="actor">Actual actor following the route.</param>
    /// <param name="route">Current route's final navigation corner.</param>
    /// <returns>Whether navigation has stopped at its endpoint.</returns>
    private bool HasArrived(ActorEntity actor, WorldRoute route)
    {
        return actor.phase == ActorPhase.Waiting && (actor.position - route.destination).sqrMagnitude < .04f;
    }

    /// <summary>Returns the next original shared transfer offset for a real world return action.</summary>
    /// <param name="setting">Original source-derived transfer point configuration.</param>
    /// <returns>World transfer destination matching BuildingGameMode.GetTransferHeroPos.</returns>
    private Vector3 GetTransferPosition(Config.ExploreDispatchSetting setting)
    {
        int index = transferIndex++ % 15;
        float radical = 0;
        float fraction = .5f;
        for (int value = index; value > 0; value >>= 1)
        {
            radical += (value & 1) * fraction;
            fraction *= .5f;
        }

        return new Vector3(setting.TransferX + (index / 15f * 2 - 1) * 2.5f,
            setting.TransferY, setting.TransferZ + (radical * 2 - 1) * 2.5f);
    }
}
