using System;
using System.IO;
using System.Reflection;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Run only the detached production ledger against a read-only historical checkpoint.</summary>
internal static class ArenaLedger
{
    /// <summary>Nonpublic transaction on a detached village.</summary>
    private delegate bool Settle(long revision, ArenaRecord result, int[] team, ReadOnlySpan<TaskEntity> tasks);

    /// <summary>Check settlement once after multiple Mondays and reject attempts to resubmit a paid battle.</summary>
    /// <param name="args">Exact unmodified historical checkpoint.</param>
    public static void Main(string[] args)
    {
        foreach (string name in new[] { "ArenaSetting", "ArenaRankReward", "ArenaShop" })
        {
            string text = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes");
            var type = typeof(Excel).Assembly.GetType("Config." + name + "Config");
            var data = (IConfigData)JsonConvert.DeserializeObject(text, type);
            typeof(Excel).GetField(data.GetName()).SetValue(null, data.GetData());
        }

        var raw = JObject.Parse(File.ReadAllText(args[0]));
        var save = JsonConvert.DeserializeObject<HomeVillageSave>((string)raw["home.homeentity.village"]);
        var arena = save.arena;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var advance = typeof(HomeVillageSave).GetMethod("AdvanceArena", flags);
        var settle = typeof(HomeVillageSave).GetMethod("SettleArena", flags);
        long day = DateTime.Today.Ticks / TimeSpan.TicksPerDay;
        long monday = day - day % 7;
        long revision = arena.revision;
        if (arena.day != 739967 || arena.periods.Count != 1 || arena.periods[401001] != arena.day
            || arena.rank != 1 || arena.participation != 7 || arena.pending != 0 || day / 7 - arena.day / 7 < 2)
            throw new InvalidDataException("Source period mismatch.");

        var before = JObject.FromObject(save);
        if (!(bool)advance.Invoke(save, new object[] { day }))
            throw new InvalidOperationException("Elapsed periods rejected.");

        var after = JObject.FromObject(save);
        if (arena.periods.Count != 2 || arena.periods[401001] != day || arena.periods[402001] != monday
            || arena.day != day || arena.revision != revision + 1 || arena.purchased != 0
            || arena.exchanged.Count != 0 || save.items[70041] != 10 || save.items[70042] != 3825
            || save.items[81001] != 109)
            throw new InvalidDataException("Grant mismatch.");

        foreach (var token in new[] { before, after })
        {
            foreach (string key in new[] { "day", "periods", "revision" })
                ((JObject)token["arena"]).Remove(key);

            ((JObject)token["items"]).Remove("70042");
            ((JObject)token["items"]).Remove("81001");
        }

        if (!JToken.DeepEquals(before, after))
            throw new InvalidDataException("Unexpected ledger mutation.");

        string snapshot = JsonConvert.SerializeObject(save);
        var reloaded = JsonConvert.DeserializeObject<HomeVillageSave>(snapshot);
        var check = (Settle)settle.CreateDelegate(typeof(Settle), reloaded);
        foreach (var record in reloaded.arena.records)
        {
            if (check(revision, record, reloaded.arena.attack, default(ReadOnlySpan<TaskEntity>))
                || check(reloaded.arena.revision, record, reloaded.arena.attack, default(ReadOnlySpan<TaskEntity>)))
                throw new InvalidOperationException("Paid report accepted.");
        }

        if ((bool)advance.Invoke(reloaded, new object[] { day })
            || snapshot != JsonConvert.SerializeObject(reloaded))
            throw new InvalidOperationException("Repeated or late request changed ledger.");

        Console.WriteLine("PASS day={0} monday={1} revision={2} rank={3} points={4} fights={5}",
            day, monday, arena.revision, arena.rank, arena.points, arena.participation);
        Console.WriteLine("PASS 70042=1825+800+1200 81001=99+10 70041=10 all unrelated values unchanged");
        Console.WriteLine("PASS reloaded same day rejected, late and duplicate rejections={0}, complete ledger unchanged",
            2 * reloaded.arena.records.Count);
    }
}
