using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Default actor storage and local timer driver, independent of the logic world.
    /// </summary>
    public class XActor : IActor
    {
        /// <summary>Last actor-local execution identity.</summary>
        private long executionSequence;

        /// <summary>Execution begins before any zero-time events.</summary>
        public event System.Action<SkillExecution> skillStarted;

        /// <summary>Current execution, or null when idle.</summary>
        public SkillExecution currentSkillExecution
        { get; private set; }

        /// <summary>Active reaction with its own cursor, independent of the weapon being equipped.</summary>
        private SkillTimeline reaction;
        private int reactionIndex;
        private f64 reactionTime;

        /// <summary>Movement resumes when the active reaction finishes.</summary>
        public bool isReacting => reaction != null;

        /// <summary>Getting up prevents autonomous travel as well as skill input.</summary>
        public bool isReviving { get; private set; }

        /// <summary>Shared by manual, autonomous and triggered skill execution.</summary>
        public bool attackWindowOpen { get; private set; } = true;

        /// <summary>Ordered simulation events.</summary>
        public event Action<long, SkillFrameEvent> skillEvent;

        /// <summary>Execution completion and interruption notification.</summary>
        public event Action<long, bool> skillEnded;

        /// <summary>
        /// Property data in configuration order.
        /// </summary>
        private readonly SortedDictionary<int, Property> properties = new SortedDictionary<int, Property>();

        /// <summary>
        /// Skill instances in configuration order.
        /// </summary>
        private readonly SortedDictionary<int, ISkill> skills = new SortedDictionary<int, ISkill>();

        /// <summary>
        /// Buff instances in creation identity order.
        /// </summary>
        private readonly SortedDictionary<long, IBuff> buffs = new SortedDictionary<long, IBuff>();

        /// <summary>
        /// Friendly relationship storage.
        /// </summary>
        private readonly List<IActor> friendlyActors = new List<IActor>();

        /// <summary>
        /// Hostile relationship storage.
        /// </summary>
        private readonly List<IActor> hostileActors = new List<IActor>();

        /// <summary>
        /// Optional actor-owned AI.
        /// </summary>
        private IInput currentInput;

        /// <summary>
        /// Stable actor identity.
        /// </summary>
        public int actorId
        { get; }

        /// <summary>
        /// Team identity; changed through logic world coordination.
        /// </summary>
        public int campId
        { get; internal set; }

        /// <summary>
        /// Friendly actors excluding this instance.
        /// </summary>
        public IReadOnlyList<IActor> friends
        { get; }

        /// <summary>
        /// Hostile actors.
        /// </summary>
        public IReadOnlyList<IActor> enemies
        { get; }

        /// <summary>
        /// Current exclusive input source.
        /// </summary>
        public IInput input
        {
            get
            {
                return currentInput;
            }
        }

        /// <summary>
        /// Compatibility access to AI through the single input source.
        /// </summary>
        public IAIAgent aiAgent
        {
            get
            {
                return (currentInput as AIInput)?.agent;
            }
            set
            {
                if (ReferenceEquals(aiAgent, value))
                    return;

                SetInput(value == null ? null : new AIInput(value));
            }
        }

        /// <summary>
        /// Create actor storage without entering a fight.
        /// </summary>
        /// <param name="id">Positive actor identifier.</param>
        /// <param name="teamId">Team identifier.</param>
        public XActor(int id, int teamId)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            actorId = id;
            campId = teamId;
            friends = friendlyActors.AsReadOnly();
            enemies = hostileActors.AsReadOnly();
        }

        /// <summary>
        /// Apply the world-owned team assignment.
        /// </summary>
        /// <param name="teamId">New team identity.</param>
        public void SetCamp(int teamId)
        {
            campId = teamId;
        }

        /// <summary>
        /// Transfer control after validating exclusive ownership.
        /// </summary>
        /// <param name="value">New input or null to stop accepting input.</param>
        public void SetInput(IInput value)
        {
            if (ReferenceEquals(currentInput, value))
                return;

            if (value != null && !ReferenceEquals(value.owner, this))
                throw new ArgumentException("Input belongs to another actor.", nameof(value));

            var previous = currentInput;
            currentInput = null;

            previous?.Dispose();
            currentInput = value;
        }

        /// <summary>
        /// Expire buffs, advance cooldowns, then update enabled AI.
        /// </summary>
        /// <param name="deltaTime">Nonnegative fixed simulation seconds.</param>
        public void Update(f64 deltaTime)
        {
            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            if (deltaTime == f64.Zero)
                return;

            foreach (var buff in GetBuffs())
            {
                if (buff.isPermanent || buff is EffectBuff || buff is TalentBuff)
                    continue;

                buff.remainingDuration = f64.Max(f64.Zero, buff.remainingDuration - deltaTime);
                if (buff.remainingDuration == f64.Zero)
                    this.RemoveBuffEffects(buff.instanceId);
            }

            foreach (var skill in GetSkills())
                skill.remainingCooldown = f64.Max(f64.Zero, skill.remainingCooldown - deltaTime);

            if (reaction != null)
                AdvanceReaction(deltaTime);

            AdvanceSkill(deltaTime);
            currentInput?.Update(deltaTime);
        }

        /// <summary>Start an owned skill and dispatch its initial events.</summary>
        /// <param name="skill">Owned enabled skill with a timeline.</param>
        /// <param name="speed">Positive fixed speed multiplier.</param>
        /// <param name="execution">Accepted execution.</param>
        /// <returns>Whether execution started.</returns>
        public bool StartSkillExecution(ActorSkill skill, f64 speed, out SkillExecution execution)
        {
            execution = null;
            if (!attackWindowOpen || currentSkillExecution != null || speed <= f64.Zero || skill.timeline == null
                || !skill.isEnabled || skill.isPassive || skill.remainingCooldown > f64.Zero
                || !TryGetSkill(skill.skillId, out var owned) || !ReferenceEquals(owned, skill))
                return false;

            reaction = null;
            execution = new SkillExecution
            {
                executionId = ++executionSequence,
                skillId = skill.skillId,
                speed = speed,
                animation = skill.animation,
                timeline = skill.timeline
            };
            currentSkillExecution = execution;
            skill.remainingCooldown = skill.cooldown;

            skillStarted?.Invoke(execution);
            if (ReferenceEquals(currentSkillExecution, execution))
                AdvanceSkill(f64.Zero);

            return true;
        }

        /// <summary>Cancel before notifying consumers so reentrant calls observe idle state.</summary>
        /// <returns>Whether an execution was interrupted.</returns>
        public bool InterruptSkillExecution()
        {
            var execution = currentSkillExecution;
            if (execution == null)
                return false;

            currentSkillExecution = null;
            ReturnToLocomotion();
            skillEnded?.Invoke(execution.executionId, true);

            return true;
        }

        /// <summary>
        /// Create a property; preserve an existing property.
        /// </summary>
        /// <param name="propertyId">Positive configuration identifier.</param>
        /// <param name="baseValue">Initial base value.</param>
        /// <returns>Whether a property was created.</returns>
        public bool AddProperty(int propertyId, f64 baseValue)
        {
            if (properties.ContainsKey(propertyId))
                return false;

            properties.Add(propertyId, new Property(propertyId, baseValue));

            return true;
        }

        /// <summary>
        /// Remove a property including its modifiers.
        /// </summary>
        /// <param name="propertyId">Property to remove.</param>
        /// <returns>Whether the property existed.</returns>
        public bool RemoveProperty(int propertyId)
        {
            return properties.Remove(propertyId);
        }

        /// <summary>
        /// Look up a property.
        /// </summary>
        /// <param name="propertyId">Property identifier.</param>
        /// <param name="property">Matching property or null.</param>
        /// <returns>Whether the property exists.</returns>
        public bool TryGetProperty(int propertyId, out Property property)
        {
            return properties.TryGetValue(propertyId, out property);
        }

        /// <summary>
        /// Read a final property value; missing properties are errors.
        /// </summary>
        /// <param name="propertyId">Property identifier.</param>
        /// <returns>Computed value.</returns>
        public f64 GetPropertyValue(int propertyId)
        {
            return properties[propertyId].finalValue;
        }

        /// <summary>
        /// Set the base value of an existing property.
        /// </summary>
        /// <param name="propertyId">Property identifier.</param>
        /// <param name="value">New base value.</param>
        public void SetPropertyBaseValue(int propertyId, f64 value)
        {
            properties[propertyId].SetBaseValue(value);
        }

        /// <summary>
        /// Add a copied modifier with an actor-wide unique identifier.
        /// </summary>
        /// <param name="modifier">Modifier data.</param>
        public void AddPropertyModifier(IPropertyModifier modifier)
        {
            foreach (var property in properties.Values)
            {
                foreach (var existing in property.GetModifiers())
                {
                    if (existing.modifierId == modifier.modifierId)
                        throw new ArgumentException("Modifier ID already exists.", nameof(modifier));
                }
            }

            properties[modifier.propertyId].AddModifier(modifier);
        }

        /// <summary>
        /// Remove one modifier.
        /// </summary>
        /// <param name="modifierId">Modifier instance identifier.</param>
        /// <returns>Whether a modifier was removed.</returns>
        public bool RemovePropertyModifier(long modifierId)
        {
            foreach (var property in properties.Values)
            {
                if (property.RemoveModifier(modifierId))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Revoke all contributions from a source instance.
        /// </summary>
        /// <param name="sourceInstanceId">Source instance identifier.</param>
        /// <returns>Number of removed modifiers.</returns>
        public int RemovePropertyModifiersBySource(long sourceInstanceId)
        {
            int removed = 0;
            foreach (var property in properties.Values)
                removed += property.RemoveBySource(sourceInstanceId);

            return removed;
        }

        /// <summary>
        /// Deep-copy all properties and modifier data in ID order.
        /// </summary>
        /// <returns>Independent property snapshot.</returns>
        public IReadOnlyList<Property> CopyProperties()
        {
            var copies = new List<Property>(properties.Count);
            foreach (var property in properties.Values)
                copies.Add(property.Copy());

            return copies.AsReadOnly();
        }

        /// <summary>
        /// Copy and replace matching properties; preserve other properties.
        /// </summary>
        /// <param name="sourceProperties">Snapshot with valid source ownership for this actor.</param>
        public void ApplyProperties(IReadOnlyList<Property> sourceProperties)
        {
            var replacements = new SortedDictionary<int, Property>();
            foreach (var property in sourceProperties)
                replacements.Add(property.propertyId, property.Copy());

            var identities = new HashSet<long>();
            var combined = new SortedDictionary<int, Property>(properties);
            foreach (var pair in replacements)
                combined[pair.Key] = pair.Value;

            foreach (var property in combined.Values)
            {
                foreach (var modifier in property.GetModifiers())
                {
                    if (!identities.Add(modifier.modifierId))
                        throw new ArgumentException(
                            "Snapshot contains conflicting modifier IDs.", nameof(sourceProperties));
                }
            }

            foreach (var pair in replacements)
                properties[pair.Key] = pair.Value;
        }

        /// <summary>
        /// Read skills in configuration ID order.
        /// </summary>
        /// <returns>Read-only collection snapshot.</returns>
        public IReadOnlyList<ISkill> GetSkills()
        {
            return new List<ISkill>(skills.Values).AsReadOnly();
        }

        /// <summary>
        /// Look up an owned skill.
        /// </summary>
        /// <param name="skillId">Configuration identifier.</param>
        /// <param name="skill">Matching skill or null.</param>
        /// <returns>Whether the skill exists.</returns>
        public bool TryGetSkill(int skillId, out ISkill skill)
        {
            return skills.TryGetValue(skillId, out skill);
        }

        /// <summary>
        /// Store skill data without casting it.
        /// </summary>
        /// <param name="skill">Actor-owned skill instance.</param>
        /// <returns>False when the configuration ID already exists.</returns>
        public bool AddSkill(ISkill skill)
        {
            if (skill.ownerActorId != actorId || skill.skillId <= 0 || skill.instanceId <= 0 || skill.level <= 0)
                throw new ArgumentException("Invalid skill identity or owner.", nameof(skill));

            if (skills.ContainsKey(skill.skillId))
                return false;

            foreach (var existing in skills.Values)
            {
                if (existing.instanceId == skill.instanceId)
                    throw new ArgumentException("Skill instance ID already exists.", nameof(skill));
            }

            skills.Add(skill.skillId, skill);

            return true;
        }

        /// <summary>
        /// Remove skill data.
        /// </summary>
        /// <param name="skillId">Configuration identifier.</param>
        /// <returns>Whether the skill existed.</returns>
        public bool RemoveSkill(int skillId)
        {
            var removed = skills.Remove(skillId);
            if (currentSkillExecution != null && currentSkillExecution.skillId == skillId)
                InterruptSkillExecution();

            return removed;
        }

        /// <summary>
        /// Read buffs in instance ID order.
        /// </summary>
        /// <returns>Read-only collection snapshot.</returns>
        public IReadOnlyList<IBuff> GetBuffs()
        {
            return new List<IBuff>(buffs.Values).AsReadOnly();
        }

        /// <summary>
        /// Look up an individual buff instance.
        /// </summary>
        /// <param name="instanceId">Instance identifier.</param>
        /// <param name="buff">Matching buff or null.</param>
        /// <returns>Whether the buff exists.</returns>
        public bool TryGetBuff(long instanceId, out IBuff buff)
        {
            return buffs.TryGetValue(instanceId, out buff);
        }

        /// <summary>
        /// Store buff data without applying effects.
        /// </summary>
        /// <param name="buff">Actor-owned buff instance.</param>
        /// <returns>False for an existing instance ID.</returns>
        public bool AddBuff(IBuff buff)
        {
            if (buff.ownerActorId != actorId || buff.buffId <= 0 || buff.instanceId <= 0
                || buff.stackCount <= 0 || buff.stackCount > buff.maxStackCount)
                throw new ArgumentException("Invalid buff identity, owner or stacks.", nameof(buff));

            if (buffs.ContainsKey(buff.instanceId))
                return false;

            buffs.Add(buff.instanceId, buff);

            return true;
        }

        /// <summary>
        /// Remove buff data; use ActorUtility to revoke effects as well.
        /// </summary>
        /// <param name="instanceId">Instance identifier.</param>
        /// <returns>Whether the buff existed.</returns>
        public bool RemoveBuff(long instanceId)
        {
            return buffs.Remove(instanceId);
        }

        /// <summary>
        /// Rebuild relationships from the logic world's sorted roster.
        /// </summary>
        /// <param name="actors">Registered actors in ID order.</param>
        public void RebuildRelations(IEnumerable<IActor> actors)
        {
            friendlyActors.Clear();
            hostileActors.Clear();

            foreach (var actor in actors)
            {
                if (ReferenceEquals(actor, this))
                    continue;
                if (actor.campId == campId)
                    friendlyActors.Add(actor);
                else
                    hostileActors.Add(actor);
            }
        }

        /// <summary>Do not restart an active reaction on every contact in a crowd.</summary>
        public bool PlayHit(SkillTimeline timeline)
        {
            if (reaction != null || timeline == null)
                return false;

            BeginReaction(timeline, false);

            return true;
        }

        /// <summary>Use the equipped motion duration on the fixed-step clock.</summary>
        /// <param name="duration">Equipped get-up motion length in seconds.</param>
        public void PlayRebirth(f64 duration)
        {
            if (duration > f64.Zero)
            {
                var close = SkillFrameEvent.AttackWindow(f64.Zero, false);
                BeginReaction(new SkillTimeline(duration, new[] { close }), true);
            }
        }

        /// <summary>Idle and Fight always accept attacks, even if a clip omitted its last marker.</summary>
        public void ReturnToLocomotion()
        {
            reaction = null;
            isReviving = false;
            AttackWindow(true);
        }

        /// <summary>Dispatch the opening markers before the next AI decision.</summary>
        /// <param name="timeline">Fixed duration and attack markers.</param>
        /// <param name="reviving">Whether autonomous travel waits for this motion.</param>
        private void BeginReaction(SkillTimeline timeline, bool reviving)
        {
            InterruptSkillExecution();
            isReviving = reviving;
            reaction = timeline;
            reactionTime = f64.Zero;
            reactionIndex = 0;
            AdvanceReaction(f64.Zero);
        }

        /// <summary>Apply the boolean parameter from an authored motion event.</summary>
        private void AttackWindow(bool open)
        {
            attackWindowOpen = open;
        }

        /// <summary>Process every marker crossed by a simulation step, including frame zero.</summary>
        private void AdvanceReaction(f64 deltaTime)
        {
            reactionTime += deltaTime;
            while (reactionIndex < reaction.events.Count && reaction.events[reactionIndex].time <= reactionTime)
            {
                var entry = reaction.events[reactionIndex++];
                if (entry.kind == SkillEventKind.AttackWindow)
                    AttackWindow(entry.open);
            }

            if (reactionTime >= reaction.duration)
                ReturnToLocomotion();
        }

        /// <summary>Dispatch all crossed events once and finish at the authored duration.</summary>
        /// <param name="deltaTime">Fixed simulation delta.</param>
        private void AdvanceSkill(f64 deltaTime)
        {
            var execution = currentSkillExecution;
            if (execution == null)
                return;

            execution.elapsed = f64.Min(execution.timeline.duration, execution.elapsed + deltaTime * execution.speed);
            while (ReferenceEquals(currentSkillExecution, execution)
                && execution.nextIndex < execution.timeline.events.Count
                && execution.timeline.events[execution.nextIndex].time <= execution.elapsed)
            {
                var entry = execution.timeline.events[execution.nextIndex++];
                if (entry.kind == SkillEventKind.AttackWindow)
                    AttackWindow(entry.open);
                else
                    skillEvent?.Invoke(execution.executionId, entry);
            }

            if (ReferenceEquals(currentSkillExecution, execution) && execution.elapsed >= execution.timeline.duration)
            {
                if (execution.contactGrace > f64.Zero)
                {
                    execution.contactGrace -= deltaTime;

                    return;
                }

                currentSkillExecution = null;
                ReturnToLocomotion();
                skillEnded?.Invoke(execution.executionId, false);
            }
        }

    }
}

