using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using UnityEngine;

/// <summary>Present mounted visitors without spawning combat actors or changing the navigation grid.</summary>
public sealed partial class HomeDisplayWorld
{
    private readonly Dictionary<string, GameObject> taskTemplates = new Dictionary<string, GameObject>();
    private VisitorFlight flight;
    private readonly Dictionary<int, TaskAction> stationRoutes = new Dictionary<int, TaskAction>();
    private VisitorFlight hireFlight;

    /// <summary>Paid hires awaiting the common station shuttle, in receipt order.</summary>
    internal readonly Queue<int> pendingHires = new Queue<int>();

    /// <summary>Share station flight settings with story visitors, keeping their lifecycle independent.</summary>
    internal bool TryLandHire(TaskParameters contract, out Vector3 point)
    {
        point = default;
        if (hireFlight == null)
        {
            if (!stationRoutes.TryGetValue(contract.facilityId, out var route))
                route = stationRoutes.Values.First();

            if (!string.IsNullOrEmpty(contract.workerRole))
            {
                var worker = WorkerPassenger(contract);
                var mount = Object.Instantiate(taskTemplates[route.prefab], root.transform);
                hireFlight = new VisitorFlight(this, route, mount.transform, null, null, worker);
            }
            else
            {
                if (!TryGetView(actorId, out var chief))
                    return false;

                var station = Config.Excel.facilityConfig[contract.facilityId];
                var hero = ShapePool.GetSingleton().Rent(GetMonsterTemplate(contract.heroConfigId), root.transform);
                hero.SetPosition(new Vector3(station.X, station.Y, station.Z));
                hero.transform.gameObject.SetActive(true);

                var mount = Object.Instantiate(taskTemplates[route.prefab], root.transform);
                hireFlight = new VisitorFlight(this, route, mount.transform, hero, chief);
            }
        }

        if (!hireFlight.landed || hireFlight.released)
            return false;

        point = hireFlight.ReleaseHire();

        return true;
    }

    /// <summary>Finish the action only after the rider has reached the ground.</summary>
    internal bool TryLandVisitor(int id, TaskAction route)
    {
        if (flight == null)
        {
            if (!TryGetView(actorId, out var chief))
                return false;

            ShowVisitor(id);
            var mount = Object.Instantiate(taskTemplates[route.prefab], root.transform);
            flight = new VisitorFlight(this, route, mount.transform, patients[id], chief);
        }

        if (flight.released || flight.route != route || !flight.landed)
            return false;

        flight.released = true;
        if (route.target == "Master")
            FaceGuest(id);

        return true;
    }

    /// <summary>Restore the animated visitor if an interruption cancels the approach.</summary>
    internal void CancelFlight()
    {
        if (flight == null || flight.released)
            return;

        flight.Cancel();
        flight = null;
    }

    /// <summary>Seat the workplace model without moving its scene anchor or its delivery props.</summary>
    /// <param name="contract">Committed employment terms.</param>
    /// <returns>A temporary passenger for this trip.</returns>
    private Transform WorkerPassenger(TaskParameters contract)
    {
        Transform source;
        Vector3 point;
        if (contract.workerRole == "LumberMill")
        {
            source = lumberMill.worker;
            point = new Vector3(unloadingPoint.X.Float, 0f, unloadingPoint.Z.Float);
        }
        else if (contract.workerRole == "GoldMine")
        {
            source = goldMine.workerView;
            var mine = goldMine.minePoint;
            patientGrid.TryWorldToCell(mine, out int x, out int z);
            var cell = patientGrid.GetCenter(x, z);
            point = new Vector3(cell.X.Float, 0f, cell.Z.Float);
        }
        else
        {
            source = facilityNpcs[contract.facilityId].transform;
            point = source.position;
        }

        var passenger = Object.Instantiate(source, root.transform);
        passenger.localScale = source.lossyScale;
        passenger.position = point;
        passenger.gameObject.SetActive(true);

        return passenger;
    }

    /// <summary>Prefer the side leading back to the visitor's post, clear of the chief.</summary>
    private Vector3 LandingPoint(Vector3 chief, Vector3 post, float radius)
    {
        var right = Vector3.ProjectOnPlane(npcCamera.transform.right, Vector3.up).normalized;
        if (Vector3.Dot(post - chief, right) < 0f)
            right = -right;

        for (int i = 0; i < 12; i++)
        {
            int angle = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30;
            var target = chief + Quaternion.Euler(0f, angle, 0f) * right * radius;
            var sample = F64Vector3D.FromFloat(target.x, target.y, target.z);
            if (!patientGrid.TryWorldToCell(sample, out int x, out int z) || !patientGrid.IsWalkable(x, z))
                continue;

            var center = patientGrid.GetCenter(x, z);

            return new Vector3(center.X.Float, center.Y.Float, center.Z.Float);
        }

        return chief + right * 0.6f;
    }

