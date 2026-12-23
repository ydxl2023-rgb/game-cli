using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Projects hospital visits onto existing heroes and the original three hospital points.</summary>
public sealed class HomeHospitalRuntime
{
    /// <summary>One actual world route owned by a specific unpaid visit phase.</summary>
    private sealed class HospitalRoute
    {
        /// <summary>Exact persisted visit identity.</summary>
        public string visitId
        { get; set; }

        /// <summary>Visit phase that installed this movement.</summary>
        public HospitalVisitPhase phase
        { get; set; }

        /// <summary>Existing world actor accepting the route.</summary>
        public int actorId
        { get; set; }

        /// <summary>Actual reachable last corner used for arrival validation.</summary>
        public Vector3 destination
        { get; set; }
    }

    /// <summary>Original hospital points and serialized world feedback.</summary>
    private readonly HomeScene scene;

    /// <summary>Current route owners, independent of hero Shape visibility.</summary>
    private readonly Dictionary<int, HospitalRoute> routes = new Dictionary<int, HospitalRoute>();

    /// <summary>Paid visits whose original interior position has been restored in this scene.</summary>
    private readonly HashSet<string> interiors = new HashSet<string>();

    /// <summary>Completed visits whose original exit and feedback have been presented.</summary>
    private readonly HashSet<string> exits = new HashSet<string>();

