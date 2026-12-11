using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using UnityEngine;

/// <summary>Reports the actual arrival of an owned hero and its pending tax receipt.</summary>
public sealed class HomeHeroTaxArrived : IEvent
{
    /// <summary>Owned hero that reached an original tax point.</summary>
    public int heroId
    { get; set; }

    /// <summary>Frozen income entry whose tax may now be submitted.</summary>
    public string receiptId
    { get; set; }
}

/// <summary>Projects pending tax receipts onto the existing Home actors and original navigation.</summary>
public sealed class HomeTaxRuntime
{
    /// <summary>Scene-local movement and arrival presentation for one pending tax receipt.</summary>
    private sealed class TaxRoute
    {
        /// <summary>Income receipt that owns the installed route.</summary>
        public string receiptId;

        /// <summary>Exact purchase that last forced this tax action to reenter at its original speed.</summary>
        public string purchaseId;

        /// <summary>Existing logical actor following the route.</summary>
        public int actorId;

        /// <summary>Actual reachable endpoint on the original navigation mesh.</summary>
        public Vector3 destination;

        /// <summary>Elapsed original arrival presentation before the submit request.</summary>
        public float arrivedSeconds;

        /// <summary>Whether this route has actually reached its native tax endpoint.</summary>
        public bool arrived;
    }

    /// <summary>Existing scene references and native navigation adapter.</summary>
    private readonly HomeScene scene;

    /// <summary>Routes owned only by this scene attachment, keyed by hero identity.</summary>
    private readonly Dictionary<int, TaxRoute> routes = new Dictionary<int, TaxRoute>();

    /// <summary>Attaches tax movement to the existing scene lifecycle.</summary>
    /// <param name="context">Ready Home scene with the original tax point bindings.</param>
    public HomeTaxRuntime(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Moves only available Home heroes and submits after actual endpoint arrival.</summary>
    /// <param name="home">Authoritative village and actor collection.</param>
    /// <param name="elapsed">Elapsed Home simulation time.</param>
    public void Tick(HomeEntity home, float elapsed)
    {
        if (scene.IsGatheringPresented() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
        {
            StopRoutes(home);

            return;
        }

        var forge = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var purchases = forge.CapturePurchases();
        var pending = home.village.CapturePendingTaxes();
        var active = new HashSet<int>();
        var dispatches = home.village.CaptureDispatches();
        foreach (var entry in pending)
        {
            if (!active.Add(entry.heroId))
                continue;

            if (home.village.IsInnServing(entry.heroId)
                || home.village.IsHospitalServing(entry.heroId)
                || home.village.IsGraveyardVisiting(entry.heroId)
                || home.village.heroes.Find(entry.heroId).health <= 0)
            {
                if (routes.TryGetValue(entry.heroId, out var paused))
                {
                    var serving = home.FindActor(paused.actorId);
                    if (serving)
                        serving.FollowRoute(new[] { serving.position });
                    routes.Remove(entry.heroId);
                }

                continue;
            }

            bool atHome = true;
            foreach (var dispatch in dispatches)
                if (dispatch.heroId == entry.heroId && dispatch.phase != ExploreDispatchPhase.Home)
                    atHome = false;

            if (!atHome)
            {
                routes.Remove(entry.heroId);

                continue;
            }

            int actorId = entry.heroId == home.village.configuration.HeroID
                ? home.village.configuration.ActorID
                : Config.Excel.recruitHeroConfig[entry.heroId].ActorID;
            var actor = home.FindActor(actorId);
            if (!actor)
                continue;

            var purchase = purchases.FirstOrDefault(order => order.heroId == entry.heroId && !order.committed);
            if (!routes.TryGetValue(entry.heroId, out var route) || route.receiptId != entry.receiptId
                || purchase != null && route.purchaseId != purchase.purchaseId)
            {
                var corners = scene.CalculateTaxRoute(actor.position, entry.slot);
                float speed = purchase != null
                    ? Config.Excel.blacksmithSettingConfig[60002].PurchaseMoveSpeed : 1f;
                if (corners.Length == 0 || !actor.FollowRoute(corners, speed,
                    Config.Excel.exploreDispatchSettingConfig[1].WorldHeroMoveSpeed))
                    throw new System.InvalidOperationException("An owned hero cannot reach its original tax point.");

                route = new TaxRoute
                {
                    receiptId = entry.receiptId,
                    purchaseId = purchase != null ? purchase.purchaseId : null,
                    actorId = actorId,
                    destination = corners[corners.Length - 1]
                };

                routes[entry.heroId] = route;
            }

            if (actor.phase != ActorPhase.Waiting
                || (actor.position - route.destination).sqrMagnitude > 0.04f)
                continue;

            if (!route.arrived)
            {
                route.arrived = true;
                continue;
            }

            route.arrivedSeconds += elapsed;
            if (route.arrivedSeconds < 0.5f)
                continue;

            var arrived = new HomeHeroTaxArrived
            {
                heroId = entry.heroId,
                receiptId = route.receiptId
            };

            XPluginUtility.FireEvent(arrived);
        }

        var retired = new List<int>();
        foreach (int heroId in routes.Keys)
            if (!active.Contains(heroId))
                retired.Add(heroId);
        foreach (int heroId in retired)
            routes.Remove(heroId);
    }

    /// <summary>Checks actual route ownership before another Home action starts movement.</summary>
    /// <param name="heroId">Owned hero requesting a different route.</param>
    /// <returns>Whether an original tax route still owns this actor.</returns>
    public bool HasRoute(int heroId)
    {
        return routes.ContainsKey(heroId);
    }

    /// <summary>Stops only routes this tax presentation owns when gathering or battle takes over.</summary>
    /// <param name="home">Current actor collection.</param>
    private void StopRoutes(HomeEntity home)
    {
        foreach (var route in routes.Values)
        {
            var actor = home.FindActor(route.actorId);
            if (actor)
                actor.FollowRoute(new[] { actor.position });
        }

        routes.Clear();
    }
}
