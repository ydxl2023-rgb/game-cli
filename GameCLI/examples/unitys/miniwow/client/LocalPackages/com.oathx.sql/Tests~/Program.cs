using Oathx.Sql;

/// <summary>Runs standalone acceptance against the bundled SQLite implementation.</summary>
internal static class Program
{
    /// <summary>Number of successful acceptance assertions.</summary>
    private static int count;

    /// <summary>Exercise database operations using one isolated temporary file.</summary>
    /// <returns>A task completed when all acceptance checks finish.</returns>
    private static async Task Main()
    {
        var path = Path.Combine(Path.GetTempPath(), "sql-" + Guid.NewGuid() + ".db");
        try
        {
            using (var db = SqlDatabase.Open(path))
            {
                Check(db.schemaVersion == 0, "initial version");
                Check(db.Migrate(1, session => session.Execute(
                    "CREATE TABLE items(id INTEGER PRIMARY KEY,name TEXT,n INTEGER,r REAL,b BLOB,empty BLOB,opt TEXT)")),
                    "migration");
                Check(db.Query("PRAGMA table_info(items)").Count == 7, "read metadata pragma");
                Check(!db.Migrate(1, session => throw new Exception()), "migration once");
                Reject(() => db.Migrate(3, session => { }), "migration gap");

                var text = "\u9a91\u58eb\ud83d\ude00' OR 1=1;--\0end";
                var bytes = new byte[] { 0, 1, 255 };
                Check(db.Execute("INSERT INTO items VALUES(?,?,?,?,?,?,?)",
                    1, text, long.MaxValue, 1.25, bytes, Array.Empty<byte>(), null) == 1, "insert");
                bytes[0] = 99;

                var row = db.Query("SELECT * FROM items")[0];
                Check(row.GetString("name") == text, "unicode injection NUL");
                Check(row.GetInt64("n") == long.MaxValue && row.GetDouble("r") == 1.25, "numeric precision");
                Check(row.GetBlob("b")[0] == 0 && row.GetBlob("empty").Length == 0 && row.IsNull("opt"), "blob null");
                var copy = row.GetBlob("b");
                copy[0] = 99;
                Check(row.GetBlob("b")[0] == 0, "blob copy");
                Check((long)db.Scalar("SELECT ?", true) == 1, "bool");

                Reject(() => db.Query("SELECT ?"), "missing parameter");
                Reject(() => db.Query("SELECT 1", 2), "extra parameter");
                Reject(() => db.Query("SELECT ?", 1.2m), "decimal");
                Reject(() => db.Query("SELECT ?", double.NaN), "NaN");
                Reject(() => db.Query("SELECT ?", ulong.MaxValue), "unsigned overflow");
                Reject(() => db.Execute("INSERT INTO items(id) VALUES(2); DELETE FROM items"), "multiple statements");
                Check((long)db.Scalar("SELECT count(*) FROM items") == 1, "tail no writes");
                Reject(() => db.Query("DELETE FROM items"), "query mutation");
                Reject(() => db.Execute("BEGIN"), "manual transaction");
                Reject(() => db.Execute("PRAGMA user_version=99"), "manual version");

                Reject(() => db.Transaction(session =>
                {
                    session.Execute("INSERT INTO items(id) VALUES(2)");
                    throw new Exception();
                }), "rollback");
                Check((long)db.Scalar("SELECT count(*) FROM items") == 1, "rollback count");
                Reject(() => db.Transaction(session => db.Transaction(nested => { })), "nested transaction");
                Reject(() => db.Migrate(2, session =>
                {
                    session.Execute("CREATE TABLE doomed(id INTEGER)");
                    throw new Exception();
                }), "migration rollback");
                Check(db.schemaVersion == 1
                    && (long)db.Scalar("SELECT count(*) FROM sqlite_master WHERE name='doomed'") == 0,
                    "atomic schema version");
                Reject(() => db.Transaction(session =>
                {
                    try
                    {
                        session.Execute("INSERT OR ROLLBACK INTO items(id) VALUES(1)");
                    }
                    catch
                    {
                        // Swallow the initial failure to verify subsequent writes remain forbidden.
                    }
                    session.Execute("INSERT INTO items(id) VALUES(77)");
                }), "engine rollback aborts transaction");
                Check((long)db.Scalar("SELECT count(*) FROM items WHERE id=77") == 0,
                    "no autocommit after engine rollback");
                Reject(() => db.Transaction(session => db.Dispose()), "dispose callback rejected");
                db.Execute("CREATE TABLE child(id INTEGER REFERENCES items(id))");
                Reject(() => db.Execute("INSERT INTO child VALUES(99)"), "FK");

                db.Execute("CREATE TABLE deferred(id INTEGER REFERENCES items(id) DEFERRABLE INITIALLY DEFERRED)");
                var beforeTicks = db.commitTicks;
                var reachedCommit = false;

                Reject(() => db.Transaction(session =>
                {
                    session.Execute("INSERT INTO items(id) VALUES(9)");
                    session.Execute("INSERT INTO deferred VALUES(999)");
                    reachedCommit = true;
                }), "deferred FK rejects commit");

                Check(reachedCommit && db.commitTicks == beforeTicks, "callback completed before failed commit");
                Check((long)db.Scalar("SELECT count(*) FROM items WHERE id=9") == 0, "failed commit rolled back");
                using (var other = SqlDatabase.Open(path, new SqlOptions { busyTimeoutMilliseconds = 10 }))
                {
                    var blocked = false;

                    db.Transaction(session =>
                    {
                        try
                        {
                            other.Transaction(write => write.Execute("INSERT INTO items(id) VALUES(8)"));
                        }
                        catch (SqlException error)
                        {
                            blocked = (error.resultCode & 255) == 5;
                        }
                    });

                    Check(blocked, "second writer SQLITE_BUSY");
                    Check((long)other.Scalar("SELECT count(*) FROM items WHERE id=8") == 0, "no busy insert");
                }

                var reads = db.queryCount;
                var writes = db.writeCount;

                db.Transaction(session =>
                {
                    session.Execute("UPDATE items SET n=? WHERE id=?", long.MaxValue, 1);
                    session.Scalar("SELECT n FROM items WHERE id=?", 1);
                });

                Check(db.queryCount == reads + 1 && db.writeCount == writes + 1 && db.commitTicks > beforeTicks,
                    "connection metrics");
                var entered = new ManualResetEventSlim();
                var release = new ManualResetEventSlim();
                var writer = Task.Run(() => db.Transaction(session =>
                {
                    session.Execute("INSERT INTO items(id) VALUES(3)");
                    entered.Set();
                    release.Wait(5000);
                }));
                Check(entered.Wait(5000), "writer");
                var reader = Task.Run(() => db.Scalar("SELECT count(*) FROM items"));
                await Task.Delay(100);
                Check(!reader.IsCompleted, "concurrent isolation");
                release.Set();
                await writer;
                Check((long)await reader == 2, "committed read");
                var rows = db.Query("SELECT id FROM items ORDER BY id");
                Check(rows[0].GetInt64("id") == 1 && rows[1].GetInt64("id") == 3, "shared column ordinals");
                Check((string)db.Scalar("PRAGMA integrity_check") == "ok", "integrity check");
                Console.WriteLine("SQLite " + db.Scalar("SELECT sqlite_version()") + " journal="
                    + db.Scalar("SELECT journal_mode FROM pragma_journal_mode") + " synchronous=" + db.Scalar("PRAGMA synchronous"));
            }

            using (var db = SqlDatabase.Open(path))
            {
                Check((long)db.Scalar("SELECT count(*) FROM items") == 2 && db.schemaVersion == 1, "disk reopen");
            }

            var closed = SqlDatabase.Open(path);
            closed.Dispose();
            closed.Dispose();
            Reject(() => closed.Query("SELECT 1"), "disposed");
            File.Delete(path);
            Check(!File.Exists(path), "released handles");
            Console.WriteLine("Assertions=" + count);
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                if (File.Exists(path + suffix))
                    File.Delete(path + suffix);
            }
        }
    }

    /// <summary>Record an assertion or fail the test run.</summary>
    /// <param name="condition">Required condition.</param>
    /// <param name="name">Diagnostic name.</param>
    private static void Check(bool condition, string name)
    {
        if (!condition)
            throw new Exception(name);

        count++;
        Console.WriteLine("PASS " + name);
    }

    /// <summary>Verify that an invalid operation raises an exception.</summary>
    /// <param name="action">Operation expected to fail.</param>
    /// <param name="name">Diagnostic name.</param>
    private static void Reject(Action action, string name)
    {
        var rejected = false;
        try
        {
            action();
        }
        catch
        {
            rejected = true;
        }
        Check(rejected, name);
    }
}
