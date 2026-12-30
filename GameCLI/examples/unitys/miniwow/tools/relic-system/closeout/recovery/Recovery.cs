using System;
using System.IO;
using System.Threading;
using Newtonsoft.Json;

/// <summary>Entry point for an isolated Mono child. Never start this against an existing player directory.</summary>
internal static class Recovery
{
    private static int Main(string[] args)
    {
        try
        {
            if (!MiniwowStore.isolated || Path.GetFullPath(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"))
                != Path.GetFullPath(Path.Combine(args[1], "checkpoint")))
                throw new InvalidOperationException("Unexpected storage target.");
            RelicStorageChecks.Recover(args[0], args[1], args[2]);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            MiniwowStore.Close();
            File.WriteAllText(Path.Combine(args[1], args[2] + ".closed"), "normal close");
        }
    }
}

/// <summary>Reuse the existing test config reader and real task and village restoration.</summary>
internal static partial class RelicStorageChecks
{
    internal static void Recover(string config, string output, string phase)
    {
        Bind(config);
        var village = RestoreVillage();
        var type = typeof(HomeVillageEntity);
        bool Draw(long version) => (bool)type.GetMethod("TryDrawRelic", instance)
            .Invoke(village, new object[] { 1, version, 10 });
        bool Close(long version) => (bool)type.GetMethod("AcknowledgeRelicDraw", instance)
            .Invoke(village, new object[] { version });
        void Snapshot(string name)
        {
            var saved = Load();
            var receipt = type.GetMethod("CaptureRelicDraw", instance).Invoke(village, null);
            Check(JsonConvert.SerializeObject(saved.relicDraw?.pending) == JsonConvert.SerializeObject(receipt),
                "same persisted and presentable batch at " + name);
            File.WriteAllText(Path.Combine(output, name + ".json"),
                JsonConvert.SerializeObject(new { saved.items, saved.relicDraw }));
        }

        if (phase == "draw")
        {
            Check(Load().relicDraw == null && village.Count(190004) == 21, "original 21 tickets");
            Snapshot("before");
            Check(Draw(0), "real paid ten-draw committed");
            var batch = Load().relicDraw.pending;
            Check(batch.poolId == 1 && batch.cost == 10 && batch.results.Count == 10
                && village.Count(190004) == 11, "paid and settled before presentation");
            Snapshot("committed");
            Console.WriteLine("READY_TO_INTERRUPT");
            Console.Out.Flush();
            Thread.Sleep(60000);
            throw new TimeoutException("Supervisor did not interrupt this child.");
        }
        if (phase == "resume")
        {
            Check(Load().relicDraw.pending != null, "pending receipt restored after forced termination");
            Snapshot("restored");
            Check(!Draw(0) && !Draw(1) && !Close(0), "stale request, next draw and stale ack rejected");
            Snapshot("blocked");
            Check(Close(1) && !Close(1), "acknowledge exactly once");
            Snapshot("acknowledged");
            return;
        }
        if (phase != "verify")
            throw new InvalidOperationException(phase);

        Check(Load().relicDraw.pending == null && !Close(1) && !Draw(0), "no replay after second restart");
        Snapshot("final");
    }
}
