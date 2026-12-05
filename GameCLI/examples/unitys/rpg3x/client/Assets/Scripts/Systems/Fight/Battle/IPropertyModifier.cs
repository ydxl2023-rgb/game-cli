using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Supported contributions to a computed property.
    /// </summary>
    public enum PropertyModifierOperation
    {
        /// <summary>
        /// Add a flat value before percentage scaling.
        /// </summary>
        Add,

        /// <summary>
        /// Add a ratio to the multiplier; 0.2 means twenty percent.
        /// </summary>
        Multiply
    }

    /// <summary>
    /// Source-tracked contribution copied when registered.
    /// </summary>
    public interface IPropertyModifier
    {
        /// <summary>
        /// Actor-wide unique modifier identifier.
        /// </summary>
        long modifierId
        { get; }

        /// <summary>
        /// Source instance identifier, not a configuration identifier.
        /// </summary>
        long sourceInstanceId
        { get; }

        /// <summary>
        /// Target property configuration identifier.
        /// </summary>
        int propertyId
        { get; }

        /// <summary>
        /// How the contribution participates in the formula.
        /// </summary>
        PropertyModifierOperation operation
        { get; }

        /// <summary>
        /// Flat contribution or percentage ratio.
        /// </summary>
        f64 value
        { get; }
    }
}
