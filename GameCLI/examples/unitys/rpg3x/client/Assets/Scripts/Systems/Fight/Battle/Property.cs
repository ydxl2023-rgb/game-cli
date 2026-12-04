using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Computed property with copied, source-tracked modifier contributions.
    /// </summary>
    public sealed class Property
    {
        /// <summary>
        /// Immutable stored contribution.
        /// </summary>
        private sealed class Modifier : IPropertyModifier
        {
            /// <summary>
            /// Modifier identity.
            /// </summary>
            public long modifierId
            { get; }

            /// <summary>
            /// Source identity.
            /// </summary>
            public long sourceInstanceId
            { get; }

            /// <summary>
            /// Target property identity.
            /// </summary>
            public int propertyId
            { get; }

            /// <summary>
            /// Contribution operation.
            /// </summary>
            public PropertyModifierOperation operation
            { get; }

            /// <summary>
            /// Contribution value.
            /// </summary>
            public f64 value
            { get; }

            /// <summary>
            /// Capture external modifier data without sharing mutable state.
            /// </summary>
            /// <param name="source">Source contribution.</param>
            public Modifier(IPropertyModifier source)
            {
                modifierId = source.modifierId;
                sourceInstanceId = source.sourceInstanceId;
                propertyId = source.propertyId;
                operation = source.operation;
                value = source.value;
            }
        }

        /// <summary>
        /// Modifiers in deterministic identity order.
        /// </summary>
        private readonly SortedDictionary<long, IPropertyModifier> modifiers =
            new SortedDictionary<long, IPropertyModifier>();

        /// <summary>
        /// Configuration identifier.
        /// </summary>
        public int propertyId
        { get; }

        /// <summary>
        /// Unmodified value.
        /// </summary>
        public f64 baseValue
        { get; private set; }

        /// <summary>
        /// Sum of flat contributions.
        /// </summary>
        public f64 addValue
        {
            get
            {
                return Sum(PropertyModifierOperation.Add);
            }
        }

        /// <summary>
        /// One plus the sum of percentage ratios.
        /// </summary>
        public f64 multiplyValue
        {
            get
            {
                return f64.One + Sum(PropertyModifierOperation.Multiply);
            }
        }

        /// <summary>
        /// Base plus flat contributions, scaled by the multiplier.
        /// </summary>
        public f64 finalValue
        {
            get
            {
                return (baseValue + addValue) * multiplyValue;
            }
        }

        /// <summary>
        /// Create a property without modifiers.
        /// </summary>
        /// <param name="id">Positive configuration identifier.</param>
        /// <param name="initialValue">Initial base value.</param>
        public Property(int id, f64 initialValue)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            propertyId = id;
            baseValue = initialValue;
        }

        /// <summary>
        /// Create an independent copy.
        /// </summary>
        /// <returns>Deep property snapshot.</returns>
        public Property Copy()
        {
            var copy = new Property(propertyId, baseValue);
            foreach (var modifier in modifiers.Values)
                copy.AddModifier(modifier);

            return copy;
        }

        /// <summary>
        /// Read immutable modifier data in stable order.
        /// </summary>
        /// <returns>Read-only modifier snapshot.</returns>
        public IReadOnlyList<IPropertyModifier> GetModifiers()
        {
            return new List<IPropertyModifier>(modifiers.Values).AsReadOnly();
        }

        /// <summary>
        /// Change the base value through the owning actor.
        /// </summary>
        /// <param name="value">New base value.</param>
        internal void SetBaseValue(f64 value)
        {
            baseValue = value;
        }

        /// <summary>
        /// Capture a valid contribution.
        /// </summary>
        /// <param name="modifier">New modifier data.</param>
        internal void AddModifier(IPropertyModifier modifier)
        {
            var copy = new Modifier(modifier);
            if (copy.propertyId != propertyId || copy.modifierId <= 0 || copy.sourceInstanceId <= 0)
                throw new ArgumentException("Invalid modifier identity.", nameof(modifier));

            if (copy.operation != PropertyModifierOperation.Add
                && copy.operation != PropertyModifierOperation.Multiply)
                throw new ArgumentException("Unknown modifier operation.", nameof(modifier));

            modifiers.Add(copy.modifierId, copy);
        }

        /// <summary>
        /// Remove a contribution.
        /// </summary>
        /// <param name="modifierId">Modifier identifier.</param>
        /// <returns>Whether a contribution existed.</returns>
        internal bool RemoveModifier(long modifierId)
        {
            return modifiers.Remove(modifierId);
        }

        /// <summary>
        /// Remove contributions owned by one source.
        /// </summary>
        /// <param name="sourceInstanceId">Source instance identifier.</param>
        /// <returns>Number removed.</returns>
        internal int RemoveBySource(long sourceInstanceId)
        {
            var removed = new List<long>();
            foreach (var modifier in modifiers.Values)
            {
                if (modifier.sourceInstanceId == sourceInstanceId)
                    removed.Add(modifier.modifierId);
            }
            foreach (long id in removed)
                modifiers.Remove(id);

            return removed.Count;
        }

        /// <summary>
        /// Accumulate one contribution type.
        /// </summary>
        /// <param name="operation">Operation to sum.</param>
        /// <returns>Combined contribution.</returns>
        private f64 Sum(PropertyModifierOperation operation)
        {
            f64 result = f64.Zero;
            foreach (var modifier in modifiers.Values)
            {
                if (modifier.operation == operation)
                    result += modifier.value;
            }

            return result;
        }
    }
}
