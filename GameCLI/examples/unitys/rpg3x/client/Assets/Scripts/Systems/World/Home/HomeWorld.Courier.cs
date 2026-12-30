using System.Linq;
using Oathx.Entity;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using UnityEngine;

/// <summary>Dispatch a noncombat attendant from a story objective.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Active delivery, including the walk back after the objective advances.</summary>
    private NpcCourier courier;

    /// <summary>Send the request during logging without replacing the ignition objective.</summary>
    private void DispatchEarlyLetter(TaskData task)
    {
        if (objective == null || objective.earlyMailId == 0 || courier != null || !presentation.inbox
            || fireRules == null || task.taskId == fireRules.collectId && task.progress == 0)
            return;

        var letter = TaskParameters.Read(objective.earlyMailId);
        if (!presentation.inbox.HasLetter((VillageLetter)letter.letterId))
            courier = new NpcCourier(letter, presentation);
    }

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

        /// <summary>Whether the sender must walk to the post box.</summary>
        private readonly bool mailboxOnly;

        /// <summary>Recruited sender who uses the battle actor's normal navigation.</summary>
        private readonly int heroId;

        /// <summary>Applicant flying to a personal handoff before walking to the assigned post.</summary>
        private readonly int visitorId;

        /// <summary>Original position of the visiting applicant or attendant.</summary>
        private readonly F64Vector3D origin;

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

        /// <summary>Announce a missing product once before walking to the mailbox.</summary>
        private TaskParameters announcement;

        /// <summary>Whether the attendant is heading home.</summary>
        private bool returning;

        /// <summary>Whether a receipt is pending.</summary>
        private bool sent;

        /// <summary>Facility without its attendant.</summary>
        internal int facilityId
        {
            get { return home?.ID ?? 0; }
        }

        /// <summary>Whether the chief intercepted this letter.</summary>
        internal bool direct
        { get; private set; }

        /// <summary>Read one configured delivery assignment.</summary>
        /// <param name="task">Active story letter.</param>
        internal NpcCourier(TaskParameters task, HomeDisplayWorld display)
        {
            if (task.senderRecruitId > 0)
            {
                var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                heroId = master.GetHeros().Single(hero => hero.recruitTaskId == task.senderRecruitId).heroId;
            }
            else if (task.visitorTaskId > 0)
            {
                visitorId = task.visitorTaskId;
                var visitor = TaskParameters.Read(visitorId);
                origin = F64Vector3D.FromFloat(visitor.patientX, 0f, visitor.patientZ);
            }
            else
            {
                home = Config.Excel.facilityConfig[task.facilityId];
                if (task.materialId > 0 && !string.IsNullOrEmpty(task.speech))
                    announcement = task;
                origin = new F64Vector3D(ToFixed(home.X), ToFixed(home.Y), ToFixed(home.Z));
            }

            mailboxOnly = task.mailboxOnly;
            letter = (VillageLetter)task.letterId;
            speed = ToFixed(task.walkSpeed);
            radius = ToFixed(task.deliveryRadius);
            point = origin;
            if (visitorId > 0)
            {
                var position = display.PatientPosition(visitorId);
                point = F64Vector3D.FromFloat(position.x, position.y, position.z);
            }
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
            if (heroId != 0)
            {
                if (inbox.HasLetter(letter))
                {
                    if (sent)
                        display.ShowDelivery(new Vector3(point.X.Float, point.Y.Float, point.Z.Float), direct);

                    return true;
                }

                var box = display.mailboxDestination;
                var goal = F64Vector3D.FromFloat(box.x, box.y, box.z);
                if (retry <= f64.Zero && world.logic.DeliverRequest(heroId, goal, radius, out point, out bool personal))
                {
                    direct = personal;
                    sent = true;
                    retry = f64.FromInt(2);
                    inbox.Deliver(letter, direct);
                }

                return false;
            }

            if (route == null && !sent && !returning)
            {
                if (inbox.HasLetter(letter))
                    return true;

                if (retry > f64.Zero || home != null && !display.ClinicReady(home.ID))
                    return false;

                if (announcement != null)
                {
                    var product = TownProducts.current.products[announcement.materialId];
                    var text = CommonText.GetConfigured(announcement.speech).Replace("{product}", product.name);
                    display.ShowFacilitySpeech(home.ID, text);
                    retry = f64.FromInt(announcement.duration);
                    announcement = null;

                    return false;
                }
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

                display.ShowDelivery(new Vector3(point.X.Float, point.Y.Float, point.Z.Float), direct);
                if (route == null && point == origin)
                    return true;

                returning = true;
                retry = f64.Zero;
                sent = false;
                index--;
            }

            if (returning && route == null)
            {
                if (retry > f64.Zero)
                    return false;

                if (!world.logic.TryGuestPath(origin, point, out route))
                {
                    retry = f64.One;

                    return false;
                }

                index = route.points.Count - 1;
            }

            var remaining = speed * deltaTime;
            while (remaining > f64.Zero)
            {
                if (!returning)
                {
                    direct = !mailboxOnly && F64Vector3D.Distance(point, world.logic.position) <= radius;
                    if (!direct && route == null)
                    {
                        var box = display.mailboxDestination;
                        var goal = new F64Vector3D(ToFixed(box.x), ToFixed(box.y), ToFixed(box.z));
                        if (!world.logic.TryGuestPath(point, goal, out var path))
                        {
                            retry = f64.One;

                            return false;
                        }

                        route = path;
                    }

                    if (direct || index == route.points.Count)
                    {
                        if (route != null)
                            Move(display, 0f);

                        sent = true;
                        retry = f64.FromInt(2);
                        inbox.Deliver(letter, direct);

                        return false;
                    }
                }

                var next = index < 0 ? origin : route.points[index];
                var distance = F64Vector3D.Distance(point, next);
                if (distance > remaining)
                {
                    point += (next - point) * (remaining / distance);
                    break;
                }

                if (index < 0)
                {
                    if (home != null)
                        display.ReturnCourier(home);
                    else
                    {
                        point = origin;
                        Move(display, 0f);
                    }

                    return true;
                }

                point = next;
                remaining -= distance;
                index += returning ? -1 : 1;
            }

            Move(display, speed.Float);

            return false;
        }

        /// <summary>Move the sender without changing the hospital attendant's position.</summary>
        private void Move(HomeDisplayWorld display, float pace)
        {
            var location = new Vector3(point.X.Float, point.Y.Float, point.Z.Float);
            if (home != null)
                display.MoveCourier(home.ID, location, pace);
            else
                display.WalkVisitor(visitorId, location, pace);
        }
    }
}
