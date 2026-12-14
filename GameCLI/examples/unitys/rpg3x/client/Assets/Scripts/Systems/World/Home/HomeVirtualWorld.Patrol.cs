using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Behavior;

/// <summary>Village duty for recruited heroes.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Report a verified hit on an unlocked NPC building.</summary>
    /// <param name="source">Hostile actor that dealt damage.</param>
    /// <param name="buildingId">Damaged building identity.</param>
    private void AlertDefenders(IActor source, int buildingId)
    {
        var posts = ((HomeVirtualWorldConfigure)configure).patrolPosts;
        if (!posts.Any(post => post.buildingId == buildingId && IsFacilityUnlocked(post.facilityId)))
            return;

        foreach (int id in defenders.Values)
        {
            if (!deadActors.Contains(id) && monsterControls.TryGetValue(id, out var control) && control.onDuty)
                control.Respond(source, buildingId);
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

        /// <summary>Facility protected by this response.</summary>
        private int protectedBuilding;

        /// <summary>Last confirmed attack location, independent of subsequent enemy movement.</summary>
        private F64Vector3D incident;

        /// <summary>Simulation tick at which an unconfirmed alarm expires.</summary>
        private long alarmExpiry;

        /// <summary>Discard movement orders on expedition transfer or alarm changes.</summary>
        public void ResetGuard()
        {
            attacker = null;
            entryTarget = null;
            entryRetry = f64.Zero;
            repath = f64.Zero;
            goal = null;
        }

        /// <summary>Whether the reported siege still needs attention.</summary>
        private bool activeAlarm => attacker != null && world.currentTick < alarmExpiry
            && !world.deadActors.Contains(protectedBuilding)
            && world.TryFindActor(attacker.actorId, out var current) && current == attacker
            && attacker.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;

        /// <summary>Commit to one incident so simultaneous hits cannot reverse a route every frame.</summary>
        /// <param name="source">Attacker seen by the building.</param>
        /// <param name="buildingId">Damaged building.</param>
        public void Respond(IActor source, int buildingId)
        {
            if (attacker != source)
            {
                if (activeAlarm)
                    return;

                Stop();
                ResetGuard();
                attacker = source;
            }

            protectedBuilding = buildingId;
            incident = world.GetActorPosition(source.actorId);
            alarmExpiry = world.currentTick + f64.CeilToInt(f64.FromInt(10) / world.deltaTime);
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
                    entryRetry = f64.One;
                    bool stalled = F64Vector3D.Distance(position, entryPosition) <= f64.Ratio(1, 4);
                    entryPosition = position;
                    if (stalled || !world.navigation.HasDestination(owner.actorId) || !entryTarget.HasValue
                        || F64Vector3D.Distance(entryTarget.Value, incident) > f64.One)
                    {
                        if (world.navigation.TrySetDestination(owner.actorId, incident)
                            || (TryFindEntry(position, incident, 0, out var nearby, out _, out _)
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

                if (TryFindEntry(position, post.point, 0, out var point, out _, out _)
                    && world.navigation.TrySetDestination(owner.actorId, point))
                {
                    entryTarget = point;

                    break;
                }
            }
        }
    }
}
