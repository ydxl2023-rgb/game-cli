# Oathx SQL

SQLite storage for a local service. Runtime is pure C#, with no UnityEngine, Entity, Battle, JSON or RPC dependencies. This package does not implement LocalServer or migrate existing hero saves.

## Supported deployment

Version 0.1 bundles official SQLite 3.54.1 for **Windows x64 Editor / Windows x64 Mono Player**. Other platforms and IL2CPP are not supported by this release; the build validator rejects them instead of shipping a missing backend. See native-provenance.json and THIRD-PARTY-NOTICES.md for origin and verified hashes.

Install via Unity Package Manager `file:../LocalPackages/com.oathx.sql`. Use namespace `Oathx.Sql` and dispose each connection.

## Example

```csharp
using (ISqlDatabase database = SqlDatabase.Open(databasePath))
{
    database.Migrate(1, session =>
    {
        session.Execute(
            "CREATE TABLE heroes(id INTEGER PRIMARY KEY, configuration_id INTEGER NOT NULL, level INTEGER NOT NULL)");
    });

    database.Transaction(session =>
    {
        session.Execute("INSERT INTO heroes(id, configuration_id, level) VALUES(?,?,?)", 1, 10001, 1);
    });

    var rows = database.Query("SELECT id, level FROM heroes WHERE id=?", 1);
    if (rows.Count > 0)
    {
        long level = rows[0].GetInt64("level");
    }
}
```

This is an API example, not a production schema or automatic data migration. SQL runs synchronously on the calling thread. The current local server posts committed replies through RPC for client dispatch; the transaction API does not create a worker or asynchronous task.

## API and storage contract

- `Open(path, options)` opens/creates a file and parent directory. Exact `:memory:` creates an isolated memory database. Foreign keys are enabled; SQLite lock wait defaults to 5000ms.
- `Execute(sql, parameters)` returns total changed rows including trigger/cascade effects; DDL yields zero. Use one statement per call. Row-producing statements are rejected.
- `Query` materializes read-only results; `Scalar` returns the first value or null. Query does not execute INSERT/UPDATE RETURNING. Use unique column aliases. Rows are detached and BLOBs copied on access.
- Binding supports null, Boolean (INTEGER 0/1), integers within signed Int64, finite float/double, UTF-8 strings and byte arrays. Empty BLOB differs from NULL. Parameters are bound in SQLite index order; `?` placeholders are the recommended convention. Count mismatches fail before execution.
- Decimal, arbitrary objects, DateTime, Guid and enums are not implicitly serialized or coerced. Persist fixed-point raw values or scaled amounts as Int64; use explicit text formats where appropriate. SQLite REAL is not exact decimal storage.
- `Transaction<T>(Func<ISqlSession, T>)` returns its result only after successful commit; callback or commit failures roll back and throw without returning a result. Use `database.Transaction(Read)` for a named synchronous reader. The Action overload delegates to this same transaction implementation.
- `Transaction(Action<ISqlSession>)` owns BEGIN IMMEDIATE / COMMIT / ROLLBACK. Calls on one connection are serialized, and the lock covers the entire callback. Nested transactions and disposal inside callbacks are rejected. A database-aborted transaction cannot silently continue in autocommit mode, even if the callback catches the original statement error.
- `Migrate(version, action)` advances `PRAGMA user_version` together with schema/data changes in one transaction. Versions start at 1, must be consecutive, and already-applied versions are skipped. Applications must explicitly check for databases newer than their supported maximum if they require downgrade protection.
- Use synchronous callbacks. **Do not use async lambdas or dispatch/wait for another thread using the same connection inside a transaction.** Await service requests outside the database transaction. Cross-connection contention is handled by SQLite and the configured timeout.
- Caller SQL cannot issue transaction/savepoint commands, ATTACH/DETACH or mutate PRAGMA settings. Read-only metadata PRAGMAs with arguments are permitted. This preserves the facade's transaction/version contract; it is not a sandbox for arbitrary user-authored SQL.
- Only whitespace may follow a statement terminator; additional statements and trailing comments after the terminator are rejected. SQL embedded NUL is rejected; bound text may contain NUL.
- Native statements are finalized in finally blocks; the connection uses SafeHandle. SqlException exposes SQLite resultCode. No hidden retries of business writes occur.

## Responsibility boundary

The caller owns table design, authoritative business validation, request IDs/idempotency, account separation and main-thread delivery. LocalServer should invoke this library behind its RPC handlers. Existing HomeEntity/HeroStore file saves remain intact until a separately implemented transactional import is accepted.

## Validation

`Tests~` contains a standalone actual-SQLite acceptance runner. Product evidence and Unity/Player checks are under `rpg3x/runs/20261204-sql`. Unsupported platform support is not inferred from pure C# compilation.

Official API references: https://www.sqlite.org/c3ref/open.html, https://www.sqlite.org/c3ref/bind_blob.html, https://www.sqlite.org/c3ref/prepare.html, https://www.sqlite.org/c3ref/set_authorizer.html.

Windows x64 Mono standalone validation: build succeeded with zero errors; player exit code 0; actual SQLite 3.54.1 worker-thread CRUD, rollback, migration, Unicode/Int64 and file reopen all passed. Evidence: runs/20261204-sql/build-result.txt and player.log.
