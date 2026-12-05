using System;
using System.Collections.Generic;

namespace Oathx.Sql
{
    /// <summary>Detached immutable SQLite result values; blobs are copied on access.</summary>
    public sealed class SqlRow
    {
        /// <summary>Materialized SQLite values.</summary>
        private readonly object[] values;

        /// <summary>Ordinal lookup using exact column names.</summary>
        private readonly Dictionary<string, int> ordinals;

        /// <summary>Number of selected columns.</summary>
        public int count
        {
            get
            {
                return values.Length;
            }
        }

        /// <summary>Read a detached column value by ordinal.</summary>
        /// <param name="index">Zero-based ordinal.</param>
        /// <returns>Long, double, string, byte array or null.</returns>
        public object this[int index]
        {
            get
            {
                var value = values[index];

                return value is byte[] bytes ? bytes.Clone() : value;
            }
        }

        /// <summary>Read a detached value by exact column name.</summary>
        /// <param name="name">Unique selected column name.</param>
        /// <returns>Long, double, string, byte array or null.</returns>
        public object this[string name]
        {
            get
            {
                return this[ordinals[name]];
            }
        }

        /// <summary>Take ownership of materialized result buffers.</summary>
        /// <param name="columns">Unique column names.</param>
        /// <param name="items">Fresh result values owned by this row.</param>
        internal SqlRow(string[] columns, object[] items)
        {
            values = items;
            ordinals = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var index = 0; index < columns.Length; index++)
                ordinals.Add(columns[index], index);
        }

        /// <summary>Check whether a selected column contains SQL NULL.</summary>
        /// <param name="name">Column name.</param>
        /// <returns>Whether the value is null.</returns>
        public bool IsNull(string name)
        {
            return values[ordinals[name]] == null;
        }

        /// <summary>Read an INTEGER without coercing strings or fractional values.</summary>
        /// <param name="name">Column name.</param>
        /// <returns>The stored signed 64-bit integer.</returns>
        public long GetInt64(string name)
        {
            return (long)this[name];
        }

        /// <summary>Read a REAL without coercing other storage classes.</summary>
        /// <param name="name">Column name.</param>
        /// <returns>The stored floating-point value.</returns>
        public double GetDouble(string name)
        {
            return (double)this[name];
        }

        /// <summary>Read TEXT or SQL NULL.</summary>
        /// <param name="name">Column name.</param>
        /// <returns>The text or null.</returns>
        public string GetString(string name)
        {
            return (string)this[name];
        }

        /// <summary>Read an independent BLOB copy or SQL NULL.</summary>
        /// <param name="name">Column name.</param>
        /// <returns>The bytes or null.</returns>
        public byte[] GetBlob(string name)
        {
            return (byte[])this[name];
        }
    }
}
