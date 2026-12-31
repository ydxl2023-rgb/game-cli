using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Owns local actor state without retaining a logic world.
    /// </summary>
    public interface IActor
    {
        /// <summary>Execution begins before any zero-time events.</summary>
        event System.Action<SkillExecution> skillStarted;

        /// <summary>Current execution, or null when idle.</summary>
        SkillExecution currentSkillExecution
        { get; }

        /// <summary>Whether the current motion permits skill input.</summary>
        bool attackWindowOpen { get; }

        /// <summary>Whether a hit or get-up motion is still playing.</summary>
        bool isReacting { get; }

        /// <summary>Delay autonomous movement while the actor gets back up.</summary>
        bool isReviving { get; }

        /// <summary>Begin a reaction and dispatch its first frame immediately.</summary>
        bool PlayHit(SkillTimeline timeline);

        /// <summary>Close the attack window for the full get-up motion.</summary>
        /// <param name="duration">Equipped get-up motion length in seconds.</param>
        void PlayRebirth(f64 duration);

        /// <summary>Discard pending motion markers when returning to Idle or Fight.</summary>
        void ReturnToLocomotion();

        /// <summary>Ordered simulation events with actor-local execution identity.</summary>
        event System.Action<long, SkillFrameEvent> skillEvent;

        /// <summary>Execution completion; the second argument indicates interruption.</summary>
        event System.Action<long, bool> skillEnded;

        /// <summary>
        /// Stable actor identifier, compatible with fight inputs.
        /// </summary>
        int actorId
        { get; }

        /// <summary>
        /// Team identifier; equal identifiers are friendly.
        /// </summary>
        int campId
        { get; }

        /// <summary>
        /// Friendly actors ordered by ID, excluding this actor.
        /// </summary>
        IReadOnlyList<IActor> friends
        { get; }

        /// <summary>
        /// Hostile actors ordered by ID.
        /// </summary>
        IReadOnlyList<IActor> enemies
        { get; }

        /// <summary>
        /// Exclusive current input source.
        /// </summary>
        IInput input
        { get; }

        /// <summary>
        /// Compatibility AI access through the input source.
        /// </summary>
        IAIAgent aiAgent
        { get; set; }

        /// <summary>
        /// Apply a world-owned team change.
        /// </summary>
        /// <param name="teamId">Team identity.</param>
        void SetCamp(int teamId);

        /// <summary>
        /// Refresh world-owned relationships.
        /// </summary>
        /// <param name="actors">Stable ID-ordered roster.</param>
        void RebuildRelations(IEnumerable<IActor> actors);

        /// <summary>
        /// Switch control and release the previous input.
        /// </summary>
        /// <param name="value">Actor-owned input or null.</param>
        void SetInput(IInput value);

        /// <summary>
        /// Advance local timers and AI using fixed simulation seconds.
        /// </summary>
        /// <param name="deltaTime">Nonnegative simulation time step.</param>
        void Update(f64 deltaTime);

        /// <summary>
        /// Create a property; preserve an existing property.
        /// </summary>
        /// <param name="propertyId">Positive configuration identifier.</param>
        /// <param name="baseValue">Initial base value.</param>
        /// <returns>Whether a property was created.</returns>
        bool AddProperty(int propertyId, f64 baseValue);

        /// <summary>
        /// Remove a property including its modifiers.
        /// </summary>
        /// <param name="propertyId">Property to remove.</param>
        /// <returns>Whether the property existed.</returns>
        bool RemoveProperty(int propertyId);

        /// <summary>
        /// Look up a property.
        /// </summary>
        /// <param name="propertyId">Property identifier.</param>
        /// <param name="property">Matching property or null.</param>
        /// <returns>Whether the property exists.</returns>
        bool TryGetProperty(int propertyId, out Property property);

        /// <summary>
        /// Read a final property value; missing properties are errors.
        /// </summary>
        /// <param name="propertyId">Property identifier.</param>
        /// <returns>Computed value.</returns>
        f64 GetPropertyValue(int propertyId);

        /// <summary>
        /// Set the base value of an existing property.
        /// </summary>
        /// <param name="propertyId">Property identifier.</param>
        /// <param name="value">New base value.</param>
        void SetPropertyBaseValue(int propertyId, f64 value);

        /// <summary>
        /// Add a copied modifier with an actor-wide unique identifier.
        /// </summary>
        /// <param name="modifier">Modifier data.</param>
        void AddPropertyModifier(IPropertyModifier modifier);

        /// <summary>
        /// Remove one modifier.
        /// </summary>
        /// <param name="modifierId">Modifier instance identifier.</param>
        /// <returns>Whether a modifier was removed.</returns>
        bool RemovePropertyModifier(long modifierId);

        /// <summary>
        /// Revoke all contributions from a source instance.
        /// </summary>
        /// <param name="sourceInstanceId">Source instance identifier.</param>
        /// <returns>Number of removed modifiers.</returns>
        int RemovePropertyModifiersBySource(long sourceInstanceId);

        /// <summary>
        /// Deep-copy all properties and modifier data in ID order.
        /// </summary>
        /// <returns>Independent property snapshot.</returns>
        IReadOnlyList<Property> CopyProperties();

        /// <summary>
        /// Copy and replace matching properties; preserve other properties.
        /// </summary>
        /// <param name="properties">Snapshot with valid source ownership for this actor.</param>
        void ApplyProperties(IReadOnlyList<Property> properties);

        /// <summary>
        /// Read skills in configuration ID order.
        /// </summary>
        /// <returns>Read-only collection snapshot.</returns>
        IReadOnlyList<ISkill> GetSkills();

        /// <summary>
        /// Look up an owned skill.
        /// </summary>
        /// <param name="skillId">Configuration identifier.</param>
        /// <param name="skill">Matching skill or null.</param>
        /// <returns>Whether the skill exists.</returns>
        bool TryGetSkill(int skillId, out ISkill skill);

        /// <summary>
        /// Store skill data without casting it.
        /// </summary>
        /// <param name="skill">Actor-owned skill instance.</param>
        /// <returns>False when the configuration ID already exists.</returns>
        bool AddSkill(ISkill skill);

        /// <summary>
        /// Remove skill data.
        /// </summary>
        /// <param name="skillId">Configuration identifier.</param>
        /// <returns>Whether the skill existed.</returns>
        bool RemoveSkill(int skillId);

        /// <summary>
        /// Read buffs in instance ID order.
        /// </summary>
        /// <returns>Read-only collection snapshot.</returns>
        IReadOnlyList<IBuff> GetBuffs();

        /// <summary>
        /// Look up an individual buff instance.
        /// </summary>
        /// <param name="instanceId">Instance identifier.</param>
        /// <param name="buff">Matching buff or null.</param>
        /// <returns>Whether the buff exists.</returns>
        bool TryGetBuff(long instanceId, out IBuff buff);

        /// <summary>
        /// Store buff data without applying effects.
        /// </summary>
        /// <param name="buff">Actor-owned buff instance.</param>
        /// <returns>False for an existing instance ID.</returns>
        bool AddBuff(IBuff buff);

        /// <summary>
        /// Remove buff data; use ActorUtility to revoke effects as well.
        /// </summary>
        /// <param name="instanceId">Instance identifier.</param>
        /// <returns>Whether the buff existed.</returns>
        bool RemoveBuff(long instanceId);

        /// <summary>Begin an owned enabled skill and dispatch zero-time events.</summary>
        /// <param name="skill">Owned skill.</param>
        /// <param name="speed">Positive simulation speed.</param>
        /// <param name="execution">Accepted execution.</param>
        /// <returns>Whether the execution was accepted.</returns>
        bool StartSkillExecution(ActorSkill skill, f64 speed, out SkillExecution execution);

        /// <summary>Cancel the current execution and stop future events.</summary>
        /// <returns>Whether an execution was interrupted.</returns>
        bool InterruptSkillExecution();

    }
}

