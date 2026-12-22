using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Oathx.Sql
{
    /// <summary>Pure managed SQLite facade with serialized calls and synchronous atomic transactions.</summary>
    public sealed class SqlDatabase : ISqlDatabase
    {
        /// <summary>Serializes complete operations, including entire transaction callbacks.</summary>
        private readonly object gate = new object();

        /// <summary>Owned native connection.</summary>
        private readonly SqlHandle handle;

        /// <summary>Keep the native authorization delegate alive for the connection lifetime.</summary>
        private readonly SqliteNative.Authorizer authorizer;

        /// <summary>Whether the current synchronous callback owns a transaction.</summary>
        private bool transactionActive;

        /// <summary>SQLite authorizes on the same thread during synchronous internal commands.</summary>
        [ThreadStatic]
        private static bool internalStatement;

        /// <summary>Successful Query and Scalar calls on this connection, including metadata reads.</summary>
        public long queryCount
        { get; private set; }

        /// <summary>Successful caller Execute statements, including later rolled-back work.</summary>
        public long writeCount
        { get; private set; }

        /// <summary>Elapsed Stopwatch ticks in successful COMMIT commands.</summary>
        public long commitTicks
        { get; private set; }

        /// <summary>Committed SQLite user_version managed by Migrate.</summary>
        public int schemaVersion
        {
            get
            {
                return checked((int)(long)Scalar("PRAGMA user_version"));
            }
        }

        /// <summary>Install connection ownership and native statement authorization.</summary>
        /// <param name="connection">Opened SQLite connection.</param>
        /// <param name="timeout">Validated lock timeout.</param>
        private SqlDatabase(SqlHandle connection, int timeout)
        {
            handle = connection;
            authorizer = Authorize;
            Check(SqliteNative.ExtendedCodes(handle, 1));
            Check(SqliteNative.BusyTimeout(handle, timeout));
            Check(SqliteNative.SetAuthorizer(handle, authorizer, IntPtr.Zero));
            ExecuteInternal("PRAGMA foreign_keys=ON");
        }

        /// <summary>Open or create a file-backed database, or an isolated in-memory database.</summary>
        /// <param name="path">File path or the exact :memory: identifier.</param>
        /// <param name="options">Optional settings copied before opening.</param>
        /// <returns>An owned connection that must be disposed.</returns>
        public static SqlDatabase Open(string path, SqlOptions options = null)
        {
            if (string.IsNullOrWhiteSpace(path) || path.IndexOf('\0') >= 0)
                throw new ArgumentException("A valid database path is required.", nameof(path));

            var timeout = options?.busyTimeoutMilliseconds ?? 5000;
            if (timeout < 0)
                throw new ArgumentOutOfRangeException(nameof(options));

            var filename = path == ":memory:" ? path : Path.GetFullPath(path);
            if (filename != ":memory:")
                Directory.CreateDirectory(Path.GetDirectoryName(filename));

            var result = SqliteNative.Open(Utf8(filename), out var pointer, 2 | 4 | 0x10000, IntPtr.Zero);
            var connection = new SqlHandle(pointer);
            try
            {
                if (result != 0)
                    throw new SqlException(result,
                        connection.IsInvalid ? "SQLite open failed." : ErrorText(connection));

                return new SqlDatabase(connection, timeout);
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        /// <summary>Execute one statement without returning result columns.</summary>
        /// <param name="sql">Single parameterized statement.</param>
        /// <param name="parameters">Values in SQLite binding-index order.</param>
        /// <returns>Total changed rows, including triggers and cascades.</returns>
        public long Execute(string sql, params object[] parameters)
        {
            lock (gate)
            {
                RequireOpen();
                var statement = Prepare(sql, parameters);
                try
                {
                    if (SqliteNative.ColumnCount(statement) != 0)
                        throw new InvalidOperationException("Use Query or Scalar for row-producing SQL.");

                    var before = SqliteNative.TotalChanges(handle);
                    ExpectDone(SqliteNative.Step(statement));

                    if (!internalStatement)
                        writeCount++;

                    return SqliteNative.TotalChanges(handle) - before;
                }
                finally
                {
                    SqliteNative.FinalizeStatement(statement);
                    GC.KeepAlive(authorizer);
                }
            }
        }

        /// <summary>Materialize a read-only query without leaking live SQLite rows.</summary>
        /// <param name="sql">Single read-only statement.</param>
        /// <param name="parameters">Values in SQLite binding-index order.</param>
        /// <returns>Detached immutable rows.</returns>
        public IReadOnlyList<SqlRow> Query(string sql, params object[] parameters)
        {
            lock (gate)
            {
                RequireOpen();
                var statement = Prepare(sql, parameters);
                try
                {
                    if (SqliteNative.ReadOnly(statement) == 0)
                        throw new InvalidOperationException("Query requires read-only SQL.");

                    var columns = new Dictionary<string, int>(StringComparer.Ordinal);
                    var count = SqliteNative.ColumnCount(statement);
                    for (var index = 0; index < count; index++)
                    {
                        var name = ReadText(SqliteNative.ColumnName(statement, index));
                        if (columns.ContainsKey(name))
                            throw new InvalidOperationException("Select unique column names using SQL aliases.");

                        columns.Add(name, index);
                    }

                    var rows = new List<SqlRow>();
                    var result = SqliteNative.Step(statement);
                    while (result == 100)
                    {
                        var values = new object[count];
                        for (var index = 0; index < count; index++)
                            values[index] = ReadValue(statement, index);
                        rows.Add(new SqlRow(columns, values));
                        result = SqliteNative.Step(statement);
                    }
                    ExpectDone(result);

                    queryCount++;

                    return rows.AsReadOnly();
                }
                finally
                {
                    SqliteNative.FinalizeStatement(statement);
                    GC.KeepAlive(authorizer);
                }
            }
        }

        /// <summary>Read the first column of the first row of a read-only query.</summary>
        /// <param name="sql">Single read-only statement.</param>
        /// <param name="parameters">Values in SQLite binding-index order.</param>
        /// <returns>A detached value, or null for no rows or SQL NULL.</returns>
        public object Scalar(string sql, params object[] parameters)
        {
            var rows = Query(sql, parameters);

            return rows.Count == 0 || rows[0].count == 0 ? null : rows[0][0];
        }

        /// <summary>Commit all callback work together or roll it back on any escaping exception.</summary>
        /// <param name="action">Synchronous work; do not wait for other threads using this database.</param>
        public void Transaction(Action<ISqlSession> action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            Transaction(session =>
            {
                action(session);

                return true;
            });
        }

        /// <summary>Commit synchronous work before returning its result to the caller.</summary>
        /// <typeparam name="T">Transaction result type.</typeparam>
        /// <param name="action">Synchronous work producing a detached result.</param>
        /// <returns>The result only after a successful commit.</returns>
        public T Transaction<T>(Func<ISqlSession, T> action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            lock (gate)
            {
                RequireOpen();
                if (transactionActive)
                    throw new InvalidOperationException("Nested transactions are not supported.");

                ExecuteInternal("BEGIN IMMEDIATE");
                transactionActive = true;
                try
                {
                    var result = action(this);
                    var started = Stopwatch.GetTimestamp();
                    ExecuteInternal("COMMIT");
                    commitTicks += Stopwatch.GetTimestamp() - started;

                    return result;
                }
                catch (Exception error)
                {
                    try
                    {
                        if (SqliteNative.AutoCommit(handle) == 0)
                            ExecuteInternal("ROLLBACK");
                    }
                    catch (Exception rollbackError)
                    {
                        throw new AggregateException("Transaction and rollback failed.", error, rollbackError);
                    }
                    throw;
                }
                finally
                {
                    transactionActive = false;
                }
            }
        }

        /// <summary>Atomically apply one consecutive migration and advance the stored schema version.</summary>
        /// <param name="version">Positive target version.</param>
        /// <param name="action">Synchronous schema and data changes.</param>
        /// <returns>Whether this migration was applied.</returns>
        public bool Migrate(int version, Action<ISqlSession> action)
        {
            if (version <= 0)
                throw new ArgumentOutOfRangeException(nameof(version));
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            return Transaction(session =>
            {
                var current = schemaVersion;
                if (current >= version)
                    return false;
                if (version != checked(current + 1))
                    throw new InvalidOperationException("Migrations must be consecutive.");

                action(session);
                var versionText = version.ToString(System.Globalization.CultureInfo.InvariantCulture);
                ExecuteInternal("PRAGMA user_version=" + versionText);

                return true;
            });
        }

        /// <summary>Close this connection after all active operations complete.</summary>
        public void Dispose()
        {
            lock (gate)
            {
                if (transactionActive)
                    throw new InvalidOperationException("Do not dispose inside a transaction callback.");

                handle.Dispose();
                GC.KeepAlive(authorizer);
            }
        }

        /// <summary>Compile exactly one statement and bind all supplied parameters.</summary>
        /// <param name="sql">Single SQL statement without embedded NUL.</param>
        /// <param name="parameters">Required parameter array.</param>
        /// <returns>An owned statement requiring finalization.</returns>
        private IntPtr Prepare(string sql, object[] parameters)
        {
            if (string.IsNullOrWhiteSpace(sql) || sql.IndexOf('\0') >= 0)
                throw new ArgumentException("A single SQL statement is required.", nameof(sql));
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters),
                    "Use an explicit object array for a SQL NULL value.");

            var bytes = Utf8(sql);
            var buffer = Marshal.AllocHGlobal(bytes.Length);
            var statement = IntPtr.Zero;
            try
            {
                Marshal.Copy(bytes, 0, buffer, bytes.Length);
                Check(SqliteNative.Prepare(handle, buffer, bytes.Length, out statement, out var tail));
                if (statement == IntPtr.Zero || !string.IsNullOrWhiteSpace(ReadText(tail)))
                    throw new ArgumentException(
                        "Only one SQL statement is allowed, with whitespace after its terminator.");
                if (SqliteNative.ParameterCount(statement) != parameters.Length)
                    throw new ArgumentException("SQL parameter count does not match supplied values.");

                for (var index = 0; index < parameters.Length; index++)
                    Bind(statement, index + 1, parameters[index]);

                return statement;
            }
            catch
            {
                if (statement != IntPtr.Zero)
                    SqliteNative.FinalizeStatement(statement);
                throw;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
                GC.KeepAlive(authorizer);
            }
        }

        /// <summary>Bind supported CLR values without culture conversion or lossy decimal coercion.</summary>
        /// <param name="statement">Prepared SQLite statement.</param>
        /// <param name="index">One-based binding index.</param>
        /// <param name="value">Null, Boolean, integer, finite real, string or byte array.</param>
        private void Bind(IntPtr statement, int index, object value)
        {
            int result;
            switch (value)
            {
                case null:
                    result = SqliteNative.BindNull(statement, index);
                    break;
                case bool boolean:
                    result = SqliteNative.BindInteger(statement, index, boolean ? 1 : 0);
                    break;
                case byte _:
                case sbyte _:
                case short _:
                case ushort _:
                case int _:
                case uint _:
                case long _:
                case ulong _:
                    result = SqliteNative.BindInteger(statement, index, Convert.ToInt64(value));
                    break;
                case float _:
                case double _:
                    var real = Convert.ToDouble(value);
                    if (double.IsNaN(real) || double.IsInfinity(real))
                        throw new ArgumentOutOfRangeException(nameof(value), "SQLite values must be finite.");

                    result = SqliteNative.BindReal(statement, index, real);
                    break;
                case string text:
                    var encoded = Utf8(text);
                    result = SqliteNative.BindText(
                        statement, index, encoded, encoded.Length - 1, SqliteNative.transient);
                    break;
                case byte[] blob:
                    result = blob.Length == 0 ? SqliteNative.BindEmptyBlob(statement, index, 0)
                        : SqliteNative.BindBlob(statement, index, blob, blob.Length, SqliteNative.transient);
                    break;
                default:
                    throw new ArgumentException(
                        "Unsupported SQL value. Store fixed-point/decimal as scaled Int64 or text.");
            }
            Check(result);
        }

        /// <summary>Copy a result column while its native row is valid.</summary>
        /// <param name="statement">Statement positioned on a result row.</param>
        /// <param name="index">Zero-based column index.</param>
        /// <returns>A detached CLR value.</returns>
        private static object ReadValue(IntPtr statement, int index)
        {
            switch (SqliteNative.ColumnType(statement, index))
            {
                case 1:
                    return SqliteNative.ColumnInteger(statement, index);
                case 2:
                    return SqliteNative.ColumnReal(statement, index);
                case 3:
                    var text = SqliteNative.ColumnText(statement, index);
                    var textBytes = ReadBytes(text, SqliteNative.ColumnBytes(statement, index));

                    return Encoding.UTF8.GetString(textBytes);
                case 4:
                    var blob = SqliteNative.ColumnBlob(statement, index);

                    return ReadBytes(blob, SqliteNative.ColumnBytes(statement, index));
                case 5:
                    return null;
                default:
                    throw new InvalidOperationException("Unknown SQLite storage class.");
            }
        }

        /// <summary>Allow library-controlled transaction SQL without exposing it to callers.</summary>
        /// <param name="sql">Constant internal command or validated integer version assignment.</param>
        private void ExecuteInternal(string sql)
        {
            internalStatement = true;
            try
            {
                Execute(sql);
            }
            finally
            {
                internalStatement = false;
            }
        }

        /// <summary>Prevent caller SQL from committing early or altering library-owned connection settings.</summary>
        /// <param name="state">Unused native context.</param>
        /// <param name="action">SQLite authorization action.</param>
        /// <param name="first">First action argument.</param>
        /// <param name="second">Second action argument.</param>
        /// <param name="database">Database name.</param>
        /// <param name="trigger">Trigger name.</param>
        /// <returns>SQLITE_OK for allowed operations, SQLITE_DENY otherwise.</returns>
#if UNITY_ANDROID && !UNITY_EDITOR
        [AOT.MonoPInvokeCallback(typeof(SqliteNative.Authorizer))]
#endif
        private static int Authorize(IntPtr state, int action, IntPtr first, IntPtr second,
            IntPtr database, IntPtr trigger)
        {
            if (internalStatement)
                return 0;
            if (action == 22 || action == 24 || action == 25 || action == 32)
                return 1;
            if (action == 19 && second != IntPtr.Zero)
            {
                switch (ReadText(first).ToLowerInvariant())
                {
                    case "table_info":
                    case "table_xinfo":
                    case "index_list":
                    case "index_info":
                    case "index_xinfo":
                    case "foreign_key_list":
                    case "foreign_key_check":
                    case "integrity_check":
                    case "quick_check":
                        return 0;
                    default:
                        return 1;
                }
            }

            return 0;
        }

        /// <summary>Reject connection use after disposal.</summary>
        private void RequireOpen()
        {
            if (handle.IsClosed || handle.IsInvalid)
                throw new ObjectDisposedException(nameof(SqlDatabase));
            if (transactionActive && SqliteNative.AutoCommit(handle) != 0)
                throw new InvalidOperationException(
                    "SQLite aborted the transaction; no further operations are allowed.");
        }

        /// <summary>Convert a native error into a stable managed exception.</summary>
        /// <param name="result">SQLite result code.</param>
        private void Check(int result)
        {
            if (result != 0)
                throw new SqlException(result, ErrorText(handle));
        }

        /// <summary>Require successful statement completion.</summary>
        /// <param name="result">Result of stepping the statement.</param>
        private void ExpectDone(int result)
        {
            if (result != 101)
                Check(result);
        }

        /// <summary>Read the current native connection diagnostic.</summary>
        /// <param name="connection">Live native connection.</param>
        /// <returns>A managed diagnostic string.</returns>
        private static string ErrorText(SqlHandle connection)
        {
            return ReadText(SqliteNative.Error(connection));
        }

        /// <summary>Encode a UTF-8 string with a terminating zero for the C ABI.</summary>
        /// <param name="value">Managed string.</param>
        /// <returns>UTF-8 bytes including the terminator.</returns>
        private static byte[] Utf8(string value)
        {
            return Encoding.UTF8.GetBytes(value + "\0");
        }

        /// <summary>Copy a null-terminated native UTF-8 string.</summary>
        /// <param name="pointer">Native text pointer, or zero.</param>
        /// <returns>The managed text, or an empty string for zero.</returns>
        private static string ReadText(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
                return string.Empty;

            var length = 0;
            while (Marshal.ReadByte(pointer, length) != 0)
                length++;

            return Encoding.UTF8.GetString(ReadBytes(pointer, length));
        }

        /// <summary>Copy native bytes before the next SQLite step or finalize.</summary>
        /// <param name="pointer">Native byte buffer.</param>
        /// <param name="length">Exact byte count.</param>
        /// <returns>A new byte array.</returns>
        private static byte[] ReadBytes(IntPtr pointer, int length)
        {
            var result = new byte[length];
            if (length > 0)
                Marshal.Copy(pointer, result, 0, length);

            return result;
        }
    }
}
