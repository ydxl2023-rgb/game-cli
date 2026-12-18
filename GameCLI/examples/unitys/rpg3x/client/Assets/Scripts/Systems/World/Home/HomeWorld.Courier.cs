using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using UnityEngine;

/// <summary>Dispatch a noncombat attendant from a story objective.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Active delivery, including the walk back after the objective advances.</summary>
    private NpcCourier courier;

    /// <summary>Delay the inbox until a personal handoff finishes.</summary>
    internal bool directDelivery
    {
        get { return courier != null && courier.direct; }
    }

    /// <summary>Walk one grid route, then retrace only the traversed section.</summary>
    private sealed class NpcCourier
    {
        /// <summary>Sender position and idle orientation.</summary>
        private readonly Config.Facility home;

        /// <summary>Unique mail receipt.</summary>
        private readonly VillageLetter letter;

        /// <summary>World units per simulation second.</summary>
        private readonly f64 speed;

        /// <summary>Personal delivery radius.</summary>
        private readonly f64 radius;

        /// <summary>Route reused for the return trip.</summary>
        private GridPath route;

        /// <summary>Next route point.</summary>
        private int index;

        /// <summary>Current fixed-step position.</summary>
        private F64Vector3D point;

        /// <summary>Time until another path or delivery attempt.</summary>
        private f64 retry;

        /// <summary>Whether the attendant is heading home.</summary>
        private bool returning;

        /// <summary>Whether a receipt is pending.</summary>
        private bool sent;

        /// <summary>Facility without its attendant.</summary>
        internal int facilityId
        {
            get { return home.ID; }
        }

        /// <summary>Whether the chief intercepted this letter.</summary>
        internal bool direct
        { get; private set; }

        /// <summary>Read one configured delivery assignment.</summary>
        /// <param name="task">Active story letter.</param>
        internal NpcCourier(TaskParameters task)
        {
            home = Config.Excel.facilityConfig[task.facilityId];
            letter = (VillageLetter)task.letterId;
            speed = ToFixed(task.walkSpeed);
            radius = ToFixed(task.deliveryRadius);
            point = new F64Vector3D(ToFixed(home.X), ToFixed(home.Y), ToFixed(home.Z));
        }

        /// <summary>Advance through dispatch, handoff and return on completed world steps.</summary>
        /// <param name="world">Home session.</param>
        /// <param name="deltaTime">Elapsed simulation time.</param>
        /// <returns>Whether the sender is back at work.</returns>
        internal bool Advance(HomeWorld world, f64 deltaTime)
        {
            var display = world.presentation;
            var inbox = display.inbox;
            if (!inbox || !inbox.synchronized)
                return false;

            retry -= deltaTime;
            if (route == null)
            {
                if (inbox.HasLetter(letter))
                    return true;

                if (retry > f64.Zero || !display.ClinicReady(home.ID))
                    return false;

                var box = display.mailboxDestination;
                var goal = new F64Vector3D(ToFixed(box.x), ToFixed(box.y), ToFixed(box.z));
                if (!world.logic.TryGuestPath(point, goal, out var path))
                {
                    retry = f64.One;

                    return false;
                }

                route = path;
            }

            if (sent)
            {
                if (!inbox.HasLetter(letter))
                {
                    if (retry <= f64.Zero)
                    {
                        inbox.Deliver(letter, direct);
                        retry = f64.FromInt(2);
                    }

                    return false;
                }

                display.ShowDelivery(home.ID, direct);
                returning = true;
                sent = false;
                index--;
            }

            var remaining = speed * deltaTime;
            while (remaining > f64.Zero)
            {
                if (!returning)
                {
                    direct = F64Vector3D.Distance(point, world.logic.position) <= radius;
                    if (direct || index == route.points.Count)
                    {
                        display.MoveCourier(home.ID, new Vector3(point.X.Float, point.Y.Float, point.Z.Float), 0f);
                        sent = true;
                        retry = f64.FromInt(2);
                        inbox.Deliver(letter, direct);

                        return false;
                    }
                }

                var next = index < 0 ? new F64Vector3D(ToFixed(home.X), ToFixed(home.Y), ToFixed(home.Z))
                    : route.points[index];
                var distance = F64Vector3D.Distance(point, next);
                if (distance > remaining)
                {
                    point += (next - point) * (remaining / distance);
                    break;
                }

                if (index < 0)
                {
                    display.ReturnCourier(home);

                    return true;
                }

                point = next;
                remaining -= distance;
                index += returning ? -1 : 1;
            }

            display.MoveCourier(home.ID, new Vector3(point.X.Float, point.Y.Float, point.Z.Float), speed.Float);

            return false;
        }
    }
}
