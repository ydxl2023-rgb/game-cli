using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Oathx.Sql;

/// <summary>Destructive failures are restricted to this runner's synthetic temporary stores.</summary>
internal static class FaultChecks
{
    /// <summary>Require exact accounting.</summary>
    /// <param name="ok">Invariant under test.</param>
    private static void Require(bool ok)
    {
        if (!ok)
            throw new InvalidDataException("Unexpected storage state.");
    }

    /// <summary>Start a new isolated test store.</summary>
    /// <param name="path">Never an input path.</param>
    private static void Initialize(string path)
    {
        using var database = SqlDatabase.Open(path);
        database.Execute("CREATE TABLE wallet(balance INTEGER CHECK(balance>=0))");
        database.Execute("INSERT INTO wallet VALUES(100)");
        database.Execute("CREATE TABLE receipts(id INTEGER PRIMARY KEY)");
    }

    /// <summary>Check committed state after reconnect.</summary>
    /// <param name="path">Synthetic store.</param>
    /// <param name="count">Last successful receipt.</param>
    private static void Verify(string path, int count)
    {
        using var database = SqlDatabase.Open(path);
        Require((long)database.Scalar("SELECT balance FROM wallet") == 100 - count);
        Require((long)database.Scalar("SELECT count(*) FROM receipts") == count);
        Require((long)database.Scalar("SELECT coalesce(max(id),0) FROM receipts") == count);
        Require((string)database.Scalar("PRAGMA integrity_check") == "ok");
        Console.WriteLine($"reopen verified receipts={count} balance={100 - count}");
    }

    /// <summary>Run a debit and unique receipt atomically.</summary>
    /// <param name="id">Receipt number.</param>
    /// <param name="fault">Optional interruption point.</param>
    /// <returns>Frozen command.</returns>
    private static WriteLane.Receipt Debit(int id, string fault = "")
    {
        return new WriteLane.Receipt(id, sql =>
        {
            sql.Execute("UPDATE wallet SET balance=balance-1");
            if (fault == "before")
                Environment.Exit(71);
            if (fault == "write")
                sql.Execute("UPDATE missing_table SET balance=0");

            sql.Execute("INSERT INTO receipts VALUES(?)", id);
        });
    }

    /// <summary>Open a worker with a bounded setup time.</summary>
    /// <param name="path">Private fixture.</param>
    /// <returns>Ready owner.</returns>
    private static WriteLane Start(string path)
    {
        var lane = new WriteLane(path, true);
        Require(SpinWait.SpinUntil(() => lane.ready || lane.fault != null, 5000) && lane.ready);

        return lane;
    }

    /// <summary>Disconnect a new process inside or immediately after its transaction.</summary>
    /// <param name="which">Crash boundary.</param>
    private static void Interrupt(string which)
    {
        string path = Path.GetFullPath(which + ".db");
        Initialize(path);

        var process = new ProcessStartInfo(Environment.ProcessPath);
        if (Path.GetFileNameWithoutExtension(process.FileName) == "dotnet")
            process.ArgumentList.Add(typeof(FaultChecks).Assembly.Location);

        process.ArgumentList.Add(which);
        process.Environment["FAULT_RUN"] = Environment.CurrentDirectory;
        using var child = Process.Start(process);
        Require(child.WaitForExit(10000) && child.ExitCode == (which == "before" ? 71 : 72));
        Console.WriteLine($"{which} interrupted {child.ExitCode}");
        Verify(path, which == "before" ? 0 : 1);

        using var retry = Start(path);
        Require(retry.TrySubmit(Debit(1)));
        retry.Dispose();
        Require(retry.Poll(out var response) && (response.failure == null) == (which == "before"));
        Verify(path, 1);
    }

