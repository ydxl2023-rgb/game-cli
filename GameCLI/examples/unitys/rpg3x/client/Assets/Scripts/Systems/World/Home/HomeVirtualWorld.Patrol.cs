using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Behavior;

/// <summary>Village duty for recruited heroes.</summary>
public sealed partial class HomeVirtualWorld
{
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
            var posts = ((HomeVirtualWorldConfigure)configure).patrolPosts;
            if (!posts.Any(post => post.buildingId == target.actorId && IsFacilityUnlocked(post.facilityId)))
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
        /// <summary>Next NPC in the circuit. Invaders have no patrol.</summary>
        public int patrolIndex = -1;

        /// <summary>Only recruits currently in the village may respond.</summary>
        public bool onDuty => patrolIndex >= 0 && !world.IsExpeditionActor(owner);

        /// <summary>Priority enemy until the alarm expires.</summary>
        private IActor attacker;

        /// <summary>Hero or building protected by the current response.</summary>
        private IActor protectedActor;

        /// <summary>Priority of the current call.</summary>
        private AssistPriority priority;

        /// <summary>Simulation tick at which an unconfirmed alarm expires.</summary>
        private long alarmExpiry;

        /// <summary>Discard movement orders on expedition transfer or alarm changes.</summary>
        public void ResetGuard()
        {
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

        /// <summary>Interrupt patrol for defense or normal combat and resume after contact.</summary>
        /// <param name="deltaTime">Simulation step.</param>
        /// <returns>Success hands movement back to the shared skill and pursuit branch.</returns>
        private BehaviorStatus Guard(f64 deltaTime)
        {
            if (attacker != null && !activeAlarm)
            {
                Stop();
                ResetGuard();
            }

            var position = world.GetActorPosition(owner.actorId);
            entryRetry -= deltaTime;
            if (attacker != null && !world.IsWithinDetection(owner, attacker))
            {
                if (entryRetry <= f64.Zero)
                {
                    var incident = world.GetActorPosition(attacker.actorId);
                    entryRetry = f64.One;
                    bool stalled = F64Vector3D.Distance(position, entryPosition) <= f64.Ratio(1, 4);
                    entryPosition = position;
                    if (stalled || !world.navigation.HasDestination(owner.actorId) || !entryTarget.HasValue
                        || F64Vector3D.Distance(entryTarget.Value, incident) > f64.One)
                    {
                        if (world.navigation.TrySetDestination(owner.actorId, incident)
                            || (TryFindEntry(position, incident, out var nearby)
                                && world.navigation.TrySetDestination(owner.actorId, nearby)))
                            entryTarget = incident;
                    }
                }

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

            if (entryTarget.HasValue && F64Vector3D.Distance(position, entryTarget.Value) <= f64.One)
            {
                Stop();
                entryTarget = null;
                entryRetry = f64.FromInt(2);
            }

            if (entryRetry <= f64.Zero)
                Patrol(position);

            return BehaviorStatus.Running;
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
            entryTarget = null;
            var posts = ((HomeVirtualWorldConfigure)world.configure).patrolPosts;
            for (int index = 0; index < posts.Length; index++)
            {
                var post = posts[patrolIndex % posts.Length];
                patrolIndex = (patrolIndex + 1) % posts.Length;
                if (!world.IsFacilityUnlocked(post.facilityId) || world.deadActors.Contains(post.buildingId))
                    continue;

                if (F64Vector3D.Distance(position, post.point) <= f64.FromInt(3))
                    continue;

                if (TryFindEntry(position, post.point, out var point)
                    && world.navigation.TrySetDestination(owner.actorId, point))
                {
                    entryTarget = point;

                    break;
                }
            }
        }
    }
}
