using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using UnityEngine;

/// <summary>Reports the actual arrival of an owned hero and its pending tax receipt.</summary>
public sealed class HomeHeroTaxArrived : IEvent
{
    /// <summary>World attachment that observed the actual route and deposit delay.</summary>
    public HomeTaxRuntime routeOwner
    { get; set; }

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

    /// <summary>One original item icon whose flight may finish after the half-second deposit.</summary>
    private sealed class DeliveryIcon
    {
        /// <summary>Receipt that owns this flight until interruption or completion.</summary>
        public string receiptId;

        /// <summary>Original scene template instance.</summary>
        public RectTransform icon;

        /// <summary>Frozen world point above the arriving actor.</summary>
        public Vector3 start;

        /// <summary>Original tax building tip with the source vertical offset.</summary>
        public Vector3 end;

        /// <summary>Seconds since this item's staggered launch, negative before launch.</summary>
        public float elapsed;
    }

    /// <summary>Scene-local effects, separate from the persistent bag and collection.</summary>
    private readonly List<DeliveryIcon> flights = new List<DeliveryIcon>();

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

        AdvanceFlights(elapsed);
        var forge = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var pending = home.village.CapturePendingTaxes();
        if (pending.Length == 0 && routes.Count == 0)
            return;

        var purchases = forge.CapturePurchases();
        var active = new HashSet<int>();
        foreach (var entry in pending)
        {
            if (!active.Add(entry.heroId))
                continue;

            if (!home.village.heroes.Contains(entry.heroId) || !HeroResources.WorldReady(entry.heroId)
                || home.village.IsInnServing(entry.heroId)
                || home.village.IsHospitalServing(entry.heroId)
                || home.village.IsGraveyardVisiting(entry.heroId)
                || home.village.heroes.Find(entry.heroId).health <= 0)
            {
                if (routes.TryGetValue(entry.heroId, out var paused))
                {
                    var serving = home.FindActor(paused.actorId);
                    if (serving)
                        serving.FollowRoute(new[] { serving.position });
                    CancelFlights(paused.receiptId);
                    routes.Remove(entry.heroId);
                }

                continue;
            }

            if (home.village.IsTaxCarrierAway(entry.heroId))
            {
                if (routes.TryGetValue(entry.heroId, out var departing))
                    CancelFlights(departing.receiptId);
                routes.Remove(entry.heroId);

                continue;
            }

            int actorId = entry.heroId == home.village.configuration.HeroID
                ? home.village.configuration.ActorID
                : Config.Excel.recruitHeroConfig[entry.heroId].ActorID;
            var actor = home.FindActor(actorId);
            if (!actor)
                continue;

            BlacksmithPurchase purchase = null;
            foreach (var order in purchases)
            {
                if (order.heroId != entry.heroId || order.committed)
                    continue;

                purchase = order;
                break;
            }

            if (!routes.TryGetValue(entry.heroId, out var route) || route.receiptId != entry.receiptId
                || purchase != null && route.purchaseId != purchase.purchaseId)
            {
                if (route != null && route.receiptId == entry.receiptId)
                    CancelFlights(route.receiptId);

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
                var end = scene.GetTaxDeliveryPoint();
                actor.Face(end);
                StartFlights(entry, home.village.configuration.GoldID, actor.position + Vector3.up, end);
                route.arrived = true;
                continue;
            }

            route.arrivedSeconds += elapsed;
            if (route.arrivedSeconds < 0.5f)
                continue;

            var arrived = new HomeHeroTaxArrived
            {
                routeOwner = this,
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

    /// <summary>Authenticates arrival and the source wait for this exact actor and bag.</summary>
    /// <param name="message">Synchronous arrival carrying both identities.</param>
    /// <returns>Whether this route just reached its deposit boundary.</returns>
    public bool HasArrived(HomeHeroTaxArrived message)
    {
        return routes.TryGetValue(message.heroId, out var route) && route.receiptId == message.receiptId
            && route.arrived && route.arrivedSeconds >= 0.5f;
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
    public void StopRoutes(HomeEntity home)
    {
        while (flights.Count > 0)
            RemoveFlight(flights.Count - 1);

        foreach (var route in routes.Values)
        {
            var actor = home.FindActor(route.actorId);
            if (actor)
                actor.FollowRoute(new[] { actor.position });
        }

        routes.Clear();
    }

    /// <summary>Starts the original gold-first sequence with one image per distinct material.</summary>
    /// <param name="entry">Frozen receipt for the actor at the tax point.</param>
    /// <param name="goldId">Village currency image identity.</param>
    /// <param name="start">Original actor tip with the upward offset.</param>
    /// <param name="end">Original tax building destination.</param>
    private void StartFlights(HomeHeroTaxSave entry, int goldId, Vector3 start, Vector3 end)
    {
        var items = entry.materials.Select(item => item.itemId).Distinct().ToList();
        if (entry.tax > 0)
            items.Insert(0, goldId);

        for (int index = 0; index < items.Count; index++)
        {
            var item = Config.Excel.homeBuildingItemConfig[items[index]];

            var flight = new DeliveryIcon
            {
                receiptId = entry.receiptId,
                icon = scene.GetPurchaseView().CreateDeliveryIcon(item.IconPath),
                start = start,
                end = end,
                elapsed = -(index + 1) * 0.1f
            };

            flights.Add(flight);
        }
    }

    /// <summary>Samples the original linear quarter-second quadratic path independently of deposits.</summary>
    /// <param name="elapsed">Actual Home simulation interval.</param>
    private void AdvanceFlights(float elapsed)
    {
        for (int index = flights.Count - 1; index >= 0; index--)
        {
            var flight = flights[index];
            flight.elapsed += elapsed;
            if (flight.elapsed < 0f)
                continue;

            if (flight.elapsed >= 0.25f)
            {
                RemoveFlight(index);
                continue;
            }

            float progress = flight.elapsed / 0.25f;
            float inverse = 1f - progress;
            var middle = (flight.start + flight.end) * 0.5f + Vector3.up * 2f;
            var point = inverse * inverse * flight.start + 2f * inverse * progress * middle
                + progress * progress * flight.end;
            flight.icon.gameObject.SetActive(true);
            scene.GetPurchaseView().Place(flight.icon, point);
        }
    }

    /// <summary>Cancels one interrupted sequence without affecting other heroes.</summary>
    /// <param name="receiptId">Identity of the interrupted bag.</param>
    private void CancelFlights(string receiptId)
    {
        for (int index = flights.Count - 1; index >= 0; index--)
            if (flights[index].receiptId == receiptId)
                RemoveFlight(index);
    }

    /// <summary>Hides and releases a single original icon at completion or cancellation.</summary>
    /// <param name="index">Current flight position in the scene-local list.</param>
    private void RemoveFlight(int index)
    {
        var icon = flights[index].icon;
        scene.GetPurchaseView().ReleaseDeliveryIcon(icon);
        if (icon)
        {
            icon.gameObject.SetActive(false);
            Object.Destroy(icon.gameObject);
        }

        flights.RemoveAt(index);
    }
}