    /// <summary>Exercise admission, failure fencing, acknowledgement loss and restart.</summary>
    /// <param name="args">Internal child boundary only.</param>
    private static void Main(string[] args)
    {
        if (args.Length != 0)
        {
            Require(args.Length == 1 && (args[0] == "before" || args[0] == "after"));
            Require(Environment.GetEnvironmentVariable("FAULT_RUN") == Environment.CurrentDirectory);
            Require(Path.GetFileName(Environment.CurrentDirectory).StartsWith("sql-fault-"));
            using var child = Start(Path.GetFullPath(args[0] + ".db"));
            Require(child.TrySubmit(Debit(1, args[0])));
            child.Dispose();
            Require(child.fault == null);
            Environment.Exit(72);
        }

        Environment.CurrentDirectory = Directory.CreateTempSubdirectory("sql-fault-").FullName;
        Console.WriteLine(Environment.CurrentDirectory);
        string path = Path.GetFullPath("fault.db");
        Initialize(path);
        using var gate = new ManualResetEventSlim();
        using var pending = Start(path);

        Require(pending.TrySubmit(new WriteLane.Receipt(1, sql =>
        {
            Require(gate.Wait(5000));
            sql.Execute("UPDATE wallet SET balance=balance-1");
            sql.Execute("INSERT INTO receipts VALUES(1)");
        })));

        Require(!pending.TrySubmit(Debit(1)) && !pending.Poll(out _));
        for (int i = 2; i <= 8; i++)
            Require(pending.TrySubmit(Debit(i)));

        Require(!pending.TrySubmit(Debit(9)));
        gate.Set();
        pending.Dispose();
        Require(!pending.TrySubmit(Debit(9)));
        for (int i = 1; i <= 8; i++)
            Require(pending.Poll(out var result) && result.sequence == i && result.failure == null);

        Console.WriteLine("pause publication, duplicate, capacity, ordered drain, closed admission");
        Verify(path, 8);
        using var blocker = SqlDatabase.Open(path);
        using var busy = Start(path);

        blocker.Transaction(sql =>
        {
            Require(busy.TrySubmit(Debit(1)));
            busy.Dispose();
            Require(busy.Poll(out var failed) && failed.failure is SqlException ex && (ex.resultCode & 255) == 5);
        });

        Console.WriteLine("busy");
        Verify(path, 8);
        gate.Reset();
        using var broken = Start(path);

        Require(broken.TrySubmit(new WriteLane.Receipt(1, sql =>
        {
            Require(gate.Wait(5000));
            sql.Execute("UPDATE wallet SET balance=balance-1");
            sql.Execute("INSERT INTO receipts VALUES(1)");
        })));

        Require(broken.TrySubmit(Debit(2)));
        gate.Set();
        broken.Dispose();
        Require(broken.Poll(out var first) && first.failure is SqlException fault && (fault.resultCode & 255) == 19);
        Require(broken.Poll(out var second) && second.failure is OperationCanceledException);
        Console.WriteLine("constraint rollback, dependent cancelled");
        Verify(path, 8);
        using var write = Start(path);
        Require(write.TrySubmit(Debit(1, "write")));
        write.Dispose();
        Require(write.Poll(out var failure) && failure.failure is SqlException);
        Console.WriteLine("invalid write rollback");
        Verify(path, 8);
        string noJournal = Path.GetFullPath("journal.db");
        Initialize(noJournal);
        using var journal = Start(noJournal);
        Directory.CreateDirectory(noJournal + "-journal");
        Require(journal.TrySubmit(Debit(1)));
        journal.Dispose();
        Require(journal.Poll(out var reply) && reply.failure is SqlException);
        Console.WriteLine("journal unavailable SQLite code=" + ((SqlException)reply.failure).resultCode);
        Directory.Move(noJournal + "-journal", noJournal + "-evidence");
        Verify(noJournal, 0);
        string lost = Path.GetFullPath("lost.db");
        Initialize(lost);
        using var callback = Start(lost);
        Require(callback.TrySubmit(Debit(1)));
        callback.Dispose();
        Require(callback.Poll(out var success) && success.failure == null);
        try
        {
            throw new IOException("simulated publish failure after commit");
        }
        catch (IOException error)
        {
            Console.WriteLine(error.Message);
            Verify(lost, 1);
        }

        Interrupt("before");
        Interrupt("after");
    }
}
