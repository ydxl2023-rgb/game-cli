public static class HealthCheck
{
    private static int checks;
    private static int projections;
    private static void Verify(bool match)
    {
        checks++;
        if (!match)
            throw new Exception("Mismatch " + checks);
    }

    private static void Compare(Input input, int id)
    {
        var actual = After.BlacksmithEntity.CaptureAttributes(input, id);
        int following = Math.Min(actual.star + 1, Excel.heroGrowthConfig[id].MaxStar);
        var preview = After.BlacksmithEntity.CaptureAttributes(input, id, following);
        Verify(JsonSerializer.Serialize(actual) == JsonSerializer.Serialize(
            Before.BlacksmithEntity.CaptureAttributes(input, id)));
        Verify(JsonSerializer.Serialize(preview) == JsonSerializer.Serialize(
            Before.BlacksmithEntity.CaptureAttributes(input, id, following)));
        projections += 2;
        long max = Before.HeroEntity.ReadMaxHealth(input, id);
        Verify(max == After.HeroEntity.ReadMaxHealth(input, id));
        Verify(max == (long)actual.baseHealth + actual.equipmentHealth);
        input.healthPoints.Clear();
        Verify(Before.HeroEntity.ReadHealth(input, id) == After.HeroEntity.ReadHealth(input, id));
        foreach (long hp in new long[] { -1, 0, 1, max * 4 / 5, max * 4 / 5 + 1, max - 1, max, max + 1 })
        {
            input.healthPoints[id] = hp;
            long current = After.HeroEntity.ReadHealth(input, id, out long maximum);
            Verify(maximum == max && current == Before.HeroEntity.ReadHealth(input, id));
            Verify(After.HeroEntity.ReadHealthPercent(input, id) == Before.HeroEntity.ReadHealthPercent(input, id));
            long prior = Before.HeroEntity.RecoverHealth(input, id, 17);
            long priorResult = input.healthPoints[id];
            input.healthPoints[id] = hp;
            Verify(After.HeroEntity.RecoverHealth(input, id, 17) == prior);
            Verify(input.healthPoints[id] == priorResult);
        }
    }

    private static long Measure(Func<long> read)
    {
        for (int i = 0; i < 1000; ++i)
            read();

        long sum = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; ++i)
            sum += read();

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(sum);

        return allocated;
    }

    public static string Run(string root)
    {
        Excel.Load(root);
        var input = new Input { heroId = 125, healthPercent = 33 };
        Verify(After.HeroEntity.ReadHealth(input, 0) == 0 && After.HeroEntity.ReadHealth(input, 129) == 0);
        var affixes = new[] { 4100, 4101, 4113, 4107, 4112, 4114 }
            .Select(key => Excel.blacksmithAffixPackConfig.Values.First(item => item.AttributeID == key).ID).ToList();
        var rows = Excel.blacksmithEnhanceConfig.Values.Where(row => row.Level == 3).Take(3).ToArray();
        Verify(rows.Length == 3);
        foreach (var pair in Excel.heroGrowthConfig)
        {
            int id = pair.Key;
            var row = pair.Value;
            input.recruit.heroes.Add(id);
            input.recruit.health[id] = 67;
            input.manor.auraLevel = 0;
            input.totems.Clear();
            input.growth[id] = new HeroProgress { level = 1, star = row.InitStar };
            Compare(input, id);
            for (int slot = 0; slot < 3; slot++)
            {
                input.blacksmith.Owners(slot)[id] = new BlacksmithEquipment
                {
                    id = slot + 1, recipeId = rows[slot].RecipeID,
                    level = rows[slot].Level, affixes = new List<int>(affixes)
                };
                Compare(input, id);
            }

            input.manor.auraLevel = 3;
            input.statueParts[1] = 10002;
            input.totems[1] = new Token
            {
                inStatue = true, defId = 10100,
                attrList = { new StatueAffix { defId = 4301, value = 7 } }
            };
            input.growth[id].level = row.MaxLevel;
            input.growth[id].star = row.MaxStar;
            Compare(input, id);
        }

        foreach (bool additional in new[] { true, false })
        {
            var old = new Before.HomeVillageEntity { state = input }.ReadStatueAttributes(additional);
            var fresh = new After.HomeVillageEntity { state = input }.ReadStatueAttributes(additional);
            Verify(old.SequenceEqual(fresh));
        }

        input.totems[1].attrList[0].value = int.MaxValue;
        bool overflowBefore = false;
        bool overflowAfter = false;
        try { Before.HeroEntity.ReadMaxHealth(input, 125); }
        catch (OverflowException) { overflowBefore = true; }
        try { After.HeroEntity.ReadMaxHealth(input, 125); }
        catch (OverflowException) { overflowAfter = true; }
        Verify(overflowBefore && overflowAfter);
        input.totems[1].attrList[0].value = 7;
        input.statueParts.Clear();
        Verify(Before.HeroEntity.ReadMaxHealth(input, 125) == After.HeroEntity.ReadMaxHealth(input, 125));
        input.statueParts[1] = 10002;
        long sentinel = Measure(() =>
        {
            byte[] buffer = new byte[4096];
            GC.KeepAlive(buffer);
            return buffer.LongLength;
        });
        Verify(sentinel >= 40960000);
        long oldMax = Measure(() => Before.HeroEntity.ReadMaxHealth(input, 125));
        long newMax = Measure(() => After.HeroEntity.ReadMaxHealth(input, 125));
        long currentBytes = Measure(() => After.HeroEntity.ReadHealth(input, 125));
        long percentBytes = Measure(() => After.HeroEntity.ReadHealthPercent(input, 125));
        Verify(newMax == 0 && currentBytes == 0 && percentBytes == 0);
        return $"PASS checks={checks} fullAndPreview={projections} runtime={Environment.Version} iterations=10000 "
            + $"sentinel={sentinel} beforeMax={oldMax} afterMax={newMax} health={currentBytes} percent={percentBytes}";
    }
}
