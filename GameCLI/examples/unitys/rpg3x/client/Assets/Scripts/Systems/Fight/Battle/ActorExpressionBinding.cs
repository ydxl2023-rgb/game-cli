using System;
using Oathx.Battle.Maths;
using Oathx.Behavior;
using Oathx.Expression;

namespace Oathx.Battle
{
    /// <summary>
    /// Explicit expression capabilities bound to one actor without retaining a logic world.
    /// </summary>
    public sealed class ActorExpressionBinding : IBehaviorBinding, IBehaviorExpressionBinding
    {
        /// <summary>
        /// Actor controlled by registered callbacks.
        /// </summary>
        private readonly IActor actor;

        /// <summary>
        /// Optional factory for ordinary custom leaf nodes.
        /// </summary>
        private readonly IBehaviorBinding customLeaves;

        /// <summary>
        /// Bind actor methods and optionally delegate ordinary leaf creation.
        /// </summary>
        /// <param name="owner">Actor owning every registered operation.</param>
        /// <param name="leaves">Optional existing custom leaf factory.</param>
        public ActorExpressionBinding(IActor owner, IBehaviorBinding leaves = null)
        {
            actor = owner ?? throw new ArgumentNullException(nameof(owner));
            customLeaves = leaves;
        }

        /// <summary>
        /// Create an independently registered engine for one tree instance.
        /// </summary>
        /// <returns>Fixed-point engine with explicit actor queries and commands.</returns>
        public IExpressionEngine CreateExpressionEngine()
        {
            return BuildEngine(this);
        }

        /// <summary>
        /// Create a signature-only binding that rejects all host method execution.
        /// </summary>
        /// <returns>Binding suitable for editor validation without a live actor.</returns>
        public static IBehaviorExpressionBinding CreateValidationBinding()
        {
            return new ValidationBinding();
        }

        /// <summary>
        /// Delegate custom action creation without interpreting arbitrary method names.
        /// </summary>
        /// <param name="node">Custom action definition.</param>
        /// <param name="blackboard">Tree-local values.</param>
        /// <returns>Handler from the explicitly supplied leaf factory.</returns>
        public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
        {
            if (customLeaves == null)
                throw new InvalidOperationException("No custom action factory is configured: " + node.type);

            return customLeaves.CreateAction(node, blackboard);
        }

        /// <summary>
        /// Delegate custom condition creation.
        /// </summary>
        /// <param name="node">Custom condition definition.</param>
        /// <param name="blackboard">Tree-local values.</param>
        /// <returns>Handler from the explicitly supplied leaf factory.</returns>
        public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
        {
            if (customLeaves == null)
                throw new InvalidOperationException("No custom condition factory is configured: " + node.type);

            return customLeaves.CreateCondition(node, blackboard);
        }

        /// <summary>
        /// Register one shared catalog for execution and validation.
        /// </summary>
        /// <param name="binding">Actor binding, or null for metadata-only validation.</param>
        /// <returns>A newly registered expression engine.</returns>
        private static IExpressionEngine BuildEngine(ActorExpressionBinding binding)
        {
            var engine = new ExpressionEngine();
            engine.Register("HasProperty", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
                binding == null ? (ExpressionFunction)RejectExecution : binding.HasProperty,
                ExpressionValueKind.Number);
            engine.Register("GetProperty", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                binding == null ? (ExpressionFunction)RejectExecution : binding.GetProperty,
                ExpressionValueKind.Number);
            engine.Register("SetPropertyBase", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean,
                binding == null ? (ExpressionFunction)RejectExecution : binding.SetPropertyBase,
                ExpressionValueKind.Number,
                ExpressionValueKind.Number);
            engine.Register("HasSkill", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
                binding == null ? (ExpressionFunction)RejectExecution : binding.HasSkill,
                ExpressionValueKind.Number);
            engine.Register("GetSkillLevel", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                binding == null ? (ExpressionFunction)RejectExecution : binding.GetSkillLevel,
                ExpressionValueKind.Number);
            engine.Register("SetSkillLevel", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean,
                binding == null ? (ExpressionFunction)RejectExecution : binding.SetSkillLevel,
                ExpressionValueKind.Number,
                ExpressionValueKind.Number);
            engine.Register("ResetSkillCooldown", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean,
                binding == null ? (ExpressionFunction)RejectExecution : binding.ResetSkillCooldown,
                ExpressionValueKind.Number);
            engine.Register("GetFriendCount", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                binding == null ? (ExpressionFunction)RejectExecution : binding.GetFriendCount);
            engine.Register("GetEnemyCount", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                binding == null ? (ExpressionFunction)RejectExecution : binding.GetEnemyCount);
            engine.Register("DispelBuffs", ExpressionFunctionKind.Command, ExpressionValueKind.Number,
                binding == null ? (ExpressionFunction)RejectExecution : binding.DispelBuffs,
                ExpressionValueKind.Number);

            return engine;
        }

        /// <summary>
        /// Make accidental evaluation of editor-only bindings explicit.
        /// </summary>
        /// <param name="arguments">Arguments that must not be evaluated.</param>
        /// <returns>Never returns a fabricated gameplay value.</returns>
        private static ExpressionValue RejectExecution(ExpressionArguments arguments)
        {
            throw new InvalidOperationException("This expression binding is for validation only.");
        }

        /// <summary>
        /// Check whether a configured property exists.
        /// </summary>
        /// <param name="arguments">Property identifier.</param>
        /// <returns>Whether the property exists.</returns>
        private ExpressionValue HasProperty(ExpressionArguments arguments)
        {
            return new ExpressionValue(actor.TryGetProperty(ReadInteger(arguments[0]), out _));
        }

