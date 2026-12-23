using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Projects accepted inn visits onto existing Home actors and original navigation points.</summary>
public sealed class HomeInnRuntime
{
    /// <summary>One route owned by an exact accepted visit and phase.</summary>
    private sealed class InnRoute
    {
        /// <summary>Persistent visit whose route this scene installed.</summary>
        public string visitId;

        /// <summary>Persistent phase that requested the route.</summary>
        public InnVisitPhase phase;

        /// <summary>Existing world actor, never a duplicated hero.</summary>
        public int actorId;

        /// <summary>Reachable final corner returned by native navigation.</summary>
        public Vector3 destination;
    }

    /// <summary>Existing scene and original serialized rest points.</summary>
    private readonly HomeScene scene;

    /// <summary>Routes owned only by this Home scene attachment.</summary>
    private readonly Dictionary<int, InnRoute> routes = new Dictionary<int, InnRoute>();

    /// <summary>Exact visits whose original exit offset has already been installed in this scene.</summary>
    private readonly HashSet<string> exits = new HashSet<string>();

    /// <summary>Attaches inn world movement to the existing Home lifecycle.</summary>
    /// <param name="context">Ready Home scene.</param>
    public HomeInnRuntime(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Stops retired inn routes before another Home action installs its movement.</summary>
    /// <param name="home">Existing authoritative village and actor collection.</param>
    public void RetireRoutes(HomeEntity home)
    {
        foreach (int heroId in routes.Keys.ToArray())
        {
            var route = routes[heroId];
            if (!home.village.MatchesInnRoute(heroId, route.visitId, route.phase))
                Remove(home, heroId);
        }
    }

    /// <summary>Moves actual heroes and reports arrival without changing payment or service state.</summary>
    /// <param name="home">Existing authoritative village and actor collection.</param>
    /// <param name="elapsed">Elapsed world simulation interval.</param>
    public void Tick(HomeEntity home, float elapsed)
    {
        // Synchronous arrivals can change the village while this pass is in progress.
        var visits = home.village.CaptureInnVisits();
        if (exits.Count > 0)
            RetireExits(visits);

        var view = scene.GetInnView();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        bool gathering = scene.IsGatheringPresented() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        foreach (var visit in visits)
        {
            int actorId = visit.heroId == home.village.configuration.HeroID
                ? home.village.configuration.ActorID : Config.Excel.recruitHeroConfig[visit.heroId].ActorID;
            var actor = home.FindActor(actorId);
            bool serving = home.village.IsInnServing(visit.heroId);
            bool busy = gathering || home.village.IsDispatched(visit.heroId);
            if (!serving)
                busy |= forge.HasPurchase(visit.heroId)
                    || home.village.HasPendingTax(visit.heroId)
                    || home.village.TryGetHospitalVisitTiming(visit.heroId, out var phase, out _, out _)
                        && phase != HospitalVisitPhase.Complete;

            bool waiting = visit.phase == InnVisitPhase.Waiting;
            if (!actor || busy || (waiting && visit.waitReason == InnWaitReason.Busy))
            {
                routes.Remove(visit.heroId);
                if (view)
                    view.Remove(visit.heroId);

                continue;
            }

            if (visit.phase == InnVisitPhase.Leaving)
            {
                if (exits.Add(visit.visitId))
                {
                    actor.WarpTo(scene.GetInnExitPosition());
                    if (view)
                        view.BeginRecovery(visit);
                }

                Arrived(visit);

                continue;
            }

            // A saved queue entry can outlive the scene or a higher-priority hero action.
            if (view && !waiting)
                view.Present(visit, actor.position, elapsed);
            if (!waiting && visit.phase != InnVisitPhase.GoingToWait && visit.phase != InnVisitPhase.GoingToRest)
                continue;

            if (!routes.TryGetValue(visit.heroId, out var route))
            {
                var corners = scene.CalculateInnRoute(actor.position,
                    waiting || visit.phase == InnVisitPhase.GoingToWait);
                if (corners.Length == 0 || !actor.FollowRoute(corners, 1f,
                    Config.Excel.exploreDispatchSettingConfig[1].WorldHeroMoveSpeed))
                    continue;

                route = new InnRoute
                {
                    visitId = visit.visitId,
                    phase = visit.phase,
                    actorId = actorId,
                    destination = corners[corners.Length - 1]
                };

                routes.Add(visit.heroId, route);
            }

            bool reached = actor.phase == ActorPhase.Waiting
                && (actor.position - route.destination).sqrMagnitude <= .04f;
            if (waiting)
            {
                if (view && reached)
                    view.Present(visit, actor.position, elapsed);
                else if (view)
                    view.Remove(visit.heroId);

                if (!reached && actor.phase == ActorPhase.Waiting)
                    routes.Remove(visit.heroId);

                continue;
            }

            if (!reached)
                continue;

            if (visit.phase == InnVisitPhase.GoingToWait)
                route.phase = InnVisitPhase.Waiting;
            else
                routes.Remove(visit.heroId);
            Arrived(visit);
        }

        if (view)
            view.Retain(visits.Select(visit => visit.heroId).ToArray());
    }

    /// <summary>Stops owned movement and feedback before the scene releases its actors.</summary>
    /// <param name="home">Existing actor owner.</param>
    public void Clear(HomeEntity home)
    {
        foreach (int heroId in routes.Keys.ToArray())
            Remove(home, heroId);

        exits.Clear();

        if (scene.GetInnView())
            scene.GetInnView().Clear();
    }

    /// <summary>Forgets completed exits before projecting the next visit pass.</summary>
    /// <param name="visits">Frozen visitor order for this pass.</param>
    private void RetireExits(InnVisitSave[] visits)
    {
        List<string> retired = null;
        foreach (string id in exits)
        {
            bool current = false;
            foreach (var visit in visits)
            {
                if (visit.visitId != id || visit.phase != InnVisitPhase.Leaving)
                    continue;

                current = true;
                break;
            }

            if (!current)
            {
                retired ??= new List<string>();
                retired.Add(id);
            }
        }

        if (retired != null)
            exits.ExceptWith(retired);
    }

    /// <summary>Stops only a route still owned by this visit.</summary>
    /// <param name="home">Existing actor owner.</param>
    /// <param name="heroId">Hero whose previous route is retired.</param>
    private void Remove(HomeEntity home, int heroId)
    {
        if (!routes.TryGetValue(heroId, out var route))
            return;

        var actor = home.FindActor(route.actorId);
        if (actor && (route.phase != InnVisitPhase.Waiting || actor.phase == ActorPhase.Moving))
            actor.FollowRoute(new[] { actor.position });

        routes.Remove(heroId);
    }

    /// <summary>Reports the exact route identity for entity-owned arrival validation.</summary>
    /// <param name="visit">Detached current visit.</param>
    private void Arrived(InnVisitSave visit)
    {
        XPluginUtility.FireEvent(new InnHeroArrived
        {
            routeOwner = this,
            visitId = visit.visitId,
            heroId = visit.heroId,
            phase = visit.phase
        });
    }
}
