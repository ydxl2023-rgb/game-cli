using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Reports the terminal result of an exact counter purchase after its transaction.</summary>
public sealed class BlacksmithPurchaseFinished : IEvent
{
    /// <summary>Accepted action whose counter work finished.</summary>
    public string purchaseId
    { get; set; }

    /// <summary>Actual personal buyer.</summary>
    public int heroId
    { get; set; }

    /// <summary>Zero for a committed exchange, otherwise the original localized rejection.</summary>
    public int result
    { get; set; }
}

/// <summary>Projects existing forge reservations onto original Home actors, navigation and counter effects.</summary>
public sealed class HomeEquipmentPurchaseRuntime
{
    /// <summary>Actual route and arrival clock installed for one accepted reservation.</summary>
    private sealed class CounterRoute
    {
        /// <summary>Exact reservation that installed this route.</summary>
        public string purchaseId;

        /// <summary>Existing logical buyer actor.</summary>
        public int actorId;

        /// <summary>Reachable endpoint returned by original navigation.</summary>
        public Vector3 destination;

        /// <summary>Whether this actor has actually reached that endpoint.</summary>
        public bool arrived;

        /// <summary>Elapsed original presentation time after actual arrival.</summary>
        public float arrivedSeconds;
    }

    /// <summary>Ready native Home scene with original counter bindings.</summary>
    private readonly HomeScene scene;

    /// <summary>Existing tax route owner, retired before a counter route is installed.</summary>
    private readonly HomeTaxRuntime tax;

    /// <summary>Only routes installed by this scene attachment.</summary>
    private readonly Dictionary<int, CounterRoute> routes = new Dictionary<int, CounterRoute>();

    /// <summary>Attaches original counter movement to the existing Home lifecycle.</summary>
    /// <param name="context">Existing native Home scene.</param>
    /// <param name="taxRoutes">Existing tax route owner.</param>
    public HomeEquipmentPurchaseRuntime(HomeScene context, HomeTaxRuntime taxRoutes)
    {
        scene = context;
        tax = taxRoutes;
    }

    /// <summary>Interrupts unfinished map actions before the existing dispatch owner processes world routes.</summary>
    /// <param name="home">Current authoritative village and actors.</param>
    public void Recall(HomeEntity home)
    {
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var orders = forge.CapturePurchases();
        RetireRoutes(home, orders);

        if (orders.Length == 0)
            return;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var pendingTaxes = home.village.CaptureBusyHeroes();
        foreach (var order in orders)
        {
            var hero = home.village.heroes.Find(order.heroId);
            if (!order.committed && (!hero || hero.health <= 0
                || home.village.IsGraveyardVisiting(order.heroId)))
            {
                if (routes.ContainsKey(order.heroId))
                    Remove(home, order.heroId);
                Fail(forge, order, Config.Excel.TEXT_BLACKSMITH_BUSY);

                continue;
            }

            if (!order.committed && routes.ContainsKey(order.heroId)
                && (System.Array.IndexOf(pendingTaxes, order.heroId) >= 0
                    || home.village.IsInnServing(order.heroId)
                    || home.village.IsHospitalServing(order.heroId)))
                Remove(home, order.heroId);

            if (!order.committed)
                home.village.RecallEquipmentBuyer(explore, order.heroId);
        }
    }

