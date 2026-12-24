using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Render;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Village trade stands and the single active visiting customer.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Trade route authored on the first purchase letter.</summary>
    internal TaskParameters tradeRoute { get; private set; }

    /// <summary>Log delivery target on the authored platform.</summary>
    internal Vector3 yard => timberYard.transform.position;

    /// <summary>Let the first payment icon land before the chief speaks.</summary>
    internal bool payingCustomer => saleTime > 5f - flightTime - 0.55f;

    /// <summary>Keep the player pickup position free while awaiting approval.</summary>
    private Vector3 postingPoint;

    /// <summary>Worker recruitment receipt.</summary>
    private int cashierHire;

    /// <summary>Gate facility definition.</summary>
    private Config.Facility cashier;

    /// <summary>Staffed desk geometry above the empty construction plot.</summary>
    private GameObject counterDesk;

    /// <summary>Platform by the mill.</summary>
    private GameObject timberYard;

    /// <summary>Reserved stock and carried goods.</summary>
    private GameObject[] consignments;

    /// <summary>Current trading visitor.</summary>
    private ActorShape buyer;
    private readonly Dictionary<int, ActorShape> buyers = new Dictionary<int, ActorShape>();
    private Dictionary<int, TaskParameters> routes;
    private TaskParameters buyerRoute;

    /// <summary>Roof marker for on-site payment.</summary>
    private SpriteRenderer salesCoin;

    /// <summary>Duration of the payment marker.</summary>
    private float saleTime;

    /// <summary>Load the customer once and reuse it for subsequent visits.</summary>
    private IEnumerator PrepareTrade(Scene scene, GridMap map)
    {
        postingPoint = mailboxDestination;
        var mailbox = F64Vector3D.FromFloat(postingPoint.x, 0f, postingPoint.z);
        if (map.TryWorldToCell(mailbox, out int x, out int z))
        {
            foreach (var delta in new[] { Vector2Int.right, Vector2Int.down, Vector2Int.left, Vector2Int.up })
            {
                if (!map.IsWalkable(x + delta.x, z + delta.y))
                    continue;

                var center = map.GetCenter(x + delta.x, z + delta.y);
                postingPoint = new Vector3(center.X.Float, 0f, center.Z.Float);

                break;
            }
        }

        routes = TaskParameters.Letters().Where(pair => pair.Value.customerId > 0).ToDictionary(pair => pair.Key, pair => pair.Value);
        tradeRoute = routes.Values.First(route => route.binding == "TimberMarket");
        var worker = TaskParameters.Worker("Cashier");
        cashierHire = worker.id;
        cashier = Config.Excel.facilityConfig.Values.Single(site => site.Function == "Cashier");
        var buildings = scene.GetRootGameObjects().Single(item => item.name == "HomeWorldGeometry")
            .transform.Find("Buildings");
        counterDesk = buildings.Find("Checkout/Desk").gameObject;
        farm = buildings.Find("Farm");
        timberYard = buildings.Find("TimberYard").gameObject;
        var pad = timberYard.GetComponent<Renderer>().bounds;
        var unload = new Vector3(tradeRoute.yardX, 0f, tradeRoute.yardZ);
        unloadingPoint = YardStop(map, pad, unload);
        var pickup = YardStop(map, pad, yard * 2f - unload);
        collectionPoint = new Vector3(pickup.X.Float, 0f, pickup.Z.Float);

        foreach (var shop in tradeRoute.businesses)
        {
            var guest = WorldEventConfiguration.BuildAvatar(shop.customerId);
            guest.attachments.Clear();
            guest.overrideController = Config.Excel.characterConfig[shop.customerId].OverrideController;
            guest.armed = false;
            guest.dissolve = null;
            yield return ActorShapeFactory.LoadAsync(guest, root.transform, shape =>
            {
                if (state != DisplayWorldState.Loading)
                    return false;

                shape.transform.name = "Shopper_" + shop.facilityId;
                shape.transform.gameObject.SetActive(false);
                shoppers.Add(shop.facilityId, shape);
                return true;
            }, Fail);
        }

        foreach (var id in routes.Values.Select(route => route.customerId).Distinct())
        {
            var appearance = WorldEventConfiguration.BuildAvatar(id);
            appearance.attachments.Clear();
            appearance.overrideController = Config.Excel.characterConfig[id].OverrideController;
            appearance.armed = false;
            appearance.dissolve = null;
            yield return ActorShapeFactory.LoadAsync(appearance, root.transform, shape =>
            {
                if (state != DisplayWorldState.Loading)
                    return false;

                buyers.Add(id, shape);
                shape.transform.name = "TimberCustomer_" + id;
                shape.transform.gameObject.SetActive(false);

                return true;
            }, Fail);
        }

        buyerRoute = tradeRoute;
        buyer = buyers[buyerRoute.customerId];
    }

    internal float BuyerSpeed => buyerRoute.walkSpeed;

    /// <summary>Choose the configured visitor before rebuilding its movement path.</summary>
    internal void SelectBuyer(VillageLetter letter)
    {
        buyer.transform.gameObject.SetActive(false);
        buyerRoute = routes.TryGetValue((int)letter, out var route) ? route : tradeRoute;
        buyer = buyers[buyerRoute.customerId];
    }

    /// <summary>Use the previous confirmed stop when re-entering Home.</summary>
    internal Vector3 BuyerStart(VillageOrder order)
    {
        if (order.stage == CustomerStage.Carrying || order.stage == CustomerStage.Paid)
            return order.stage == CustomerStage.Paid && order.counter ? checkoutPoint : collectionPoint;

        if (order.stage == CustomerStage.Waiting || order.stage == CustomerStage.Stocked
            || order.stage == CustomerStage.Declined)
            return collectionPoint;

        return new Vector3(buyerRoute.entryX, 0f, buyerRoute.entryZ);
    }

    /// <summary>Customer side of the village desk.</summary>
    private Vector3 checkoutPoint => new Vector3(cashier.X, 0f, cashier.Z - 2f);

    /// <summary>The worker and customer use opposite sides of the same delivery pad.</summary>
    internal F64Vector3D unloadingPoint { get; private set; }

    private Vector3 collectionPoint;

    /// <summary>Find a walkable cell outside the platform, leaving room for the visitor.</summary>
    private static F64Vector3D YardStop(GridMap map, Bounds pad, Vector3 side)
    {
        var center = pad.center;
        center.y = 0f;
        pad.center = center;
        var direction = (side - center).normalized;
        var target = center + direction * (pad.extents.magnitude + 0.35f);
        map.TryWorldToCell(F64Vector3D.FromFloat(center.x, 0f, center.z), out int x, out int z);
        int range = Mathf.CeilToInt((pad.extents.magnitude + 2f) / map.cellSize.Float);
        var best = float.MaxValue;
        var stop = F64Vector3D.Zero;

        for (int i = x - range; i <= x + range; i++)
        {
            for (int j = z - range; j <= z + range; j++)
            {
                if (!map.IsWalkable(i, j))
                    continue;

                var cell = map.GetCenter(i, j);
                var point = new Vector3(cell.X.Float, 0f, cell.Z.Float);
                float distance = (point - target).sqrMagnitude;
                if (distance >= best || pad.SqrDistance(point) < 0.6f * 0.6f
                    || Vector3.Dot(point - center, direction) <= 0f)
                    continue;

                best = distance;
                stop = cell;
            }
        }

        if (best == float.MaxValue)
            throw new System.InvalidOperationException("No walkable stop beside TimberYard.");

        return stop;
    }

    /// <summary>Determine the next stop from the committed transaction.</summary>
    internal Vector3 BuyerGoal(VillageOrder order)
    {
        if (order.stage == CustomerStage.Arriving)
            return postingPoint;

        if (order.stage == CustomerStage.Waiting || order.stage == CustomerStage.Stocked)
            return collectionPoint;

        if (order.stage == CustomerStage.Carrying)
            return order.counter ? checkoutPoint : collectionPoint;

        return new Vector3(buyerRoute.exitX, 0f, buyerRoute.exitZ);
    }

    /// <summary>Place the customer and play the walk loop only while travelling.</summary>
    internal void MoveBuyer(Vector3 point, float speed)
    {
        buyer.MoveVisitor(point, speed);
        if (speed == 0f && point == collectionPoint)
            buyer.SetEulerAngles(Quaternion.LookRotation(yard - point).eulerAngles);
    }

    /// <summary>Display only the stock committed to this customer.</summary>
    internal void ChangeOrder(VillageOrder order, bool resume)
    {
        buyer.transform.gameObject.SetActive(order.stage != CustomerStage.Away);
        if (resume)
            MoveBuyer(BuyerStart(order), 0f);

        if (consignments == null)
        {
            consignments = new GameObject[2];
            for (int i = 0; i < consignments.Length; i++)
                consignments[i] = Object.Instantiate(pickupHud.Delivery(Config.Excel.RESOURCE_WOOD).prefab,
                    root.transform, false);
        }

        bool loaded = order.stage == CustomerStage.Carrying || order.stage == CustomerStage.Paid;
        for (int i = 0; i < consignments.Length; i++)
        {
            var item = consignments[i];
            item.SetActive(i < order.units && (loaded || order.stage == CustomerStage.Stocked));
            item.transform.SetParent(loaded ? buyer.transform : timberYard.transform, false);
            item.transform.localPosition = loaded ? new Vector3(0f, 0.85f + i * 0.25f, -0.36f)
                : new Vector3(0f, 0.16f + i * 0.38f, 0f);
            item.transform.localScale = Vector3.one * (loaded ? 0.55f : 1f);
        }

        if (resume)
            return;

        var hand = buyer.transform.position + Vector3.up;
        if (order.stage == CustomerStage.Waiting)
            FlyItem(hand, sceneBindings.mailAnchor, false);
        else if (order.stage == CustomerStage.Carrying)
            FlyItem(yard + Vector3.up * 0.4f, hand, false, Config.Excel.RESOURCE_WOOD);
        else if (order.stage == CustomerStage.Paid)
        {
            var roof = facilityBounds[tradeRoute.facilityId];
            var destination = order.counter ? facilityNpcs[cashier.ID].transform.position + Vector3.up
                : lumberMill.unlocked ? new Vector3(roof.center.x, roof.max.y + 0.6f, roof.center.z)
                : yard + Vector3.up * 1.5f;
            FlyItem(hand, destination, false, 70001);
            if (!salesCoin)
            {
                salesCoin = new GameObject("SaleGold").AddComponent<SpriteRenderer>();
                salesCoin.transform.SetParent(root.transform, false);
                salesCoin.sprite = pickupHud.Delivery(70001).icon;
                salesCoin.transform.localScale = Vector3.one * (1.2f / salesCoin.sprite.bounds.size.x);
            }

            salesCoin.enabled = false;
            salesCoin.transform.position = destination + (order.counter ? Vector3.up * 1.2f : Vector3.zero);
            saleTime = 5f;
        }
    }
}
