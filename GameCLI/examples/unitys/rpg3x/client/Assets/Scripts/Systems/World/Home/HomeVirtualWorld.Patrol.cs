using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Behavior;

/// <summary>Village duty for recruited heroes.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Walked route of the current village patrol leader, oldest sample first.</summary>
    private readonly List<F64Vector3D> patrolTrail = new List<F64Vector3D>();

    /// <summary>Recruit whose route the column is following.</summary>
    private int patrolLeader;

    /// <summary>Next unvisited stop shared across leader changes and combat interruptions.</summary>
    private int patrolIndex;

    /// <summary>Shared patrol speed, independent of combat properties.</summary>
    private f64 walkSpeed
    {
        get { return ((HomeVirtualWorldConfigure)configure).walkSpeed; }
    }

    /// <summary>Largest distance still to close at the next patrol stop.</summary>
    private f64 patrolGap;

    /// <summary>Distance along the route between consecutive guards.</summary>
    private static readonly f64 patrolSpacing = f64.Ratio(8, 5);

    /// <summary>Sample the actual walk so the column follows bends around buildings.</summary>
    /// <param name="id">First available recruit in actor order.</param>
    private void RecordPatrol(int id)
    {
        var point = GetActorPosition(id);
        if (id != patrolLeader)
        {
            patrolTrail.Clear();
            monsterControls[id].patrolRank = -1;
            patrolLeader = id;
            patrolGap = f64.Zero;
        }

        int count = patrolTrail.Count;
        if (count > 0 && F64Vector3D.Distance(point, patrolTrail[count - 1]) < f64.Ratio(1, 4))
            return;

        patrolTrail.Add(point);
        if (patrolTrail.Count > 8 * defenders.Count)
            patrolTrail.RemoveAt(0);
    }

    /// <summary>Walk backwards along the trail to find a guard's place in line.</summary>
    /// <param name="rank">Number of guards in front.</param>
    /// <returns>Desired position, limited to the route already walked.</returns>
    private F64Vector3D PatrolSlot(int rank)
    {
        var remaining = patrolSpacing * f64.FromInt(rank);
        var point = GetActorPosition(patrolLeader);
        for (int i = patrolTrail.Count - 1; i >= 0; i--)
        {
            var previous = patrolTrail[i];
            var length = F64Vector3D.Distance(point, previous);
            if (length >= remaining)
                return point + (previous - point) * (remaining / length);

            remaining -= length;
            point = previous;
        }

        return point;
    }

    /// <summary>Higher priority calls can interrupt an existing response.</summary>
    private enum AssistPriority
    {
        Building,
        Defender,
        Leader
    }

    /// <summary>Notify available village guards after a confirmed hostile hit.</summary>
    /// <param name="source">Hostile actor that dealt damage.</param>
    /// <param name="target">Surviving party member or unlocked patrol building.</param>
    private void AlertDefenders(IActor source, IActor target)
    {
        if (IsExpeditionActor(source) || IsExpeditionActor(target))
            return;

        AssistPriority priority;
        if (target == actor)
            priority = AssistPriority.Leader;
        else if (target is BuildingActor)
        {
            var setting = (HomeVirtualWorldConfigure)configure;
            if (target.actorId != setting.invasionBuildingId
                && !setting.patrolPosts.Any(post => post.buildingId == target.actorId && IsFacilityUnlocked(post.facilityId)))
                return;

            priority = AssistPriority.Building;
        }
        else if (defenders.ContainsValue(target.actorId))
            priority = AssistPriority.Defender;
        else
            return;

        foreach (int id in defenders.Values)
        {
            if (id != target.actorId && !deadActors.Contains(id) && monsterControls.TryGetValue(id, out var control)
                && control.onDuty && control.candidate.assistEnabled)
                control.Respond(source, target, priority);
        }
    }

    private sealed partial class MonsterControl
    {
        /// <summary>Only the idle guard branch requests a place in the next navigation step.</summary>
        public bool patrolRequested;

        /// <summary>First assignment before the regular NPC patrol circuit.</summary>
        public F64Vector3D? firstPost;

        /// <summary>Previous place in the column, or -1 when off patrol.</summary>
        public int patrolRank = -1;

        /// <summary>Recruited heroes can patrol while stationed in the village.</summary>
        public bool isDefender;

        /// <summary>Only recruits currently in the village may respond.</summary>
        public bool onDuty
        {
            get { return isDefender && !world.IsExpeditionActor(owner); }
        }

        /// <summary>Priority enemy until the alarm expires.</summary>
        private IActor attacker;

        /// <summary>Only a confirmed hit on a different hero requests an interception.</summary>
        private bool rescuePending;

        /// <summary>Hero or building protected by the current response.</summary>
        private IActor protectedActor;

        /// <summary>Priority of the current call.</summary>
        private AssistPriority priority;

        /// <summary>Simulation tick at which an unconfirmed alarm expires.</summary>
        private long alarmExpiry;

        /// <summary>Finish a forced return even when the leader disengages on the way.</summary>
        private bool regrouping;

        /// <summary>Next village threat scan in simulation ticks.</summary>
        private long nextScan;

        /// <summary>Discard movement orders on expedition transfer or alarm changes.</summary>
        public void ResetGuard()
        {
            patrolRequested = false;
            patrolRank = -1;
            regrouping = false;
            nextScan = 0;
            rescuePending = false;
            attacker = null;
            protectedActor = null;
            entryTarget = null;
            entryRetry = f64.Zero;
            repath = f64.Zero;
            goal = null;
        }

        /// <summary>End the response when either participant dies, leaves Home or times out.</summary>
        private bool activeAlarm => attacker != null && world.currentTick < alarmExpiry
            && !world.IsExpeditionActor(protectedActor) && !world.IsExpeditionActor(attacker)
            && protectedActor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
            && world.TryFindActor(attacker.actorId, out var current) && current == attacker
            && attacker.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;

        /// <summary>Keep the first equal-priority target and refresh confirmed repeated hits.</summary>
        /// <param name="source">Enemy to intercept.</param>
        /// <param name="target">Ally or building under attack.</param>
        /// <param name="request">Priority of this call.</param>
        public void Respond(IActor source, IActor target, AssistPriority request)
        {
            if (NeedsRecovery() || regrouping)
                return;

            if (request == AssistPriority.Defender)
            {
                var offset = world.GetActorPosition(owner.actorId) - world.GetActorPosition(target.actorId);
                if (offset.X * offset.X + offset.Z * offset.Z > candidate.assistRadius * candidate.assistRadius)
                    return;
            }

            if (activeAlarm && (request < priority || request == priority && attacker != source))
                return;

            if (attacker != source)
            {
                Stop();
                ResetGuard();
                if (owner.currentSkillExecution == null)
                    owner.input.Reset();

                attacker = source;
            }

            rescuePending = target is MasterActor && target != owner && owner.TryGetSkill(interveneId, out _);
            protectedActor = target;
            priority = request;
            alarmExpiry = world.currentTick + f64.CeilToInt(candidate.assistDuration / world.deltaTime);
        }

        /// <summary>Guards already selected their skill during the patrol decision.</summary>
        /// <returns>Whether the combat branch has a valid selection.</returns>
        public bool SelectForCombat()
        {
            return onDuty ? world.monsterTargets.ContainsKey(owner.actorId) : Select();
        }

        /// <summary>Only the head chooses posts. Other guards return to their trail position.</summary>
        /// <param name="rank">Index among idle village guards.</param>
        public void March(int rank)
        {
            if (patrolRank != rank)
            {
                Stop();
                entryTarget = null;
                entryRetry = f64.Zero;
                patrolRank = rank;
            }

            var position = world.GetActorPosition(owner.actorId);
            if (rank > 0)
            {
                var slot = world.PatrolSlot(rank);
                var distance = F64Vector3D.Distance(position, slot);
                world.patrolGap = f64.Max(world.patrolGap, distance);
                FollowTrail(position, slot, distance);

                return;
            }

            if (entryTarget.HasValue && F64Vector3D.Distance(position, entryTarget.Value) <= f64.One)
            {
                Stop();
                entryTarget = null;
                var posts = ((HomeVirtualWorldConfigure)world.configure).patrolPosts;
                world.patrolIndex = (world.patrolIndex + 1) % posts.Length;
                entryRetry = f64.Clamp(world.patrolGap / world.walkSpeed, f64.FromInt(2), f64.FromInt(8));
            }

            world.patrolGap = f64.Zero;
            if (entryRetry <= f64.Zero)
                Patrol(position);
        }

        /// <summary>Keep companions in the same encounter as their living leader.</summary>
        private bool withLeader
        {
            get
            {
                return isDefender && !world.deadActors.Contains(world.actorId)
                    && world.IsExpeditionActor(owner) == world.IsExpeditionActor(world.actor)
                    && (world.InCombat(world.actor) || world.IsExpeditionActor(owner));
            }
        }

        /// <summary>Use the original outer leash and the profession's inner follow radius.</summary>
        private bool BeyondLeash()
        {
            if (!withLeader)
                return false;

            var radius = ((HomeVirtualWorldConfigure)world.configure).detectionRadius * f64.FromInt(2);

            return Distance(world.actor) > radius * radius;
        }

        /// <summary>Refresh a moving destination without restarting an unchanged route every tick.</summary>
        private void ApproachPoint(F64Vector3D position, F64Vector3D destination)
        {
            if (entryRetry > f64.Zero)
                return;

            entryRetry = f64.Ratio(1, 2);
            bool stalled = F64Vector3D.Distance(position, entryPosition) <= f64.Ratio(1, 4);
            entryPosition = position;
            if (!stalled && entryTarget.HasValue && world.navigation.HasDestination(owner.actorId)
                && F64Vector3D.Distance(entryTarget.Value, destination) <= f64.One)
                return;

            if (world.navigation.TrySetDestination(owner.actorId, destination)
                || (TryFindEntry(position, destination, out var nearby)
                    && world.navigation.TrySetDestination(owner.actorId, nearby)))
                entryTarget = destination;
        }

        /// <summary>Reserve separate approach directions around the leader without using random offsets.</summary>
        private void FollowLeader(F64Vector3D position)
        {
            if (entryRetry > f64.Zero)
                return;

            var center = world.position;
            var offset = f64.Min(world.map.cellSize, candidate.followRadius / f64.FromInt(2));
            var point = center + new F64Vector3D((owner.actorId & 1) == 0 ? offset : -offset,
                f64.Zero, (owner.actorId & 2) == 0 ? offset : -offset);
            ApproachPoint(position, world.navigation.IsBlocked(point) ? center : point);
        }

        /// <summary>Rejoin the leader before selecting another skill or resuming patrol.</summary>
        private bool Regroup(f64 deltaTime)
        {
            if (!regrouping && !BeyondLeash())
                return false;

            if (!regrouping)
            {
                Stop();
                ResetGuard();
                world.monsterTargets.Remove(owner.actorId);
                regrouping = true;
            }

            var radius = f64.Max(candidate.followRadius, world.map.cellSize);
            if (world.deadActors.Contains(world.actorId) || Distance(world.actor) <= radius * radius)
            {
                Stop();
                ResetGuard();

                return false;
            }

            entryRetry -= deltaTime;
            FollowLeader(world.GetActorPosition(owner.actorId));

            return true;
        }

        /// <summary>Recognize contacts in the village without revealing distant spawn points.</summary>
        private bool ThreatensVillage(int id, HomeVirtualWorldConfigure setting)
        {
            if (world.monsterControls[id].hasEnteredVillage)
                return true;

            var point = world.GetActorPosition(id);
            var delta = point - setting.springCenter;
            if (delta.X * delta.X + delta.Z * delta.Z <= candidate.assistRadius * candidate.assistRadius)
                return true;

            foreach (var post in setting.patrolPosts)
            {
                if (!world.IsFacilityUnlocked(post.facilityId))
                    continue;

                delta = point - post.point;
                if (delta.X * delta.X + delta.Z * delta.Z <= candidate.detectionRadius * candidate.detectionRadius)
                    return true;
            }

            return false;
        }

        /// <summary>Find a live invader already threatening the village, including after revival.</summary>
        private void ScanVillage()
        {
            if (!candidate.assistEnabled || world.currentTick < nextScan || world.monsters.Count == 0)
                return;

            nextScan = world.currentTick + f64.CeilToInt(f64.Ratio(1, 2) / world.deltaTime);
            var setting = (HomeVirtualWorldConfigure)world.configure;
            var nearest = f64.Zero;
            foreach (int id in world.monsters.Keys)
            {
                if (world.deadActors.Contains(id))
                    continue;

                var enemy = world.FindActor(id);
                var distance = Distance(enemy);
                if (attacker != null && distance >= nearest)
                    continue;

                if (distance > candidate.detectionRadius * candidate.detectionRadius && !ThreatensVillage(id, setting))
                    continue;

                attacker = enemy;
                nearest = distance;
            }

            if (attacker == null)
                return;

            Stop();
            entryTarget = null;
            entryRetry = f64.Zero;
            protectedActor = owner;
            priority = AssistPriority.Building;
            alarmExpiry = nextScan + f64.CeilToInt(candidate.assistDuration / world.deltaTime);
        }

        /// <summary>Intercept the particular monster that injured another hero.</summary>
        /// <param name="skill">The owned interception skill.</param>
        /// <returns>Whether the response can reach its attacker this tick.</returns>
        private bool CanIntervene(out ActorSkill skill)
        {
            skill = null;
            if (!rescuePending || !activeAlarm || !onDuty || !world.monsters.ContainsKey(attacker.actorId)
                || !owner.TryGetSkill(interveneId, out var owned) || !(owned is ActorSkill reaction)
                || !reaction.autoCast || !reaction.isEnabled || reaction.remainingCooldown > f64.Zero
                || world.effects.HasStatus(owner, silenceStatus))
                return false;

            skill = reaction;
            var distance = Distance(attacker);

            return distance >= skill.minDistance * skill.minDistance
                && distance <= skill.maxDistance * skill.maxDistance;
        }

        /// <summary>Let a ready charge intercept the alarm target before entering normal attack range.</summary>
        /// <returns>Whether the guard can select a skill against the attacker.</returns>
        private bool CanEngageAttacker()
        {
            if (CanIntervene(out _) || world.IsWithinDetection(owner, attacker))
                return true;

            return owner.TryGetSkill(chargeSkillId, out var skill) && skill is ActorSkill charge
                && charge.isEnabled && charge.autoCast
                && charge.remainingCooldown <= f64.Zero && !world.InCombat(owner)
                && world.IsWithinDetection(owner, attacker, charge);
        }

        /// <summary>Interrupt patrol for defense or normal combat and resume after contact.</summary>
        /// <param name="deltaTime">Simulation step.</param>
        /// <returns>Success hands movement back to the shared skill and pursuit branch.</returns>
        private BehaviorStatus Guard(f64 deltaTime)
        {
            bool engaged = withLeader;
            if (attacker != null && (!activeAlarm || engaged && !CanEngageAttacker()))
            {
                Stop();
                ResetGuard();
            }

            var position = world.GetActorPosition(owner.actorId);
            entryRetry -= deltaTime;

            if (firstPost.HasValue && !engaged && attacker == null)
            {
                if (F64Vector3D.Distance(position, firstPost.Value) <= world.map.cellSize)
                {
                    Stop();
                    firstPost = null;
                    entryTarget = null;
                    entryRetry = f64.Zero;
                }
                else if (!owner.enemies.Any(enemy => enemy.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                        && world.IsWithinDetection(owner, enemy)))
                {
                    ApproachPoint(position, firstPost.Value);

                    return BehaviorStatus.Running;
                }
            }

            if (attacker == null && !engaged)
                ScanVillage();

            if (attacker != null && !CanEngageAttacker())
            {
                ApproachPoint(position, world.GetActorPosition(attacker.actorId));

                return BehaviorStatus.Running;
            }

            if (Select() || attacker != null || owner.enemies.Any(enemy =>
                enemy.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero && world.IsWithinDetection(owner, enemy)))
            {
                if (entryTarget.HasValue)
                {
                    Stop();
                    entryTarget = null;
                    entryRetry = f64.Zero;
                }

                return BehaviorStatus.Success;
            }

            if (engaged)
            {
                if (Distance(world.actor) > candidate.followRadius * candidate.followRadius)
                    FollowLeader(position);
                else if (entryTarget.HasValue)
                {
                    Stop();
                    entryTarget = null;
                }

                return BehaviorStatus.Running;
            }

            patrolRequested = true;

            return BehaviorStatus.Running;
        }

        /// <summary>Use pathfinding to rejoin from afar and take short collision-checked steps in line.</summary>
        /// <param name="position">Current guard position.</param>
        /// <param name="slot">Point on the leader's route.</param>
        /// <param name="distance">Remaining distance to the slot.</param>
        private void FollowTrail(F64Vector3D position, F64Vector3D slot, f64 distance)
        {
            if (distance > patrolSpacing)
            {
                ApproachPoint(position, slot);

                return;
            }

            if (entryTarget.HasValue)
            {
                Stop();
                entryTarget = null;
                entryRetry = f64.Zero;
            }

            if (distance <= f64.Ratio(1, 100))
                return;

            var step = f64.Min(world.deltaTime, distance / world.walkSpeed);
            if (!world.navigation.MoveAgent(owner.actorId, slot - position, step))
                ApproachPoint(position, slot);
        }

        /// <summary>Skip locked, destroyed and unreachable posts and abandon a stalled leg.</summary>
        /// <param name="position">Current guard position.</param>
        private void Patrol(F64Vector3D position)
        {
            entryRetry = f64.FromInt(2);
            bool advancing = F64Vector3D.Distance(position, entryPosition) > f64.Ratio(1, 4);
            entryPosition = position;
            if (entryTarget.HasValue && advancing && world.navigation.HasDestination(owner.actorId))
                return;

            Stop();
            var posts = ((HomeVirtualWorldConfigure)world.configure).patrolPosts;
            if (entryTarget.HasValue)
            {
                entryTarget = null;
                world.patrolIndex = (world.patrolIndex + 1) % posts.Length;
            }

            for (int index = 0; index < posts.Length; index++)
            {
                var post = posts[world.patrolIndex];
                if (world.IsFacilityUnlocked(post.facilityId) && !world.deadActors.Contains(post.buildingId)
                    && F64Vector3D.Distance(position, post.point) > f64.FromInt(2)
                    && TryFindEntry(position, post.point, out var point, 1)
                    && world.navigation.TrySetDestination(owner.actorId, point))
                {
                    entryTarget = point;

                    break;
                }

                world.patrolIndex = (world.patrolIndex + 1) % posts.Length;
            }
        }
    }
}
