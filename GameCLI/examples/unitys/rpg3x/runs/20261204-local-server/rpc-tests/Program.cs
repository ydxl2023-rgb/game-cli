using Oathx.Rpc;
class Program
{
    static int count;
    static void Check(bool value, string name)
    {
        if (!value)
            throw new Exception(name);
        count++;
        Console.WriteLine("PASS " + name);
    }
    static async Task Main()
    {
        var caller = Environment.CurrentManagedThreadId;
        var thread = 0;
        var cleanup = 0;
        var order = new List<int>();
        var entered = new ManualResetEventSlim();
        var release = new ManualResetEventSlim();
        var rpc = new XLocalRpc<int, int>(value =>
        {
            thread = Environment.CurrentManagedThreadId;
            order.Add(value);
            if (value == 1)
            {
                entered.Set();
                release.Wait();
            }
            if (value == -1)
                throw new ArgumentException("expected");
            return value * 2;
        }, () => cleanup = Environment.CurrentManagedThreadId, 2);
        var first = rpc.CallAsync(1);
        Check(entered.Wait(5000), "worker started");
        var second = rpc.CallAsync(2);
        var third = rpc.CallAsync(3);
        var full = rpc.CallAsync(4);
        Check(full.IsFaulted, "queue full explicit");
        release.Set();
        Check(await first == 2 && await second == 4 && await third == 6, "correlated responses");
        Check(thread != caller && order.SequenceEqual(new[] {1,2,3}), "worker thread and FIFO");
        try { await rpc.CallAsync(-1); } catch (ArgumentException) { count++; }
        Check(await rpc.CallAsync(5) == 10, "continues after failure");
        rpc.Dispose();
        Check(cleanup == thread, "cleanup worker");
        Check(rpc.CallAsync(6).IsFaulted, "closed rejects");
        rpc.Dispose();
        for (var round = 0; round < 50; round++)
        {
            var channel = new XLocalRpc<int,int>(v => v, capacity: 4);
            var tasks = new System.Collections.Concurrent.ConcurrentBag<Task<int>>();
            var producers = Enumerable.Range(0,8).Select(i => Task.Run(() => tasks.Add(channel.CallAsync(i)))).ToArray();
            var close = Task.Run(channel.Dispose);
            await Task.WhenAll(producers);
            await close;
            Check(tasks.All(t => t.IsCompleted), "shutdown race completes every request");
        }
        Console.WriteLine("Assertions=" + count);
    }
}
