using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Entity;
using Oathx.Pathfinder;
using UnityEngine;

/// <summary>Independent visitors share the village grid and settle through the mail session.</summary>
public sealed partial class HomeWorld
{
    internal Action<int, long> shopPayment;
    private readonly Dictionary<int, ShopVisit> shops = new Dictionary<int, ShopVisit>();

    /// <summary>Current activity of a visiting customer at a service counter.</summary>
    internal enum VisitPhase
    {
        Away,
        Arriving,
        Serving,
        Paying,
        Leaving
    }

    private sealed class ShopVisit
    {
        public TownBusiness shop;
        public long opening;
        public long retry;
        public VisitPhase phase;
        public F64Vector3D point;
        public GridPath path;
        public int index;
        public f64 service;
    }

    /// <summary>Open the report without starting a transaction or changing the active task.</summary>
    /// <param name="master">Current village balances.</param>
    /// <param name="page">Entry selected by the HUD or the stock objective.</param>
    /// <returns>Whether the report opened.</returns>
    internal bool ShowTownReport(MasterEntity master, UITownStock.Page page)
    {
        if (menuVisible || !presentation.OpenTownStock(master, page))
            return false;

        pendingFacility = 0;
        StopMove();

        return true;
    }

    internal void ReceiveShops(VillageMailResponse response)
    {
        foreach (var item in response.openings)
        {
            if (!shops.TryGetValue(item.id, out var visit))
            {
                var definition = Array.Find(presentation.tradeRoute.businesses, shop => shop.facilityId == item.id);
                visit = new ShopVisit { shop = definition };
                shops.Add(item.id, visit);
            }

            visit.opening = item.number;
            if (response.paidShop == item.id)
                presentation.ShowShopPayment(item.id);

            if (response.checkoutShop == item.id && visit.phase == VisitPhase.Paying)
                visit.phase = VisitPhase.Leaving;
        }
    }

    private void AdvanceShops(f64 elapsed)
    {
        var route = presentation.tradeRoute;
        var time = logic.clock.time;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        // Stocked orders have already been deducted, but remain on the pad until collected.
        var stock = presentation.lumberMill.unlocked ? master.GetResourceValue(Config.Excel.RESOURCE_WOOD) : 0;
        if (visit?.stage == CustomerStage.Stocked)
            stock += visit.units;

        presentation.SetTimberStock(stock);

        foreach (var visit in shops.Values)
        {
            var shop = visit.shop;
            int id = shop.facilityId;
            var site = Config.Excel.facilityConfig[id];
            bool open = time.phase != WorldDayPhase.Night && master.IsFacilityUnlocked(id)
                && presentation.ClinicReady(id) && (courier == null || courier.facilityId != id);
            if (visit.phase == VisitPhase.Away)
            {
                if (!open || time.totalMinutes < visit.opening || time.totalMinutes < visit.retry
                    || time.hour * 60 + time.minute < shop.firstMinute
                    || shop.materialId > 0 && master.GetResourceValue(shop.materialId) < 1)
                    continue;

                visit.point = F64Vector3D.FromFloat(route.entryX, 0, route.entryZ);
                var target = F64Vector3D.FromFloat(site.X, 0, site.Z);
                var stop = logic.TaskApproach(target, ToFixed(site.Radius), true, visit.point);
                if (stop == visit.point || !logic.TryGuestPath(visit.point, stop, out visit.path))
                {
                    visit.retry = time.totalMinutes + 10;
                    continue;
                }

                visit.phase = VisitPhase.Arriving;
                visit.index = 0;
                presentation.MoveShopper(id, visit.point, 0);
            }

            if (visit.phase == VisitPhase.Paying)
                continue;

            if (!open && visit.phase != VisitPhase.Leaving)
            {
                visit.path = null;
                visit.phase = VisitPhase.Leaving;
            }

            if (visit.phase == VisitPhase.Serving)
            {
                visit.service -= elapsed;
                if (visit.service <= f64.Zero)
                {
                    visit.phase = VisitPhase.Paying;
                    shopPayment(id, visit.opening);
                }

                continue;
            }

            if (visit.path == null)
            {
                var exit = F64Vector3D.FromFloat(route.exitX, 0, route.exitZ);
                if (time.totalMinutes < visit.retry || !logic.TryGuestPath(visit.point, exit, out visit.path))
                {
                    if (time.totalMinutes >= visit.retry)
                        visit.retry = time.totalMinutes + 5;

                    continue;
                }

                visit.index = 0;
            }

            var budget = elapsed * ToFixed(route.walkSpeed);
            while (visit.index < visit.path.points.Count)
            {
                var next = visit.path.points[visit.index];
                var distance = F64Vector3D.Distance(visit.point, next);
                if (distance > budget)
                {
                    visit.point += (next - visit.point) * (budget / distance);
                    break;
                }

                visit.point = next;
                budget -= distance;
                visit.index++;
            }

            bool arrived = visit.index == visit.path.points.Count;
            presentation.MoveShopper(id, visit.point, arrived ? 0 : route.walkSpeed);
            if (!arrived)
                continue;

            visit.path = null;
            if (visit.phase == VisitPhase.Leaving)
            {
                presentation.HideShopper(id);
                visit.phase = VisitPhase.Away;
            }
            else
            {
                visit.phase = VisitPhase.Serving;
                visit.service = f64.FromInt(shop.serviceSeconds);
            }
        }
    }
}