    /// <summary>Approach, orbit, flare, dismount and return to the station.</summary>
    private sealed class VisitorFlight
    {
        private readonly HomeDisplayWorld display;
        internal readonly TaskAction route;
        internal bool released;
        private readonly Transform mount;
        private readonly Transform[] wings;
        private readonly Transform chief;
        private readonly ActorShape rider;

        /// <summary>Visible passenger, including workers without a combat shape.</summary>
        private readonly Transform passenger;
        private readonly Vector3 start;
        private readonly Vector3 saddle;
        private readonly Vector3 post;
        private readonly Vector3 approach;
        private Vector3 target;
        private Vector3 landing;
        private Vector3 trackedChief;
        private float time;

        public bool landed { get; private set; }

        /// <summary>Prepare one passenger on a station route.</summary>
        /// <param name="display">Village presentation.</param>
        /// <param name="route">Configured flight and dismount settings.</param>
        /// <param name="mount">Gryphon instance.</param>
        /// <param name="rider">Hero or story visitor.</param>
        /// <param name="chief">Moving destination for a hero flight.</param>
        /// <param name="worker">Workplace passenger placed at the fixed landing point.</param>
        public VisitorFlight(HomeDisplayWorld display, TaskAction route, Transform mount, ActorShape rider,
            Transform chief, Transform worker = null)
        {
            this.display = display;
            this.route = route;
            this.mount = mount;
            this.rider = rider;
            passenger = worker ? worker : rider.transform;
            this.chief = chief;
            wings = new[] { mount.Find("WingA"), mount.Find("WingB") };

            var station = Config.Excel.facilityConfig[route.stationId];
            start = new Vector3(station.X, station.Y + route.height, station.Z)
                - Quaternion.Euler(0f, station.Yaw, 0f) * Vector3.forward * route.behind;
            post = passenger.position;
            if (worker)
            {
                trackedChief = post;
                landing = target = post;
            }
            else
            {
                trackedChief = route.target == "Master" ? chief.position : display.ActionTarget(route);
                landing = target = display.LandingPoint(trackedChief, post, route.landingRadius);
            }
            approach = Vector3.ProjectOnPlane(landing - start, Vector3.up).normalized;
            if (approach == Vector3.zero)
                approach = mount.forward;
            saddle = SeatRider();
            Update(0f);
        }

        /// <summary>Follow a moving chief until final descent, then keep the feet planted.</summary>
        public bool Update(float deltaTime)
        {
            if (landed && !released)
                return false;

            time += deltaTime;
            float orbitSeconds = route.orbitSeconds * route.orbitCount;
            float arrival = route.seconds + orbitSeconds;
            float inbound = route.seconds * route.approachRatio;
            float glide = Mathf.Clamp01(time / inbound);
            float orbit = orbitSeconds == 0f ? 0f : Mathf.Clamp01((time - inbound) / orbitSeconds);
            float descent = Mathf.Clamp01((time - inbound - orbitSeconds) / (route.seconds - inbound));
            float jump = Mathf.Clamp01((time - arrival) / route.dismountSeconds);
            float exit = released ? Mathf.Clamp01((time - arrival - route.dismountSeconds) / route.returnSeconds) : 0f;
            if (exit >= 1f || released && !route.returnToStation)
            {
                Object.Destroy(mount.gameObject);

                return true;
            }

            if (chief && route.target == "Master" && descent < 1f
                && (chief.position - trackedChief).sqrMagnitude > 0.36f)
            {
                trackedChief = chief.position;
                target = display.LandingPoint(trackedChief, post, route.landingRadius);
            }

            landing = Vector3.Lerp(landing, target, 1f - Mathf.Exp(-12f * deltaTime));
            var outward = Vector3.ProjectOnPlane(target - trackedChief, Vector3.up).normalized;
            if (outward == Vector3.zero)
                outward = -approach;

            var ground = landing + outward * route.dismountDistance;
            var bank = Vector3.Cross(Vector3.up, approach);
            float brake = Mathf.Clamp01((orbit - 0.8f) * 5f);
            float revolution = (orbit - 0.1f * brake * brake) / 0.9f;
            var yaw = Quaternion.AngleAxis(360f * route.orbitCount * revolution, Vector3.up);
            var rim = landing - yaw * bank * (route.orbitCount > 0 ? route.orbitRadius : 0f);
            rim.y += route.orbitCount > 0 ? route.orbitHeight : route.height;

            float flare = Mathf.SmoothStep(0f, 1f, descent);
            float cycle = Mathf.Sin(time * route.wingRate);
            var position = Vector3.Lerp(start, landing, glide * (1.5f - 0.5f * glide))
                + (rim - landing) * Mathf.SmoothStep(0f, 1f, glide);
            position.y = Mathf.Lerp(start.y, rim.y, Mathf.SmoothStep(0f, 1f, glide));
            position = Vector3.Lerp(position, ground, flare);
            position.y += (1f - flare) * cycle * 0.09f;

            float lean = route.orbitCount == 0 ? 0f : Mathf.SmoothStep(0f, 1f, (glide - 0.85f) / 0.15f) * (1f - brake);
            var facing = Quaternion.LookRotation(-outward);
            var rotation = yaw * Quaternion.LookRotation(approach)
                * Quaternion.Euler(9f * Mathf.Sin(glide * Mathf.PI), 0f, -route.bankAngle * lean);
            rotation = Quaternion.Slerp(rotation, facing, flare);

            if (exit > 0f)
            {
                float turn = Mathf.SmoothStep(0f, 1f, exit * 3f);
                position = Vector3.Lerp(ground, start, exit * exit) + outward * (Mathf.Sin(exit * Mathf.PI) * 2f);
                position.y = ground.y + Mathf.Sin(exit * Mathf.PI * 0.5f) * route.height;
                rotation = Quaternion.Slerp(facing, Quaternion.LookRotation(-approach), turn)
                    * Quaternion.Euler(-18f * (1f - turn), 0f, -22f * Mathf.Sin(turn * Mathf.PI));
                mount.localScale = Vector3.one * Mathf.Clamp01((1f - exit) * 5f);
            }

            mount.SetPositionAndRotation(position, rotation);
            float flap = 14f + cycle * Mathf.Lerp(route.wingAngle, 10f, flare * (1f - Mathf.Clamp01(exit * 10f)));
            foreach (var wing in wings)
            {
                if (!wing)
                    continue;

                wing.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sign(wing.localPosition.x) * flap);
            }

