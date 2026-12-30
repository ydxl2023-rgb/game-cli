using System;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using UnityEngine;

/// <summary>Move the visiting buyer on Home navigation between committed business milestones.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Server request for the current buyer.</summary>
    internal Action<MailAction> customerAction;

    /// <summary>Visit carried by mail and movement requests.</summary>
    internal int visitSerial => visit?.serial ?? 0;

    /// <summary>Last acknowledged visit.</summary>
    private VillageOrder visit;

    /// <summary>Current route from the shared Home grid.</summary>
    private GridPath buyerPath;

    /// <summary>Next waypoint in the buyer route.</summary>
    private int buyerStep;

    /// <summary>Ground point in the fixed simulation.</summary>
    private F64Vector3D buyerPoint;

    /// <summary>Pause for item flights and network retries.</summary>
    private f64 buyerPause;

    /// <summary>Retry interval for a receipt awaiting acknowledgement.</summary>
    private f64 millRetry;

    /// <summary>Latest visit checked against the village calendar.</summary>
    private int checkedVisit;

    /// <summary>True once when a previously completed visit can be renewed.</summary>
    internal bool VisitDue()
    {
        if (visit == null || visit.stage != CustomerStage.Away || visit.serial == checkedVisit
            || displayWorld.worldTime.totalMinutes < visit.nextVisit)
            return false;

        checkedVisit = visit.serial;

        return true;
    }

    /// <summary>Rebuild a route from its previous stop without replaying paid effects.</summary>
    /// <param name="order">Current buyer and uncollected receipts.</param>
    /// <param name="collectedGold">Payment credited to the chief by this reply.</param>
    internal void ReceiveOrder(VillageOrder order, long collectedGold)
    {
        var previous = visit;
        visit = order;

        if (order.millGold == 0)
            presentation.millGoldReady = false;

        if (collectedGold > 0)
            presentation.CollectMillGold(chiefGround);

        if (previous?.serial == order.serial && previous.stage == order.stage)
            return;

        bool resume = previous?.serial != order.serial;
        buyerPath = null;
        buyerPause = f64.Zero;
        if (resume)
        {
            presentation.SelectBuyer(order.letter);
            var start = presentation.BuyerStart(order);
            buyerPoint = F64Vector3D.FromFloat(start.x, 0f, start.z);
        }

        presentation.ChangeOrder(order, resume);
        if (!resume && order.stage != CustomerStage.Waiting)
            buyerPause = ToFixed(order.stage == CustomerStage.Stocked ? 1.3f : 0.85f);
    }

    /// <summary>Advance after the simulation batch when the map is safe to query.</summary>
    private void AdvanceCustomer(f64 elapsed)
    {
        if (visit == null)
            return;

        if (visit.millGold > 0)
        {
            presentation.millGoldReady = logic.millOperational && presentation.lumberMill.unlocked;
            millRetry -= elapsed;
            if (millRetry <= f64.Zero && presentation.millGoldReady && !presentation.payingCustomer
                && departure == null && !menuVisible && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && (IsNearFacility(Config.Excel.facilityConfig[presentation.tradeRoute.facilityId])
                    || presentation.IsBesideMill(logic.position)))
            {
                millRetry = f64.One;
                customerAction(MailAction.CollectMillGold);
            }
        }

        if (visit.stage == CustomerStage.Away)
            return;

        var goal = presentation.BuyerGoal(visit);
        var destination = F64Vector3D.FromFloat(goal.x, 0f, goal.z);
        if (visit.stage == CustomerStage.Waiting && buyerPoint == destination)
            return;

        buyerPause -= elapsed;
        if (buyerPause > f64.Zero)
            return;

        if (buyerPath == null)
        {
            buyerStep = 0;
            if (F64Vector3D.Distance(buyerPoint, destination) > ToFixed(0.05f)
                && !logic.TryGuestPath(buyerPoint, destination, out buyerPath))
            {
                buyerPause = f64.One;

                return;
            }
        }

        var speed = presentation.BuyerSpeed;
        var budget = elapsed * ToFixed(speed);
        while (buyerPath != null && buyerStep <= buyerPath.points.Count)
        {
            var next = buyerStep == buyerPath.points.Count ? destination : buyerPath.points[buyerStep];
            var distance = F64Vector3D.Distance(buyerPoint, next);
            if (distance > budget)
            {
                buyerPoint += (next - buyerPoint) * (budget / distance);
                presentation.MoveBuyer(new Vector3(buyerPoint.X.Float, 0f, buyerPoint.Z.Float), speed);

                return;
            }

            buyerPoint = next;
            budget -= distance;
            buyerStep++;
        }

        buyerPoint = destination;
        presentation.MoveBuyer(goal, 0f);
        if (visit.stage == CustomerStage.Waiting)
            return;

        buyerPause = f64.FromInt(2);
        customerAction(visit.stage switch
        {
            CustomerStage.Arriving => MailAction.PostOrder,
            CustomerStage.Stocked => MailAction.TakeOrder,
            CustomerStage.Carrying => MailAction.PayOrder,
            _ => MailAction.LeaveVillage
        });
    }
}
