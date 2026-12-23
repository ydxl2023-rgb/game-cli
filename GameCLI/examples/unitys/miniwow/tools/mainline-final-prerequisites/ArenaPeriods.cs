    /// <summary>Test real AdvanceArena on a detached ranked archive, never setting system time.</summary>
    /// <param name="save">The original historical village in memory.</param>
    private static void Periods(HomeVillageSave save)
    {
        Load("ArenaSettingConfig");
        Load("ArenaRankRewardConfig");
        Load("ArenaShopConfig");
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var method = typeof(HomeVillageSave).GetMethod("AdvanceArena", flags);
        long source = save.arena.day;
        long monday = source + 7 - source % 7;
        var history = JsonConvert.SerializeObject(save.arena.records);
        int index = 0;
        foreach (long day in new[] { source + 1, monday - 1, monday, monday + 1, monday + 16 })
        {
            bool week = index == 2 || index == 4;
            long coins = save.items[70042] + (week ? 2000 : 800);
            long whistles = save.items[81001] + (week ? 10 : 0);
            var revision = save.arena.revision;
            if (!(bool)method.Invoke(save, new object[] { day }))
                throw new InvalidOperationException("Refused next period");

            string snapshot = JsonConvert.SerializeObject(save);
            save = JsonConvert.DeserializeObject<HomeVillageSave>(snapshot);
            if (save.arena.rank != 1 || save.arena.points != 1210 || save.arena.participation != 7
                || save.arena.revision != revision + 1 || save.arena.purchased != 0 || save.arena.day != day
                || JsonConvert.SerializeObject(save.arena.records) != history || save.items[70041] != 10
                || save.arena.periods[401001] != day || save.items[70042] != coins || save.items[81001] != whistles
                || (index < 2 ? save.arena.periods.Count != 1 : save.arena.periods[402001] != day - day % 7)
                || (bool)method.Invoke(save, new object[] { day })
                || (bool)method.Invoke(save, new object[] { day - 1 })
                || snapshot != JsonConvert.SerializeObject(save))
                throw new InvalidOperationException("Bad award or repeated advancement");

            Console.WriteLine("PASS isolated day={0} weekly={1} tickets=10 coins={2} whistles={3} reload=true",
                day, week, coins, whistles);
            index++;
        }
    }
