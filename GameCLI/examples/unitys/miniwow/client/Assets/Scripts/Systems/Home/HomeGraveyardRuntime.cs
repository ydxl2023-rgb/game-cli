using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using UnityEngine;

/// <summary>Projects the sanctuary dependency onto existing actors and original Home navigation.</summary>
public sealed class HomeGraveyardRuntime
{
    /// <summary>Exact current ownership of a native route to the original sanctuary point.</summary>
    private sealed class GraveyardRoute
    {
        /// <summary>Actual visit that installed this route.</summary>
        public string visitId
        { get; set; }

        /// <summary>Existing actor receiving movement, never a duplicated hero.</summary>
        public int actorId
        { get; set; }

        /// <summary>Reachable final navigation corner used to confirm actual arrival.</summary>
        public Vector3 destination
        { get; set; }
    }

    /// <summary>Existing scene navigation and serialized sanctuary world view.</summary>
    private readonly HomeScene scene;

    /// <summary>Routes belonging only to this exact Home attachment.</summary>
    private readonly Dictionary<int, GraveyardRoute> routes = new Dictionary<int, GraveyardRoute>();

    /// <summary>Visits already placed at the original RebirthPoints in this attachment.</summary>
    private readonly HashSet<string> interiors = new HashSet<string>();

    /// <summary>Completed visits whose original exit feedback was already presented.</summary>
    private readonly HashSet<string> exits = new HashSet<string>();

    /// <summary>Attaches original death presentation to one ready Home scene.</summary>
    /// <param name="context">Existing Home scene.</param>
    public HomeGraveyardRuntime(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Retires only obsolete sanctuary movement before new world owners install routes.</summary>
    /// <param name="home">Existing authoritative actor owner.</param>
    public void RetireRoutes(HomeEntity home)
    {
        var visits = home.village.CaptureGraveyardVisits().ToDictionary(visit => visit.heroId);
        foreach (int heroId in routes.Keys.ToArray())
            if (!visits.TryGetValue(heroId, out var visit) || visit.visitId != routes[heroId].visitId
                || visit.phase != GraveyardVisitPhase.GoingToGraveyard)
                RemoveRoute(home, heroId);
    }

    /// <summary>Runs actual original arrivals, waiting positions, behavior bubbles and completion exit.</summary>
    /// <param name="home">Existing village and original actor instances.</param>
    /// <param name="elapsed">World simulation interval.</param>
    public void Tick(HomeEntity home, float elapsed)
    {
        var view = scene.GetGraveyardView();
        if (!view)
            return;

        view.ShowBuilding(home.village);
        var visits = home.village.CaptureGraveyardVisits();
        interiors.RemoveWhere(id => !visits.Any(visit => visit.visitId == id
            && (visit.phase == GraveyardVisitPhase.Waiting || visit.phase == GraveyardVisitPhase.Reviving)));
        exits.RemoveWhere(id => !visits.Any(visit => visit.visitId == id
            && visit.phase == GraveyardVisitPhase.Leaving));
        foreach (var visit in visits)
        {
            int actorId = visit.heroId == home.village.configuration.HeroID
                ? home.village.configuration.ActorID : Config.Excel.recruitHeroConfig[visit.heroId].ActorID;
            var actor = home.FindActor(actorId);
            if (!actor)
                continue;

            if (visit.phase == GraveyardVisitPhase.Complete)
            {
                view.Remove(visit.heroId);

                continue;
            }

            if ((visit.phase == GraveyardVisitPhase.Waiting || visit.phase == GraveyardVisitPhase.Reviving)
                && interiors.Add(visit.visitId))
                actor.WarpTo(view.GetRebirthPosition());

            if (visit.phase == GraveyardVisitPhase.Leaving)
            {
                if (exits.Add(visit.visitId))
                {
                    actor.WarpTo(view.GetExitPosition());
                    view.Remove(visit.heroId);
                }

                Arrived(visit, true);

                continue;
            }

            view.Present(visit, actor.position);
            if (visit.phase != GraveyardVisitPhase.GoingToGraveyard)
                continue;

            if (!routes.TryGetValue(visit.heroId, out var route))
            {
                var corners = scene.CalculateActorRoute(actor.position, view.GetArrivalPosition());
                var setting = Config.Excel.homeGraveyardSettingConfig[60005];
                if (corners.Length == 0 || !actor.FollowRoute(corners, setting.MoveSpeedTimes,
                    Config.Excel.exploreDispatchSettingConfig[1].WorldHeroMoveSpeed))
                {
                    Arrived(visit, false);

                    continue;
                }

                route = new GraveyardRoute
                {
                    visitId = visit.visitId,
                    actorId = actorId,
                    destination = corners[corners.Length - 1]
                };
                routes.Add(visit.heroId, route);
            }

            if (actor.phase == ActorPhase.Waiting && (actor.position - route.destination).sqrMagnitude <= .04f)
            {
                Arrived(visit, true);
                routes.Remove(visit.heroId);
            }
        }

        view.Retain(visits.Where(visit => visit.phase != GraveyardVisitPhase.Complete)
            .Select(visit => visit.heroId).ToArray());
    }

    /// <summary>Releases owned movement and visual handles without altering durable revival deadlines.</summary>
    /// <param name="home">Existing actor owner.</param>
    public void Clear(HomeEntity home)
    {
        foreach (int heroId in routes.Keys.ToArray())
            RemoveRoute(home, heroId);

        interiors.Clear();
        exits.Clear();
        if (scene.GetGraveyardView())
            scene.GetGraveyardView().Clear();
    }

    /// <summary>Stops an old route only while this sanctuary attachment owns it.</summary>
    /// <param name="home">Existing actor owner.</param>
    /// <param name="heroId">Actual route owner identity.</param>
    private void RemoveRoute(HomeEntity home, int heroId)
    {
        var actor = home.FindActor(routes[heroId].actorId);
        if (actor)
            actor.FollowRoute(new[] { actor.position });

        routes.Remove(heroId);
    }

    /// <summary>Reports the actual native route outcome through the current attachment identity.</summary>
    /// <param name="visit">Exact persisted visit represented by this route.</param>
    /// <param name="arrived">Whether the real navigation endpoint was reached.</param>
    private void Arrived(GraveyardVisitSave visit, bool arrived)
    {
        XPluginUtility.FireEvent(new GraveyardHeroArrived
        {
            routeOwner = this,
            visitId = visit.visitId,
            heroId = visit.heroId,
            phase = visit.phase,
            arrived = arrived
        });
    }
}
