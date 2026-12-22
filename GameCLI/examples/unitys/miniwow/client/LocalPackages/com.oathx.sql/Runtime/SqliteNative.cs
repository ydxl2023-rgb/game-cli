using System;
using System.Runtime.InteropServices;

namespace Oathx.Sql
{
    /// <summary>Minimal SQLite C ABI; all statements are owned and finalized by SqlDatabase.</summary>
    internal static class SqliteNative
    {
        /// <summary>Native module provided by the package platform plugin.</summary>
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string library = "oathx_sqlite3";
#else
        private const string library = "sqlite3";
#endif

        /// <summary>SQLite transient binding asks SQLite to copy managed byte buffers immediately.</summary>
        internal static readonly IntPtr transient = new IntPtr(-1);

        /// <summary>SQLite compile-time authorization callback.</summary>
        /// <param name="state">Application context.</param>
        /// <param name="action">SQLite authorizer operation.</param>
        /// <param name="first">First operation argument.</param>
        /// <param name="second">Second operation argument.</param>
        /// <param name="database">Database name.</param>
        /// <param name="trigger">Trigger name.</param>
        /// <returns>SQLITE_OK or SQLITE_DENY.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate int Authorizer(IntPtr state, int action, IntPtr first, IntPtr second,
            IntPtr database, IntPtr trigger);

        /// <summary>Call sqlite3_open_v2 using the SQLite C calling convention.</summary>
        /// <param name="filename">Native filename argument.</param>
        /// <param name="database">Native database argument.</param>
        /// <param name="flags">Native flags argument.</param>
        /// <param name="vfs">Native vfs argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Open(byte[] filename, out IntPtr database, int flags, IntPtr vfs);

        /// <summary>Call sqlite3_close_v2 using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_close_v2", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Close(IntPtr database);

        /// <summary>Call sqlite3_busy_timeout using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <param name="milliseconds">Native milliseconds argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_busy_timeout", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BusyTimeout(SqlHandle database, int milliseconds);

        /// <summary>Call sqlite3_extended_result_codes using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <param name="enabled">Native enabled argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_extended_result_codes", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ExtendedCodes(SqlHandle database, int enabled);

        /// <summary>Call sqlite3_errmsg using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <returns>Native IntPtr result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_errmsg", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr Error(SqlHandle database);

        /// <summary>Call sqlite3_prepare_v2 using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <param name="sql">Native sql argument.</param>
        /// <param name="length">Native length argument.</param>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="tail">Native tail argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_prepare_v2", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Prepare(
            SqlHandle database, IntPtr sql, int length, out IntPtr statement, out IntPtr tail);

        /// <summary>Call sqlite3_step using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_step", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Step(IntPtr statement);

        /// <summary>Call sqlite3_finalize using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_finalize", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int FinalizeStatement(IntPtr statement);

        /// <summary>Call sqlite3_bind_parameter_count using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_parameter_count", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ParameterCount(IntPtr statement);

        /// <summary>Call sqlite3_bind_null using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_null", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindNull(IntPtr statement, int index);

        /// <summary>Call sqlite3_bind_int64 using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <param name="value">Native value argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_int64", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindInteger(IntPtr statement, int index, long value);

        /// <summary>Call sqlite3_bind_double using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <param name="value">Native value argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_double", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindReal(IntPtr statement, int index, double value);

        /// <summary>Call sqlite3_bind_text using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <param name="value">Native value argument.</param>
        /// <param name="length">Native length argument.</param>
        /// <param name="destructor">Native destructor argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_text", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindText(IntPtr statement, int index, byte[] value, int length, IntPtr destructor);

        /// <summary>Call sqlite3_bind_blob using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <param name="value">Native value argument.</param>
        /// <param name="length">Native length argument.</param>
        /// <param name="destructor">Native destructor argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_blob", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindBlob(IntPtr statement, int index, byte[] value, int length, IntPtr destructor);

        /// <summary>Call sqlite3_bind_zeroblob using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <param name="length">Native length argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_bind_zeroblob", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindEmptyBlob(IntPtr statement, int index, int length);

        /// <summary>Call sqlite3_column_count using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_count", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ColumnCount(IntPtr statement);

        /// <summary>Call sqlite3_column_name using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native IntPtr result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_name", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr ColumnName(IntPtr statement, int index);

        /// <summary>Call sqlite3_column_type using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_type", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ColumnType(IntPtr statement, int index);

        /// <summary>Call sqlite3_column_int64 using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native long result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_int64", CallingConvention = CallingConvention.Cdecl)]
        internal static extern long ColumnInteger(IntPtr statement, int index);

        /// <summary>Call sqlite3_column_double using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native double result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_double", CallingConvention = CallingConvention.Cdecl)]
        internal static extern double ColumnReal(IntPtr statement, int index);

        /// <summary>Call sqlite3_column_text using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native IntPtr result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_text", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr ColumnText(IntPtr statement, int index);

        /// <summary>Call sqlite3_column_blob using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native IntPtr result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_blob", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr ColumnBlob(IntPtr statement, int index);

        /// <summary>Call sqlite3_column_bytes using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <param name="index">Native index argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_column_bytes", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ColumnBytes(IntPtr statement, int index);

        /// <summary>Call sqlite3_total_changes64 using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <returns>Native long result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_total_changes64", CallingConvention = CallingConvention.Cdecl)]
        internal static extern long TotalChanges(SqlHandle database);

        /// <summary>Call sqlite3_stmt_readonly using the SQLite C calling convention.</summary>
        /// <param name="statement">Native statement argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_stmt_readonly", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ReadOnly(IntPtr statement);

        /// <summary>Call sqlite3_get_autocommit using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_get_autocommit", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AutoCommit(SqlHandle database);

        /// <summary>Call sqlite3_set_authorizer using the SQLite C calling convention.</summary>
        /// <param name="database">Native database argument.</param>
        /// <param name="callback">Native callback argument.</param>
        /// <param name="state">Native state argument.</param>
        /// <returns>Native int result.</returns>
        [DllImport(library, EntryPoint = "sqlite3_set_authorizer", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SetAuthorizer(SqlHandle database, Authorizer callback, IntPtr state);
    }

    /// <summary>Releases the native database even when its managed owner is abandoned.</summary>
    internal sealed class SqlHandle : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Take ownership of a native connection.</summary>
        /// <param name="value">SQLite connection pointer.</param>
        internal SqlHandle(IntPtr value) : base(true)
        {
            SetHandle(value);
        }

        /// <summary>Release the native connection during disposal or finalization.</summary>
        /// <returns>Whether SQLite accepted the close.</returns>
        protected override bool ReleaseHandle()
        {
            return SqliteNative.Close(handle) == 0;
        }
    }
}
