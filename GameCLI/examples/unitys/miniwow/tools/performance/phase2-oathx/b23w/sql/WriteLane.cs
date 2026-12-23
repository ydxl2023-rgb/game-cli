using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using Oathx.Sql;

/// <summary>One owner per connection. The producer alone submits, polls and closes this lane.</summary>
internal sealed class WriteLane : IDisposable
{
    /// <summary>One frozen operation and its timestamps. The owner hands it back through the results queue.</summary>
    internal sealed class Receipt
    {
        /// <summary>Monotonic stream position.</summary>
        internal readonly int sequence;

        /// <summary>Only detached data may be captured by this synchronous callback.</summary>
        private readonly Action<ISqlSession> execute;

        /// <summary>Producer submission tick.</summary>
        internal long sent;

        /// <summary>Owner invocation tick.</summary>
        internal long started;

        /// <summary>Successful return from BEGIN.</summary>
        internal long began;

        /// <summary>Callback completion tick.</summary>
        internal long written;

        /// <summary>Successful COMMIT duration.</summary>
        internal long commit;

        /// <summary>Completion or failure tick.</summary>
        internal long done;

        /// <summary>Worker managed thread identifier.</summary>
        internal int thread;

        /// <summary>Failure prevents publication of this and all subsequent entries.</summary>
        internal Exception failure;

        /// <summary>Create a fresh receipt for a detached command.</summary>
        /// <param name="index">Expected next sequence.</param>
        /// <param name="operation">Synchronous SQL only.</param>
        internal Receipt(int index, Action<ISqlSession> operation)
        {
            sequence = index;
            execute = operation;
        }

        /// <summary>Use the same transaction contract on both owners.</summary>
        /// <param name="database">Owner's open connection.</param>
        internal void Execute(SqlDatabase database)
        {
            thread = Thread.CurrentThread.ManagedThreadId;
            long before = database.commitTicks;
            started = Stopwatch.GetTimestamp();

            database.Transaction(session =>
            {
                began = Stopwatch.GetTimestamp();
                execute(session);
                written = Stopwatch.GetTimestamp();
            });

            done = Stopwatch.GetTimestamp();
            commit = database.commitTicks - before;
        }
    }

    /// <summary>Bound requests, running work and undelivered results together.</summary>
    private const int capacity = 8;

    /// <summary>FIFO commands from the sole producer.</summary>
    private readonly BlockingCollection<Receipt> requests = new BlockingCollection<Receipt>(capacity);

    /// <summary>Each result keeps its capacity slot until consumed.</summary>
    private readonly ConcurrentQueue<Receipt> results = new ConcurrentQueue<Receipt>();

    /// <summary>Owner thread, absent in the control.</summary>
    private readonly Thread worker;

    /// <summary>Fresh isolated database path.</summary>
    private readonly string path;

    /// <summary>Only the owner accesses the connection.</summary>
    private SqlDatabase database;

    /// <summary>First error closes admission until recovery in a new lane.</summary>
    private volatile Exception error;

    /// <summary>Last accepted sequence.</summary>
    private int accepted;

    /// <summary>Last result removed, including rejections from failed predecessors.</summary>
    private int consumed;

    /// <summary>Closed lanes cannot be reused.</summary>
    private bool closed;

    /// <summary>Connection ready, or first admission will be refused after open failure.</summary>
    internal volatile bool ready;

    /// <summary>Unreported operations including running and completed work.</summary>
    internal int outstanding => accepted - consumed;

    /// <summary>Return the first worker error.</summary>
    internal Exception fault => error;

    /// <summary>Launch a worker or open on this thread for the synchronous control.</summary>
    /// <param name="file">Private test database.</param>
    /// <param name="background">Use a single dedicated worker.</param>
    internal WriteLane(string file, bool background)
    {
        path = file;
        if (background)
        {
            worker = new Thread(Run) { IsBackground = true, Name = "SQLite replay" };
            worker.Start();
        }
        else
            Open();
    }

    /// <summary>Match production lock wait and durability.</summary>
    private void Open()
    {
        database = SqlDatabase.Open(path, new SqlOptions { busyTimeoutMilliseconds = 100 });
        ready = true;
    }

    /// <summary>Reject stale, duplicate and excess commands without blocking.</summary>
    /// <param name="item">Next command of the frozen sequence.</param>
    /// <returns>Admission only, never durable success.</returns>
    internal bool TrySubmit(Receipt item)
    {
        if (closed || !ready || error != null || item.sequence != accepted + 1 || outstanding == capacity)
            return false;

        item.sent = Stopwatch.GetTimestamp();
        if (worker == null)
            Apply(item);
        else if (!requests.TryAdd(item))
            return false;

        accepted++;

        return true;
    }

    /// <summary>Deliver failures separately from confirmed commits.</summary>
    /// <param name="item">Owner's completion record.</param>
    /// <returns>Whether a result is available.</returns>
    internal bool Poll(out Receipt item)
    {
        if (!results.TryDequeue(out item))
            return false;

        if (item.sequence != ++consumed)
            throw new InvalidOperationException("Out-of-order result.");

        return true;
    }

    /// <summary>Do not execute dependents of an unsuccessful operation.</summary>
    /// <param name="item">Next FIFO command.</param>
    private void Apply(Receipt item)
    {
        try
        {
            if (error == null)
                item.Execute(database);
            else
                item.failure = new OperationCanceledException("Prior command failed.");
        }
        catch (Exception exception)
        {
            item.failure = error = exception;
        }

        if (item.failure != null)
            item.done = Stopwatch.GetTimestamp();

        results.Enqueue(item);
    }

    /// <summary>Release the connection on the same thread that opened it.</summary>
    private void Run()
    {
        try
        {
            Open();
            foreach (var item in requests.GetConsumingEnumerable())
                Apply(item);
        }
        catch (Exception exception)
        {
            error = exception;
        }
        finally
        {
            database?.Dispose();
        }
    }

    /// <summary>Stop admission and drain. Poll final receipts before reconciling.</summary>
    public void Dispose()
    {
        if (closed)
            return;

        closed = true;
        requests.CompleteAdding();
        if (worker == null)
            database.Dispose();
        else
            worker.Join();

        requests.Dispose();
    }
}
