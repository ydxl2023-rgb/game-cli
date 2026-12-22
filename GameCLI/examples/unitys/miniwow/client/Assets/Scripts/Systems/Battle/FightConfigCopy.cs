using System;
using System.Collections.Generic;
using System.Reflection;

/// <summary>Copies generated config rows with private setters at the battle freeze boundary.</summary>
internal static class FightConfigCopy
{
    /// <summary>Property discovery is shared by all encounters for the same generated row type.</summary>
    /// <typeparam name="T">An Excel configuration row.</typeparam>
    private static class Fields<T>
    {
        /// <summary>Public inputs with generated private setters retained by the existing JSON contracts.</summary>
        internal static readonly PropertyInfo[] properties = typeof(T).GetProperties(
            BindingFlags.Public | BindingFlags.Instance);
    }

    /// <summary>Copies scalar fields and all three mutable Excel vector types.</summary>
    /// <typeparam name="T">Generated row type with a parameterless constructor.</typeparam>
    /// <param name="source">Actual configuration values at match creation.</param>
    /// <returns>Detached inputs independent of subsequent configuration changes.</returns>
    internal static T Row<T>(T source) where T : class, new()
    {
        if (source == null)
            return null;

        var row = new T();
        foreach (var property in Fields<T>.properties)
        {
            var value = property.GetValue(source);
            if (value is List<int> numbers)
                value = new List<int>(numbers);
            else if (value is List<float> times)
                value = new List<float>(times);
            else if (value is List<string> keys)
                value = new List<string>(keys);
            else if (value != null && !(value is string) && !property.PropertyType.IsValueType)
                throw new InvalidOperationException(property.Name);

            property.SetValue(row, value);
        }

        return row;
    }

    /// <summary>Freezes a lookup without retaining the live workbook or its vectors.</summary>
    /// <typeparam name="T">Generated fight configuration row.</typeparam>
    /// <param name="source">Selected rules keyed by their original identities.</param>
    /// <returns>Detached rules.</returns>
    internal static Dictionary<int, T> Rows<T>(IEnumerable<KeyValuePair<int, T>> source)
        where T : class, new()
    {
        var copy = new Dictionary<int, T>();
        foreach (var pair in source)
            copy.Add(pair.Key, Row(pair.Value));

        return copy;
    }
}