            if (!landed)
            {
                var seat = position + rotation * saddle;
                passenger.SetPositionAndRotation(Vector3.Lerp(seat, landing, jump)
                    + Vector3.up * (Mathf.Sin(jump * Mathf.PI) * route.jumpHeight), rotation);
                if (jump >= 1f)
                {
                    landed = true;
                    if (rider != null)
                    {
                        rider.EnableAnimator(true);
                        rider.ShowFootShadow(true);
                        rider.Play(ActorAnimationNames.idle);
                    }
                }
            }

            return false;
        }

        /// <summary>Hand off a landed hire and allow the gryphon to leave without a passenger.</summary>
        /// <returns>World point for the permanent actor.</returns>
        internal Vector3 ReleaseHire()
        {
            released = true;
            if (rider == null)
                Object.Destroy(passenger.gameObject);
            else
                ShapePool.GetSingleton().Release(rider);

            return landing;
        }

        /// <summary>Detach without issuing a delivery.</summary>
        internal void Cancel()
        {
            rider.transform.position = post;
            rider.EnableAnimator(true);
            rider.ShowFootShadow(true);
            rider.Play(ActorAnimationNames.idle);
            Object.Destroy(mount.gameObject);
        }

        /// <summary>Pose the visitor instance around the saddle without editing shared clips.</summary>
        private Vector3 SeatRider()
        {
            var animator = passenger.GetComponentInChildren<Animator>();
            animator.Update(0f);
            if (rider != null)
            {
                rider.EnableAnimator(false);
                rider.ShowFootShadow(false);
            }
            else
                animator.enabled = false;

            var bones = passenger.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => bones.First(bone => bone.name == name);
            var hips = bones.First(bone => bone.name == "pelvis" || bone.name == "Hips");
            bool workerRig = hips.name == "Hips";

            void Aim(Transform end, Vector3 direction)
            {
                var joint = end.parent;
                var current = end.position - joint.position;
                var rotation = Quaternion.FromToRotation(current, passenger.TransformDirection(direction));
                joint.rotation = rotation * joint.rotation;
            }

            foreach (var side in new[] { "_l", "_r" })
            {
                float sign = side == "_l" ? -1f : 1f;
                var foot = Bone(workerRig ? "Foot" + side.ToUpperInvariant() : "foot" + side);
                var hand = Bone(workerRig ? "Hand" + side.ToUpperInvariant() : "hand" + side);
                Aim(foot.parent, new Vector3(sign, -0.56f, 0.85f));
                Aim(foot, new Vector3(sign * 0.2f, -1f, -0.28f));
                Aim(hand.parent, new Vector3(sign * 0.32f, -1f, 0.68f));
                Aim(hand, new Vector3(-sign * route.jumpHeight, -0.2f, 1f));
            }

            var offset = Quaternion.Inverse(passenger.rotation) * (hips.position - passenger.position);

            return new Vector3(0f, 1.15f, -0.21f) - offset;
        }
    }
}
