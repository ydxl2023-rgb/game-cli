#if AUDIT_ALLOC
    /// <summary>Exercise actual read-only Game queries on one committed state in an isolated Player.</summary>
    private void RunQueryMicro()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !runtime || !runtime.IsReady() || !MiniwowStore.isolated || Debug.isDebugBuild)
            throw new InvalidOperationException("Isolated release Home required.");

        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        if (!forge)
            throw new InvalidOperationException("Missing forge.");

        var village = home.village;
        var stateField = typeof(HomeVillageEntity).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);
        var state = (HomeVillageSave)stateField.GetValue(village);
        var ids = village.heroes.GetHeroIds();
        if (ids.Length == 0)
            throw new InvalidOperationException("No owned heroes for the requested test.");

        var method = typeof(HomeVillageEntity).GetMethod("HasPendingTax",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int) }, null);
        Func<int, bool> pending;
        Func<int, bool> visiting;
        if (method == null)
        {
            pending = id => LegacyTax(village, id);
            visiting = id => LegacyVisit(village, id);
        }
        else
        {
            pending = (Func<int, bool>)Delegate.CreateDelegate(typeof(Func<int, bool>), village, method);
            visiting = id => village.TryGetHospitalVisitTiming(id, out var phase, out _, out _)
                && phase != HospitalVisitPhase.Complete;
        }

        using (var log = new StreamWriter(root + "micro" + step + ".tsv"))
        {
            log.WriteLine("query\tn\tbytes\tticks\thz\tgc\tchecksum");
            QuerySentinel(log, "before");
            SampleQueries(log, "control", ids, id => id);
            SampleQueries(log, "QueryEntity", ids, id =>
                ReferenceEquals(forge, XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>()) ? 1L : 0L);
            SampleQueries(log, "HasPurchase", ids, id => forge.HasPurchase(id) ? 1L : 0L);
            SampleQueries(log, "PendingTax", ids, id => pending(id) ? 1L : 0L);
            SampleQueries(log, "HospitalVisit", ids, id => visiting(id) ? 1L : 0L);
            SampleQueries(log, "ReadMaxHealth", ids, id => HeroEntity.ReadMaxHealth(state, id));
            SampleQueries(log, "ReadHealth", ids, id => HeroEntity.ReadHealth(state, id));
            SampleQueries(log, "ReadHealthPercent", ids, id => HeroEntity.ReadHealthPercent(state, id));
            int[] facilities = { village.configuration.BuildingID, 60017 };
            SampleQueries(log, "GetService", facilities, id => village.buildings.GetService(id).productId);
            SampleQueries(log, "GetServices", facilities, id => village.buildings.GetServices(id)[0].price);
            QuerySentinel(log, "after");
            CheckServiceRows(village, facilities);
        }

        CheckHeroQueries(village, state, ids, forge, pending, visiting);
        if (!ReferenceEquals(stateField.GetValue(village), state))
            throw new InvalidOperationException("State changed during the read-only sample.");

        notes.WriteLine("micro\t" + step + "\t" + (method == null ? "legacy" : "indexed") + "\t" + ids.Length);
    }

    /// <summary>Preserve the pre-A3 projection and per-call predicate.</summary>
    /// <param name="village">Current read owner.</param>
    /// <param name="id">Actual visitor.</param>
    /// <returns>Whether the visitor carries a bag.</returns>
    private static bool LegacyTax(HomeVillageEntity village, int id)
    {
        return System.Linq.Enumerable.Any(village.CapturePendingTaxes(), entry => entry.heroId == id);
    }

    /// <summary>Preserve the pre-A3 patient lookup including incomplete wait states.</summary>
    /// <param name="village">Current read owner.</param>
    /// <param name="id">Actual visitor.</param>
    /// <returns>Whether a treatment intention is still active.</returns>
    private static bool LegacyVisit(HomeVillageEntity village, int id)
    {
        return System.Linq.Enumerable.Any(village.CaptureHospitalVisits(),
            visit => visit.heroId == id && visit.phase != HospitalVisitPhase.Complete);
    }

    /// <summary>Reject unavailable or biased allocation counters before claiming zero bytes.</summary>
    /// <param name="log">Output outside the measured interval.</param>
    /// <param name="name">Position within the measured batch.</param>
    private static void QuerySentinel(StreamWriter log, string name)
    {
        long before = Bytes();
        var sample = new byte[4096];
        long delta = Bytes() - before;
        GC.KeepAlive(sample);
        log.WriteLine(name + "\t1\t" + delta + "\t0\t0\t0\t4096");
        if (delta != 4128)
            throw new InvalidOperationException("Unexpected x64 Mono allocation " + delta);
    }

    /// <summary>Measure a warmed query over a deterministic cycle of real keys.</summary>
    /// <param name="log">Tabular destination.</param>
    /// <param name="name">Query under test.</param>
    /// <param name="ids">Owned hero or building keys.</param>
    /// <param name="query">Delegate created before sampling.</param>
    private static void SampleQueries(StreamWriter log, string name, int[] ids, Func<int, long> query)
    {
        const int count = 10000;
        long total = 0;
        for (int i = 0; i < Math.Max(128, ids.Length); ++i)
            query(ids[i % ids.Length]);

        long hz = System.Diagnostics.Stopwatch.Frequency;
        System.Diagnostics.Stopwatch.GetTimestamp();
        int collections = GC.CollectionCount(0);
        long before = Bytes();
        long startTicks = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < count; ++i)
            total += query(ids[i % ids.Length]);

        long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - startTicks;
        long allocated = Bytes() - before;
        int gc = GC.CollectionCount(0) - collections;
        log.WriteLine(name + "\t" + count + "\t" + allocated + "\t" + elapsed + "\t" + hz + "\t" + gc + "\t" + total);
        if (allocated < 0 || name == "control" && allocated != 0 || name == "QueryEntity" && total != count)
            throw new InvalidOperationException("Invalid control " + name);
    }

    /// <summary>Export ordered services for current committed levels without updating stock.</summary>
    /// <param name="village">Current authoritative state.</param>
    /// <param name="facilities">Service building IDs.</param>
    private void CheckServiceRows(HomeVillageEntity village, int[] facilities)
    {
        using (var output = new StreamWriter(root + "services" + step + ".tsv"))
        {
            output.WriteLine("building\tlevel\tmaterial\tproduct\tprice\tseconds\trecovery");
            foreach (int id in facilities)
            {
                foreach (var service in village.buildings.GetServices(id))
                {
                    output.WriteLine(service.buildingId + "\t" + village.buildings.Level(id)
                        + "\t" + service.materialId + "\t" + service.productId + "\t" + service.price
                        + "\t" + service.seconds.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                        + "\t" + service.recoveryPercent);
                }
            }
        }
    }
