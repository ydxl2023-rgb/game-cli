using System;
using System.Collections.Generic;

namespace Oathx.Sql
{
    /// <summary>Parameterized synchronous storage operations suitable for a server worker.</summary>
    public interface ISqlSession
    {
        /// <summary>Execute one non-row-producing statement.</summary>
        /// <param name="sql">One SQL statement with positional parameter slots.</param>
        /// <param name="parameters">Values in SQLite binding-index order.</param>
        /// <returns>Total changed rows, including trigger and foreign-key effects.</returns>
        long Execute(string sql, params object[] parameters);

        /// <summary>Materialize one read-only query before releasing its native statement.</summary>
        /// <param name="sql">One read-only SQL statement.</param>
        /// <param name="parameters">Values in SQLite binding-index order.</param>
        /// <returns>Detached rows in query order.</returns>
        IReadOnlyList<SqlRow> Query(string sql, params object[] parameters);

        /// <summary>Read the first column of the first row.</summary>
        /// <param name="sql">One read-only query.</param>
        /// <param name="parameters">Values in SQLite binding-index order.</param>
        /// <returns>The value, or null for no rows or SQL NULL.</returns>
        object Scalar(string sql, params object[] parameters);
    }

    /// <summary>Owns one serialized SQLite connection and atomic schema progression.</summary>
    public interface ISqlDatabase : ISqlSession, IDisposable
    {
        /// <summary>Committed application schema version.</summary>
        int schemaVersion
        { get; }

        /// <summary>Execute a synchronous transaction while excluding other calls on this connection.</summary>
        /// <param name="action">Synchronous work; must not dispatch and wait for another thread using this connection.</param>
        void Transaction(Action<ISqlSession> action);

        /// <summary>Execute synchronous work and return its result only after a successful commit.</summary>
        /// <typeparam name="T">Transaction result type.</typeparam>
        /// <param name="action">Synchronous work producing a detached result.</param>
        /// <returns>The result after commit; failures are rolled back and rethrown.</returns>
        T Transaction<T>(Func<ISqlSession, T> action);

        /// <summary>Apply the next migration and its version in one transaction.</summary>
        /// <param name="version">Positive consecutive schema version.</param>
        /// <param name="action">Schema and data changes for this version.</param>
        /// <returns>False when already applied, otherwise true after commit.</returns>
        bool Migrate(int version, Action<ISqlSession> action);
    }

    /// <summary>Connection settings copied when opening the database.</summary>
    public sealed class SqlOptions
    {
        /// <summary>Maximum SQLite lock wait in milliseconds.</summary>
        public int busyTimeoutMilliseconds
        { get; set; } = 5000;
    }

    /// <summary>A SQLite error retaining its numeric result code without exposing bound data.</summary>
    public sealed class SqlException : Exception
    {
        /// <summary>SQLite result or extended result code.</summary>
        public int resultCode
        { get; private set; }

        /// <summary>Create a native storage failure.</summary>
        /// <param name="code">SQLite error code.</param>
        /// <param name="message">Native diagnostic without SQL parameter values.</param>
        internal SqlException(int code, string message) : base(message)
        {
            resultCode = code;
        }
    }
}
