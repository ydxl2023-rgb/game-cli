    // Pure query tests. Symbols are local identities, never stored or submitted.
    private static int checks;
    private static void Require(bool matches)
    {
        checks++;
        if (!matches)
            throw new Exception("Query check failed at " + checks);
    }

    public static string Check()
    {
        var village = new HomeVillageEntity();
        var forge = new BlacksmithEntity();
        var state = village.state;
        var entries = state.tax.entries;
        village.IndexTaxDeliveries();
        Require(!village.HasPendingTax(1) && !forge.HasPurchase(1));
        Require(!village.TryGetHospitalVisitTiming(1, out var missing, out _, out _)
            && missing == HospitalVisitPhase.Complete);

        entries.Add("a", new HomeHeroTaxSave { receiptId = "a", heroId = 1, tax = 1 });
        entries.Add("b", new HomeHeroTaxSave { receiptId = "b", heroId = 2, tax = 1 });
        entries.Add("c", new HomeHeroTaxSave { receiptId = "c", heroId = 1, materials = { new FightReward() } });
        entries.Add("empty", new HomeHeroTaxSave { receiptId = "empty", heroId = 3 });
        entries.Add("old", new HomeHeroTaxSave { receiptId = "old", heroId = 4, tax = 1, submitted = true });
        village.IndexTaxDeliveries();
        Require(village.CaptureBusyHeroes().SequenceEqual(new[] { 1, 2 }));
        var deliveries = village.CapturePendingTaxes();
        Require(deliveries.Select(entry => entry.receiptId).SequenceEqual(new[] { "a", "b", "c" }));
        Require(!ReferenceEquals(deliveries[2], entries["c"])
            && !ReferenceEquals(deliveries[2].materials[0], entries["c"].materials[0]));

        var detached = new Input();
        Require(!IsTaxCarrier(detached, 1, village) && IsTaxCarrier(state, 1, village));
        Require(IsTaxCarrier(state, 1, null) && village.HasPendingTax(1));
        entries["a"].submitted = true;
        village.IndexTaxDeliveries();
        Require(village.HasPendingTax(1) && !deliveries[0].submitted);
        Require(village.CaptureBusyHeroes().SequenceEqual(new[] { 2, 1 }));
        forge.SeedOrder(3, "x");
        forge.SeedOrder(2, "y");
        Require(village.CaptureBusyHeroes(forge).SequenceEqual(new[] { 3, 2, 1 }));
        var orders = forge.CapturePurchases();
        Require(forge.TryGetBuyer("x", out int buyer) && buyer == 3);
        Require(forge.MarkPurchaseCommitted("x") && forge.HasPurchase(3) && !orders[0].committed);
        Require(forge.CancelPurchase("x") && !forge.HasPurchase(3) && !forge.CancelPurchase("x"));
        forge.CancelPurchases(new[] { 2 });
        Require(!forge.HasPurchase(2) && village.HasPendingTax(2));
        entries["c"].submitted = true;
        village.IndexTaxDeliveries();
        Require(!village.HasPendingTax(1) && village.HasPendingTax(2));

        var indoor = new List<int>();
        foreach (HospitalVisitPhase hospital in Enum.GetValues<HospitalVisitPhase>())
        foreach (InnVisitPhase inn in Enum.GetValues<InnVisitPhase>())
        {
            state.hospital.visits[1] = new HospitalVisitSave { heroId = 1, phase = hospital, visitId = "p" };
            state.inn.visits[2] = new InnVisitSave { heroId = 2, phase = inn, visitId = "t" };
            Require(village.MatchesHospitalRoute(1, "p", hospital) && !village.MatchesHospitalRoute(1, "q", hospital));
            Require(village.MatchesInnRoute(2, "t", inn) && !village.MatchesInnRoute(2, "p", inn));
            Require(village.TryGetHospitalVisitTiming(1, out var phase, out _, out _) && phase == hospital);
            Require(village.TryGetInnVisitTiming(2, out var stage, out _, out _) && stage == inn);
            village.CollectIndoorHeroes(indoor);
            Require(indoor.Contains(1) == (hospital == HospitalVisitPhase.Healing));
            Require(indoor.Contains(2) == (inn == InnVisitPhase.Dining));
        }

        return "PASS checks=" + checks + " runtime=" + Environment.Version;
    }