    /// <summary>Moves a free buyer to the original counter and commits only after real arrival.</summary>
    /// <param name="home">Current single village and actor owner.</param>
    /// <param name="elapsed">Actual Home simulation interval.</param>
    public void Tick(HomeEntity home, float elapsed)
    {
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var orders = forge.CapturePurchases();
        RetireRoutes(home, orders);

        if (orders.Length == 0)
            return;

        if (scene.IsGatheringPresented() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var setting = Config.Excel.blacksmithSettingConfig[60002];
        var pendingTaxes = home.village.CaptureBusyHeroes();
        foreach (var order in orders)
        {
            var recipe = Config.Excel.blacksmithRecipeConfig[order.recipeId];
            if (!routes.TryGetValue(order.heroId, out var route))
            {
                if (home.village.IsDispatched(order.heroId)
                    || System.Array.IndexOf(pendingTaxes, order.heroId) >= 0
                    || tax.HasRoute(order.heroId))
                    continue;

                if (home.village.IsInnServing(order.heroId)
                    || home.village.IsHospitalServing(order.heroId))
                    continue;

                int actorId = order.heroId == home.village.configuration.HeroID
                    ? home.village.configuration.ActorID : Config.Excel.recruitHeroConfig[order.heroId].ActorID;
                var actor = home.FindActor(actorId);
                var view = scene.GetPurchaseView();
                var corners = actor ? scene.CalculateEquipmentCounterRoute(actor.position, recipe.Slot)
                    : System.Array.Empty<Vector3>();
                if (!actor || !view || corners.Length == 0 || !actor.FollowRoute(corners, setting.PurchaseMoveSpeed,
                    Config.Excel.exploreDispatchSettingConfig[1].WorldHeroMoveSpeed))
                {
                    Fail(forge, order, Config.Excel.TEXT_BLACKSMITH_COUNTER_UNAVAILABLE);
                    continue;
                }

                route = new CounterRoute
                {
                    purchaseId = order.purchaseId,
                    actorId = actorId,
                    destination = corners[corners.Length - 1]
                };

                routes.Add(order.heroId, route);
            }

            var buyer = home.FindActor(route.actorId);
            var counter = scene.GetPurchaseView();
            if (!buyer || !counter || buyer.phase == ActorPhase.Stopped
                || (buyer.phase == ActorPhase.Waiting && (buyer.position - route.destination).sqrMagnitude >= .04f)
                || (route.arrived && buyer.phase != ActorPhase.Waiting))
            {
                Remove(home, order.heroId);
                if (order.committed)
                {
                    forge.CancelPurchase(order.purchaseId);
                    XPluginUtility.FireEvent(new HomeVillageChanged());
                }
                else
                    Fail(forge, order, Config.Excel.TEXT_BLACKSMITH_COUNTER_UNAVAILABLE);

                continue;
            }

            var title = scene.GetEquipmentTitle(recipe.BuildingID);
            if (!route.arrived && buyer.phase == ActorPhase.Waiting
                && (buyer.position - route.destination).sqrMagnitude < .04f)
            {
                route.arrived = true;
                buyer.Face(title);
            }
            else if (route.arrived)
                route.arrivedSeconds += elapsed;

            counter.Present(order.heroId, buyer.position, !route.arrived,
                route.arrivedSeconds, order.price, recipe.Slot, title);
            if (!route.arrived)
                continue;

            if (!order.committed && route.arrivedSeconds >= setting.PurchaseCommitSeconds)
            {
                var before = forge.CaptureAttributes(home.village, order.heroId);
                bool battleOccupied = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
                int result = home.village.CompleteEquipmentPurchase(forge, order.purchaseId, battleOccupied);
                if (result != 0)
                {
                    Fail(forge, order, result);
                    Remove(home, order.heroId);
                    continue;
                }

                var after = forge.CaptureAttributes(home.village, order.heroId);
                counter.Complete(order.heroId, order.recipeId, before, after);
                XPluginUtility.FireEvent(new BlacksmithPurchaseFinished
                {
                    purchaseId = order.purchaseId,
                    heroId = order.heroId,
                    result = 0
                });
            }

            if (route.arrivedSeconds >= setting.PurchaseCommitSeconds + setting.PurchaseWaitSeconds)
            {
                forge.CancelPurchase(order.purchaseId);
                Remove(home, order.heroId);
                XPluginUtility.FireEvent(new HomeVillageChanged());
            }
        }
    }

    /// <summary>Releases this scene's routes and effects before its actors are destroyed.</summary>
    /// <param name="home">Current actor owner.</param>
    public void Clear(HomeEntity home)
    {
        foreach (int heroId in routes.Keys.ToArray())
            Remove(home, heroId);

        if (scene.GetPurchaseView())
            scene.GetPurchaseView().Clear();
    }

    /// <summary>Stops counter routes absent from this pass's frozen order list.</summary>
    /// <param name="home">Current actor owner.</param>
    /// <param name="orders">Detached counter actions before synchronous callbacks.</param>
    private void RetireRoutes(HomeEntity home, BlacksmithPurchase[] orders)
    {
        foreach (int heroId in routes.Keys.ToArray())
        {
            var route = routes[heroId];
            bool current = false;
            foreach (var order in orders)
            {
                if (order.heroId != heroId || order.purchaseId != route.purchaseId)
                    continue;

                current = true;
                break;
            }

            if (!current)
                Remove(home, heroId);
        }
    }

    /// <summary>Stops only a route still held by this counter action.</summary>
    /// <param name="home">Current actor owner.</param>
    /// <param name="heroId">Hero whose action has been retired.</param>
    private void Remove(HomeEntity home, int heroId)
    {
        var route = routes[heroId];
        var actor = home.FindActor(route.actorId);
        if (actor && !route.arrived && actor.phase == ActorPhase.Moving)
            actor.FollowRoute(new[] { actor.position });

        routes.Remove(heroId);
        if (scene.GetPurchaseView())
            scene.GetPurchaseView().Remove(heroId);
    }

    /// <summary>Releases an uncommitted order and reports its original rejection.</summary>
    /// <param name="forge">Existing reservation owner.</param>
    /// <param name="order">Exact accepted reservation.</param>
    /// <param name="result">Localized business rejection.</param>
    private static void Fail(BlacksmithEntity forge, BlacksmithPurchase order, int result)
    {
        forge.CancelPurchase(order.purchaseId);
        XPluginUtility.FireEvent(new BlacksmithPurchaseFinished
        {
            purchaseId = order.purchaseId,
            heroId = order.heroId,
            result = result
        });
    }
}