#endif
#if AUDIT_ALLOC
    /// <summary>Check observed predicates and full equipment against scalar results on the same frame.</summary>
    /// <param name="village">Committed aggregate owner.</param>
    /// <param name="state">Read-only access for diagnostics only.</param>
    /// <param name="ids">Actual roster keys.</param>
    /// <param name="forge">Current order owner.</param>
    /// <param name="pending">Actual measured tax lookup.</param>
    /// <param name="visiting">Actual measured visit lookup.</param>
    private void CheckHeroQueries(HomeVillageEntity village, HomeVillageSave state, int[] ids,
        BlacksmithEntity forge, Func<int, bool> pending, Func<int, bool> visiting)
    {
        int missing = 0;
        foreach (int configured in Config.Excel.heroGrowthConfig.Keys)
            if (!village.heroes.Contains(configured))
            {
                missing = configured;
                break;
            }

        if (HeroEntity.ReadHealth(state, missing) != 0 || HeroEntity.ReadHealthPercent(state, missing) != 0
            || HeroEntity.ReadMaxHealth(state, missing) != 0 || HeroEntity.ReadMaxHealth(state, 0) != 0)
            throw new InvalidOperationException("Unowned health mismatch.");

        int activeStatues = 0;
        foreach (var item in state.totems.Values)
            if (item.inStatue)
                activeStatues++;

        var purchases = forge.CapturePurchases();
        var deliveries = village.CapturePendingTaxes();
        int index = 0;
        foreach (var entry in state.tax.entries.Values)
        {
            if (!TaxEntity.IsPending(entry))
                continue;

            if (index >= deliveries.Length || deliveries[index].receiptId != entry.receiptId
                || ReferenceEquals(deliveries[index], entry) || ReferenceEquals(deliveries[index].materials, entry.materials))
                throw new InvalidOperationException("Detached tax order mismatch.");

            index++;
        }

        if (index != deliveries.Length)
            throw new InvalidOperationException("Pending delivery count mismatch.");

        using (var output = new StreamWriter(root + "heroes" + step + ".tsv"))
        {
            output.WriteLine("id\tlevel\tstar\thp\tmax\tpercent\tgear\taffixes\taura\tstatues\tpending\tvisit"
                + "\tpurchase\tactualHash\tpreviewHash");
            foreach (int id in ids)
            {
                var attributes = BlacksmithEntity.CaptureAttributes(state, id);
                int previewStar = Math.Min(attributes.star + 1, Config.Excel.heroGrowthConfig[id].MaxStar);
                var preview = BlacksmithEntity.CaptureAttributes(state, id, previewStar);
                long maximum = checked((long)attributes.baseHealth + attributes.equipmentHealth);
                long health = HeroEntity.ReadHealth(state, id);
                long percent = maximum == 0 ? 0 : (health * 100 + maximum - 1) / maximum;
                var hero = village.heroes.Find(id);
                if (!hero || health < 0 || health > maximum || maximum != HeroEntity.ReadMaxHealth(state, id)
                    || percent != HeroEntity.ReadHealthPercent(state, id) || hero.health != health
                    || hero.maxHealth != maximum || hero.healthPercent != percent)
                    throw new InvalidOperationException("Health mismatch for hero " + id);

                int bags = 0;
                foreach (var entry in state.tax.entries.Values)
                    if (entry.heroId == id && TaxEntity.IsPending(entry))
                        bags++;

                bool ordered = System.Array.Exists(purchases, action => action.heroId == id);
                bool active = state.hospital.visits.TryGetValue(id, out var visit)
                    && visit.phase != HospitalVisitPhase.Complete;
                if (ordered != forge.HasPurchase(id) || active != visiting(id) || (bags > 0) != pending(id))
                    throw new InvalidOperationException("Busy predicate mismatch for hero " + id);

                int affixes = 0;
                foreach (var item in attributes.equipment)
                    affixes += item.affixes.Count;

                output.WriteLine(id + "\t" + attributes.level + "\t" + attributes.star + "\t" + health
                    + "\t" + maximum + "\t" + percent + "\t" + attributes.equipment.Length + "\t" + affixes
                    + "\t" + state.manor.auraLevel + "\t" + activeStatues + "\t" + bags + "\t"
                    + (visit == null ? "none" : visit.phase.ToString()) + "\t" + ordered
                    + "\t" + AttributeDigest(attributes) + "\t" + AttributeDigest(preview));
            }
        }
    }

    /// <summary>Compare all serialized display fields without exporting equipment data.</summary>
    /// <param name="attributes">Detached full display projection.</param>
    /// <returns>Digest of the current JSON bytes in Player field order.</returns>
    private static string AttributeDigest(BlacksmithAttributes attributes)
    {
        string value = Newtonsoft.Json.JsonConvert.SerializeObject(attributes);
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(value);

            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }
    }
#endif