        /// <summary>
        /// Read a property's final fixed-point value.
        /// </summary>
        /// <param name="arguments">Property identifier.</param>
        /// <returns>Current property value; a missing property raises a node error.</returns>
        private ExpressionValue GetProperty(ExpressionArguments arguments)
        {
            return new ExpressionValue(actor.GetPropertyValue(ReadInteger(arguments[0])));
        }

        /// <summary>
        /// Set an existing property's base value through its actor.
        /// </summary>
        /// <param name="arguments">Property identifier and new fixed-point base value.</param>
        /// <returns>False when the property does not exist.</returns>
        private ExpressionValue SetPropertyBase(ExpressionArguments arguments)
        {
            int propertyId = ReadInteger(arguments[0]);
            if (!actor.TryGetProperty(propertyId, out _))
                return new ExpressionValue(false);

            actor.SetPropertyBaseValue(propertyId, arguments[1].AsNumber());

            return new ExpressionValue(true);
        }

        /// <summary>
        /// Check skill ownership.
        /// </summary>
        /// <param name="arguments">Skill configuration identifier.</param>
        /// <returns>Whether the skill exists.</returns>
        private ExpressionValue HasSkill(ExpressionArguments arguments)
        {
            return new ExpressionValue(actor.TryGetSkill(ReadInteger(arguments[0]), out _));
        }

        /// <summary>
        /// Read the level of an owned skill.
        /// </summary>
        /// <param name="arguments">Skill configuration identifier.</param>
        /// <returns>The exact integer level represented as a fixed-point number.</returns>
        private ExpressionValue GetSkillLevel(ExpressionArguments arguments)
        {
            if (!actor.TryGetSkill(ReadInteger(arguments[0]), out var skill))
                throw new InvalidOperationException("The actor does not own the requested skill.");

            return new ExpressionValue(f64.FromRaw((long)skill.level << 32));
        }

        /// <summary>
        /// Use the existing utility to change a skill level.
        /// </summary>
        /// <param name="arguments">Skill identifier and positive integer level.</param>
        /// <returns>Whether the skill was found and changed.</returns>
        private ExpressionValue SetSkillLevel(ExpressionArguments arguments)
        {
            return new ExpressionValue(actor.SetSkillLevel(ReadInteger(arguments[0]), ReadInteger(arguments[1])));
        }

        /// <summary>
        /// Use the existing utility to clear a skill cooldown.
        /// </summary>
        /// <param name="arguments">Skill configuration identifier.</param>
        /// <returns>Whether the skill was found.</returns>
        private ExpressionValue ResetSkillCooldown(ExpressionArguments arguments)
        {
            return new ExpressionValue(actor.ResetSkillCooldown(ReadInteger(arguments[0])));
        }

        /// <summary>
        /// Read the actor's existing relationship list.
        /// </summary>
        /// <param name="arguments">No arguments.</param>
        /// <returns>Friendly actor count, excluding the owner.</returns>
        private ExpressionValue GetFriendCount(ExpressionArguments arguments)
        {
            return new ExpressionValue(f64.FromRaw((long)actor.friends.Count << 32));
        }

        /// <summary>
        /// Read the actor's existing hostile relationship list.
        /// </summary>
        /// <param name="arguments">No arguments.</param>
        /// <returns>Hostile actor count.</returns>
        private ExpressionValue GetEnemyCount(ExpressionArguments arguments)
        {
            return new ExpressionValue(f64.FromRaw((long)actor.enemies.Count << 32));
        }

        /// <summary>
        /// Use existing buff removal rules in stable instance order.
        /// </summary>
        /// <param name="arguments">Maximum nonnegative integer number of buffs to remove.</param>
        /// <returns>Number of removed buffs.</returns>
        private ExpressionValue DispelBuffs(ExpressionArguments arguments)
        {
            int removed = actor.DispelBuffs(ReadInteger(arguments[0]));

            return new ExpressionValue(f64.FromRaw((long)removed << 32));
        }

        /// <summary>
        /// Reject fractional identifiers rather than silently truncating them.
        /// </summary>
        /// <param name="value">Fixed-point identifier or count.</param>
        /// <returns>The exact signed integer value.</returns>
        private static int ReadInteger(ExpressionValue value)
        {
            long raw = value.AsNumber().Raw;
            if ((raw & 0xffffffffL) != 0)
                throw new ArgumentException("Actor identifiers and counts must be exact integers.");

            return checked((int)(raw >> 32));
        }

        /// <summary>
        /// Provides actor method signatures without constructing an actor or running gameplay.
        /// </summary>
        private sealed class ValidationBinding : IBehaviorExpressionBinding
        {
            /// <summary>
            /// Create signature metadata with callbacks that reject execution.
            /// </summary>
            /// <returns>A validation-only engine.</returns>
            public IExpressionEngine CreateExpressionEngine()
            {
                return BuildEngine(null);
            }

            /// <summary>
            /// Reject unconfigured ordinary action leaves.
            /// </summary>
            /// <param name="node">Requested custom leaf.</param>
            /// <param name="blackboard">Tree-local values.</param>
            /// <returns>Never creates an unregistered custom action.</returns>
            public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
            {
                throw new InvalidOperationException("Configure a custom action factory for " + node.type);
            }

            /// <summary>
            /// Reject unconfigured ordinary condition leaves.
            /// </summary>
            /// <param name="node">Requested custom leaf.</param>
            /// <param name="blackboard">Tree-local values.</param>
            /// <returns>Never creates an unregistered custom condition.</returns>
            public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
            {
                throw new InvalidOperationException("Configure a custom condition factory for " + node.type);
            }
        }
    }
}