    /// <summary>Attaches patient presentation to one existing Home scene.</summary>
    /// <param name="context">Ready scene with the original hospital references.</param>
    public HomeHospitalRuntime(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Retires obsolete low-priority movement before another action installs its own route.</summary>
    /// <param name="home">Existing village and actor owner.</param>
    public void RetireRoutes(HomeEntity home)
    {
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        bool gathering = scene.IsGatheringPresented() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        foreach (int heroId in routes.Keys.ToArray())
        {
            var route = routes[heroId];
            if (!home.village.MatchesHospitalRoute(heroId, route.visitId, route.phase)
                || IsBusy(home, forge, heroId, gathering))
                RemoveRoute(home, heroId);
        }
    }

    /// <summary>Moves real patients and reports exact arrivals without committing treatment or money.</summary>
    /// <param name="home">Existing village and actors.</param>
    /// <param name="elapsed">Current world simulation interval.</param>
    public void Tick(HomeEntity home, float elapsed)
    {
        // Synchronous arrivals can change the village while this pass is in progress.
        var visits = home.village.CaptureHospitalVisits();
        if (interiors.Count > 0)
            RetireVisits(interiors, visits, HospitalVisitPhase.Healing);
        if (exits.Count > 0)
            RetireVisits(exits, visits, HospitalVisitPhase.Leaving);

        var view = scene.GetHospitalView();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        bool gathering = scene.IsGatheringPresented() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        foreach (var visit in visits)
        {
            if (visit.phase == HospitalVisitPhase.Complete)
            {
                if (view)
                    view.Remove(visit.heroId);

                continue;
            }

            int actorId = visit.heroId == home.village.configuration.HeroID
                ? home.village.configuration.ActorID : Config.Excel.recruitHeroConfig[visit.heroId].ActorID;
            var actor = home.FindActor(actorId);
            bool waiting = visit.phase == HospitalVisitPhase.Waiting;
            if (!actor || IsBusy(home, forge, visit.heroId, gathering)
                || (waiting && visit.waitReason == HospitalWaitReason.Busy))
            {
                routes.Remove(visit.heroId);
                if (view)
                    view.Remove(visit.heroId);

                continue;
            }

            if (visit.phase == HospitalVisitPhase.Healing && interiors.Add(visit.visitId))
                actor.WarpTo(scene.GetHospitalInHealingPosition());

            if (visit.phase == HospitalVisitPhase.Leaving)
            {
                if (exits.Add(visit.visitId))
                {
                    if (view)
                        view.Present(visit, actor.position);

                    actor.WarpTo(scene.GetHospitalExitPosition());
                    if (view)
                        view.BeginRecovery(visit);
                }

                Arrived(visit, true);

                continue;
            }

            // Only an actor at HealingWaitPoint can resume a persisted queue caption.
            if (view && !waiting)
                view.Present(visit, actor.position);
            if (!waiting && visit.phase != HospitalVisitPhase.GoingToWait
                && visit.phase != HospitalVisitPhase.GoingToHealing)
                continue;

            if (!routes.TryGetValue(visit.heroId, out var route))
            {
                var corners = scene.CalculateHospitalPatientRoute(actor.position,
                    waiting || visit.phase == HospitalVisitPhase.GoingToWait);
                if (corners.Length == 0 || !actor.FollowRoute(corners, 1f,
                    Config.Excel.exploreDispatchSettingConfig[1].WorldHeroMoveSpeed))
                {
                    if (!waiting)
                        Arrived(visit, false);

                    continue;
                }

                route = new HospitalRoute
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
                    view.Present(visit, actor.position);
                else if (view)
                    view.Remove(visit.heroId);

                if (!reached && actor.phase == ActorPhase.Waiting)
                    routes.Remove(visit.heroId);

                continue;
            }

            if (!reached)
                continue;

            if (visit.phase == HospitalVisitPhase.GoingToWait)
                route.phase = HospitalVisitPhase.Waiting;
            else
                routes.Remove(visit.heroId);
            Arrived(visit, true);
        }

        if (view)
        {
            view.Retain(visits.Where(visit => visit.phase != HospitalVisitPhase.Complete)
                .Select(visit => visit.heroId).ToArray());
            view.Tick(elapsed);
        }
    }

    /// <summary>Releases only this hospital attachment's routes and visual handles before actor destruction.</summary>
    /// <param name="home">Existing actor owner.</param>
    public void Clear(HomeEntity home)
    {
        foreach (int heroId in routes.Keys.ToArray())
            RemoveRoute(home, heroId);

        interiors.Clear();
        exits.Clear();
        var view = scene.GetHospitalView();
        if (view)
            view.Clear();
    }

    /// <summary>Releases obsolete presentation identities before this patient pass.</summary>
    /// <param name="owners">Active interior or exit owners.</param>
    /// <param name="visits">Frozen patients for this pass.</param>
    /// <param name="phase">Stage that keeps an owner active.</param>
    private static void RetireVisits(HashSet<string> owners, HospitalVisitSave[] visits, HospitalVisitPhase phase)
    {
        List<string> retired = null;
        foreach (string id in owners)
        {
            bool current = false;
            foreach (var visit in visits)
            {
                if (visit.visitId != id || visit.phase != phase)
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
            owners.ExceptWith(retired);
    }

    /// <summary>Reads current action owners without implementing another hero AI.</summary>
    /// <param name="home">Shared transaction and actor owner.</param>
    /// <param name="forge">Current equipment order entity.</param>
    /// <param name="heroId">Current patient identity.</param>
    /// <param name="gathering">Whether the existing battle presentation owns the world party.</param>
    /// <returns>Whether a higher existing owner currently prevents this world projection.</returns>
    private bool IsBusy(HomeEntity home, BlacksmithEntity forge, int heroId, bool gathering)
    {
        if (gathering || home.village.IsDispatched(heroId))
            return true;

        if (home.village.IsHospitalServing(heroId))
            return false;

        return forge.HasPurchase(heroId)
            || home.village.HasPendingTax(heroId)
            || home.village.IsInnServing(heroId);
    }

    /// <summary>Stops movement only while its exact hospital route remains the current owner.</summary>
    /// <param name="home">Existing actor owner.</param>
    /// <param name="heroId">Hero whose old route must be retired.</param>
    private void RemoveRoute(HomeEntity home, int heroId)
    {
        if (!routes.TryGetValue(heroId, out var route))
            return;

        var actor = home.FindActor(route.actorId);
        if (actor && (route.phase != HospitalVisitPhase.Waiting || actor.phase == ActorPhase.Moving))
            actor.FollowRoute(new[] { actor.position });

        routes.Remove(heroId);
    }

    /// <summary>Reports actual navigation or departure through the current scene attachment identity.</summary>
    /// <param name="visit">Exact detached visit whose presentation completed.</param>
    /// <param name="arrived">Whether native navigation accepted and reached the destination.</param>
    private void Arrived(HospitalVisitSave visit, bool arrived)
    {
        XPluginUtility.FireEvent(new HospitalHeroArrived
        {
            routeOwner = this,
            visitId = visit.visitId,
            heroId = visit.heroId,
            phase = visit.phase,
            arrived = arrived
        });
    }
}
