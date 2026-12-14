using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Entity;
using Excel = Config.Excel;
using Action = BlacksmithAction;

/// <summary>Exercises real entity methods against an isolated village.</summary>
internal static class EquipmentCheck
{
    /// <summary>Actual equipment rule owner.</summary>
    private static readonly BlacksmithEntity forge = new BlacksmithEntity();

    /// <summary>Isolated inventory with one owned buyer.</summary>
    private static readonly HomeVillageSave village = new HomeVillageSave
    {
        heroId = 125, heroGold = 100000000, healthPercent = 100
    };

    /// <summary>Time used only for deterministic candidate requests.</summary>
    private static readonly long now = DateTime.UtcNow.Ticks;

    /// <summary>Invokes the product rule on a detached candidate.</summary>
    private static int Call(string method, params object[] args)
    {
        var operation = typeof(BlacksmithEntity).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance);

        return (int)operation.Invoke(forge, args);
    }

    /// <summary>Submits a confirmed operation at the isolated clock.</summary>
    private static int Change(ReqEquipmentOperation op)
    {
        return Call("Change", village, op, now);
    }

    /// <summary>Records one verified condition or stops on failure.</summary>
    private static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception(label);

        Console.WriteLine("PASS " + label);
    }

    /// <summary>Serializes every field of the isolated candidate.</summary>
    private static string Snapshot()
    {
        return JsonConvert.SerializeObject(village);
    }

    /// <summary>Binds the installed product tables and the exploration entity.</summary>
    private static void Load()
    {
        var a = typeof(Excel).Assembly;
        Console.WriteLine(a.FullName + " MVID=" + a.ManifestModule.ModuleVersionId);
        int tables = 0;
        foreach (var f in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!f.IsInitOnly)
                continue;
            string type = char.ToUpperInvariant(f.Name[0]) + f.Name.Substring(1);
            var p = "Assets/Data/Jsons/Excels/" + type + ".bytes";
            if (!File.Exists(p))
                throw new FileNotFoundException(p);
            var obj = (Config.IConfigData)JsonConvert.DeserializeObject(File.ReadAllText(p),
                a.GetType("Config." + type));
            if (obj.GetName() != f.Name)
                throw new InvalidDataException(p);

            f.SetValue(null, obj.GetData());
            tables++;
        }
        Console.WriteLine("tables=" + tables);
        // Populate the actual entity registry without invoking Editor-only logging on a standalone Mono process.
        var mgr = XEntityManager.GetSingleton();
        var registry = typeof(XEntityManager).GetField("entitys", BindingFlags.NonPublic | BindingFlags.Instance);
        var dict = (Dictionary<string, XEntity>)registry.GetValue(mgr);
        dict.Add("ExploreEntity", new ExploreEntity());
        Check(Excel.blacksmithRecipeConfig.Count == 196, "196 loaded");
        foreach (int key in Excel.blacksmithShopConfig.Keys)
            village.buildings[key] = 18;
        foreach (int key in Excel.blacksmithMaterialConfig.Keys)
            village.items[key] = 10000000;
        village.blacksmith.randomState = 2718281828u;
        village.blacksmith.nextId = 9007199254741031L;
    }

    /// <summary>Ensures that an invalid operation leaves the entire village unchanged.</summary>
    private static void Reject(Func<int> run, string name)
    {
        var before = Snapshot();
        int result = run();
        Check(result != 0 && before == Snapshot(), name + " rejection=" + result + " no mutation");
    }

    /// <summary>Runs actual listing expiration at the supplied clock.</summary>
    private static bool Expire(long t)
    {
        var expire = typeof(BlacksmithEntity).GetMethod("Expire", BindingFlags.NonPublic | BindingFlags.Static);

        return (bool)expire.Invoke(null, new object[] { village.blacksmith, t });
    }

    /// <summary>Verifies one recipe with the supplied batch and exact material costs.</summary>
    private static BlacksmithEquipment Make(int id, int n = 1)
    {
        var recipe = Excel.blacksmithRecipeConfig[id];
        uint expectedState = village.blacksmith.randomState.Value;
        forge.SelectShop(recipe.BuildingID);
        forge.SelectRecipe(id);
        forge.ChangeQuantity(n - 1);
        if (recipe.PaperID != 0)
            village.items[id] = n;
        var bag = new Dictionary<int, long>(village.items);
        long first = village.blacksmith.nextId;
        var count = village.blacksmith.shelf.Count;
        int result = Call("Forge", village);
        if (result != 0)
            throw new Exception("make " + id + " error " + result);
        var batch = village.blacksmith.shelf.Skip(count).ToList();
        foreach (var c in Excel.blacksmithCostConfig.Values.Where(c => c.RecipeID == id))
            bag[c.ItemID] -= n * c.Amount;
        if (recipe.PaperID != 0)
            bag[id] -= n;
        if (batch.Count != n || batch.Any(x => x.recipeId != id || x.affixes.Count != recipe.InitLib.Count)
            || batch.Where((x, i) => x.id != first + i).Any() || bag.Any(x => x.Value != village.items[x.Key]))
            throw new Exception("cost or id " + id);
        foreach (var item in batch)
        {
            for (int j = 0; j < item.affixes.Count; j++)
            {
                if (item.affixes[j] != ExpectedRoll(recipe.InitLib[j], ref expectedState))
                    throw new Exception("wrong weighted affix ID");
                int pack = Excel.blacksmithAffixPackConfig[item.affixes[j]].Pack;
                if (!Excel.blacksmithAffixLibConfig.Values.Any(x => x.Lib == recipe.InitLib[j] && x.PackID == pack))
                    throw new Exception("wrong pack");
            }
        }
        if (village.blacksmith.randomState != expectedState)
            throw new Exception("unexpected random draw");

        return batch[0];
    }

    /// <summary>Independent cumulative-weight check for the saved LCG stream.</summary>
    private static int ExpectedChoice(IEnumerable<int> source, ref uint state)
    {
        var weights = source.ToArray();
        var total = (uint)weights.Sum();
        do
        {
            state = (uint)((1664525UL * state + 1013904223UL) % 4294967296UL);
        }
        while (state < 4294967296UL % total);

        int upper = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            upper += weights[i];
            if (state % total < upper)
                return i;
        }

        throw new InvalidDataException("No weighted candidate");
    }

    /// <summary>Joins the source tables in two draws per new slot.</summary>
    private static int ExpectedRoll(int library, ref uint state)
    {
        var libs = Excel.blacksmithAffixLibConfig.Values
            .Where(row => row.Lib == library).OrderBy(row => row.ID).ToList();
        int pack = libs[ExpectedChoice(libs.Select(row => row.Weight), ref state)].PackID;
        var rows = Excel.blacksmithAffixPackConfig.Values
            .Where(row => row.Pack == pack).OrderBy(row => row.ID).ToList();

        return rows[ExpectedChoice(rows.Select(row => row.Weight), ref state)].ID;
    }

    /// <summary>Reserves and completes an exchange, checking both wallets and the store.</summary>
    private static void Sell(BlacksmithEquipment item)
    {
        var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
        var before = Snapshot();
        forge.SelectShop(recipe.BuildingID);
        forge.SelectEquipment(item.id);
        int accepted = Call("ReservePurchase", village);
        Check(accepted == 0 && before == Snapshot(), "reserve " + item.recipeId + " result " + accepted);
        var order = forge.CapturePurchases().Single();
        var lockOp = new ReqEquipmentOperation { action = Action.Lock, ids = new[] { item.id } };
        Reject(() => Change(lockOp), "reserved item");
        long gold = village.heroGold;
        long player = village.items[70001];
        village.heroGold = recipe.Price - 1;
        Reject(() => forge.CompletePurchase(village, order.purchaseId), "wallet recheck");
        village.heroGold = gold;
        var income = village.blacksmith.Income(recipe.BuildingID);
        int result = forge.CompletePurchase(village, order.purchaseId);
        Check(village.blacksmith.Income(recipe.BuildingID) == income + recipe.Price,
            "income credited to building " + recipe.BuildingID);
        Check(result == 0 && village.heroGold == gold - recipe.Price && player == village.items[70001],
            "commit " + item.recipeId);
        Check(forge.MarkPurchaseCommitted(order.purchaseId), "mark");
        Reject(() => forge.CompletePurchase(village, order.purchaseId), "counter replay");
        forge.CancelPurchase(order.purchaseId);
    }

    /// <summary>Checks every enhancement step and every random transition.</summary>
    private static void Upgrade(BlacksmithEquipment item)
    {
        var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
        var op = new ReqEquipmentOperation { action = Action.Enhance, ids = new[] { item.id } };
        village.explore.unlockedAreas.Remove(7);
        Reject(() => Change(op), "area7 gate");
        village.explore.unlockedAreas.Add(7);
        for (int level = 0; level < 9; level++)
        {
            var c = Excel.blacksmithEnhanceConfig[item.recipeId * 100 + level];
            var prior = item.affixes.Select(id => Excel.blacksmithAffixPackConfig[id]).ToArray();
            var expected = new Dictionary<int, long>(village.items);
            op.level = level;
            if (level == 0)
            {
                village.items[c.NeedItems[0]] = 0;
                Reject(() => Change(op), "upgrade cost");
                village.items[c.NeedItems[0]] = expected[c.NeedItems[0]];
            }
            for (int j = 0; j < c.NeedItems.Count; j++)
                expected[c.NeedItems[j]] -= c.NeedAmounts[j];
            uint expectedState = village.blacksmith.randomState.Value;
            var result = Change(op);
            int slots = recipe.InitLib.Count + recipe.UpgradeLevels.Count(x => x <= level + 1);
            Check(result == 0 && item.level == level + 1 && item.affixes.Count == slots
                && expected.All(x => village.items[x.Key] == x.Value),
                "enhance " + item.recipeId + " +" + item.level + " slots=" + slots + " ids="
                + string.Join(",", item.affixes));
            for (int i = 0; i < prior.Length; i++)
            {
                var current = Excel.blacksmithAffixPackConfig[item.affixes[i]];
                int grade = 1 + ExpectedChoice(new[] { 500, 50, 20 }, ref expectedState);
                if (prior[i].Pack != current.Pack || current.UpgradeNeed != Math.Min(7, prior[i].UpgradeNeed + grade))
                    throw new Exception("invalid grade");
            }

            int index = recipe.UpgradeLevels.IndexOf(level + 1);
            if (index >= 0 && item.affixes.Last() != ExpectedRoll(recipe.UpgradeLib[index], ref expectedState))
                throw new Exception("invalid newly unlocked affix");

            if (village.blacksmith.randomState != expectedState)
                throw new Exception("unexpected upgrade draw");
            Reject(() => Change(op), "stale enhance");
        }
        op.level = 9;
        Reject(() => Change(op), "max level");
    }

    /// <summary>Exercises the isolated equipment scenarios using declared inputs.</summary>
    private static void Main()
    {
        Load();
        Console.WriteLine("ISOLATED supplied inventory, seed=2718281828, no PlayerPrefs or Unity scene");
        village.explore.unlockedAreas = new HashSet<int>();
        village.healthPoints[125] = 100;
        var s = village.blacksmith;
        foreach (var recipe in Excel.blacksmithRecipeConfig.Values)
            Make(recipe.ID);
        Check(s.shelf.Count == 196 && s.forged.Count == 196
            && s.shelf.Select(x => x.id).Distinct().Count() == 196,
            "all 196, exact recipes, paper and costs, Int64 identities");
        // Reset only the detached shelf, keep the exact random stream and history.
        s.shelf.Clear();
        village.buildings[60002] = 1;
        forge.SelectShop(60002);
        forge.SelectRecipe(110101);
        Reject(() => Call("Forge", village), "normal formula unavailable");
        village.buildings[60002] = 18;
        forge.SelectRecipe(520401);
        forge.ChangeQuantity(2);
        village.items[520401] = 2;
        Reject(() => Call("Forge", village), "paper insufficient");
        var gear = Make(520401, 3);
        Check(village.items[520401] == 0 && s.forged[520401] == 4, "batch 3 paper receipts");
        Reject(() => Call("Forge", village), "paper replay with exhausted stock");
        var other = s.shelf.Last();
        var toggle = new ReqEquipmentOperation { action = Action.Lock, ids = new[] { other.id } };
        Check(Change(toggle) == 0 && other.locked, "lock");
        Reject(() => Change(toggle), "stale lock");
        var dismantle = new ReqEquipmentOperation { action = Action.Dismantle, ids = new[] { gear.id, other.id } };
        Reject(() => Change(dismantle), "batch partly locked");
        toggle.locked = true;
        Check(Change(toggle) == 0 && !other.locked, "unlock");
        dismantle.ids = new[] { other.id, other.id };
        Reject(() => Change(dismantle), "duplicate dismantle");
        var wrongTrade = Make(110002);
        forge.SelectEquipment(wrongTrade.id);
        Reject(() => Call("ReservePurchase", village), "wrong profession");
        var first = Make(110001);
        forge.SelectEquipment(first.id);
        Check(Call("ReservePurchase", village) == 0, "cancel setup");
        var pending = forge.CapturePurchases().Single();
        Check(forge.CancelPurchase(pending.purchaseId), "cancel uncommitted");
        Reject(() => forge.CompletePurchase(village, pending.purchaseId), "cancelled arrival");
        Sell(first);
        var protect = new ReqEquipmentOperation { action = Action.Lock, ids = new[] { first.id } };
        Check(Change(protect) == 0 && first.locked, "lock worn");
        forge.SelectEquipment(gear.id);
        Reject(() => Call("ReservePurchase", village), "locked replacement");
        protect.locked = true;
        Check(Change(protect) == 0 && !first.locked, "unlock worn");
        Sell(gear);
        Check(s.shelf.Contains(first) && s.listings.Count == 0, "pre-area6 shelf return");
        Sell(Make(520411));
        Sell(Make(520421));
        Check(s.equipped[125] == gear && s.armor[125].recipeId == 520411 && s.rings[125].recipeId == 520421,
            "three slots");
        Upgrade(gear);
        Upgrade(s.armor[125]);
        Upgrade(s.rings[125]);
        Check(HeroEntity.ReadHealth(village, 125) == 100, "no heal three enhanced slots");
        village.healthPoints[125] = 0;
        Check(HeroEntity.ReadHealth(village, 125) == 0, "dead stays dead");
        village.healthPoints[125] = 100;
        village.explore.unlockedAreas.Add(6);
        long before = DateTime.UtcNow.Ticks;
        Sell(other);
        var listing = s.listings.Single();
        Check(listing.seller == 125 && listing.item == gear
            && listing.price == Excel.blacksmithRecipeConfig[gear.recipeId].AuctionPrice
            && listing.expires >= before + 43200L * TimeSpan.TicksPerSecond
            && listing.expires <= DateTime.UtcNow.AddHours(12).Ticks, "frozen seller price and deadline");
        string frozen = JsonConvert.SerializeObject(gear);
        var copy = JsonConvert.DeserializeObject<HomeVillageSave>(Snapshot());
        Check(JsonConvert.SerializeObject(copy.blacksmith.listings.Single().item) == frozen
            && copy.blacksmith.randomState == s.randomState, "roundtrip Int64 and RNG");
        var buy = new ReqEquipmentOperation { action = Action.Buyback, ids = new[] { gear.id },
            price = listing.price - 1, expires = listing.expires };
        Reject(() => Change(buy), "price mismatch");
        buy.price = listing.price;
        long wallet = village.heroGold;
        long coins = village.items[70001];
        village.items[70001] = listing.price - 1;
        Reject(() => Change(buy), "insufficient bag gold");
        village.items[70001] = coins;
        Check(Change(buy) == 0 && village.heroGold == wallet + listing.price
            && village.items[70001] == coins - listing.price && s.shelf.Contains(gear)
            && JsonConvert.SerializeObject(gear) == frozen, "buyback exact settlement");
        Reject(() => Change(buy), "duplicate buyback");
        var expected = new Dictionary<int, long>(village.items);
        foreach (var piece in new[] { gear, first })
        {
            var recipe = Excel.blacksmithRecipeConfig[piece.recipeId];
            var l = Excel.blacksmithEnhanceConfig[piece.recipeId * 100 + piece.level];
            for (int i = 0; i < recipe.ReturnItems.Count; i++)
                expected[recipe.ReturnItems[i]] += recipe.ReturnAmounts[i];
            for (int i = 0; i < l.ReturnItems.Count; i++)
                expected[l.ReturnItems[i]] += l.ReturnAmounts[i];
        }
        dismantle.ids = new[] { gear.id, first.id };
        Check(Change(dismantle) == 0 && expected.All(x => village.items[x.Key] == x.Value)
            && !s.shelf.Contains(gear) && !s.shelf.Contains(first), "batch exact recipe + current cumulative refund");
        Reject(() => Change(dismantle), "duplicate request");
        var missing = Make(520301);
        Sell(missing);
        Reject(() => Change(new ReqEquipmentOperation { action = Action.Enhance, ids = new[] { missing.id } }),
            "missing next row");
        var expiry = s.listings.Single();
        wallet = village.heroGold;
        Check(!Expire(expiry.expires - 1) && Expire(expiry.expires) && !Expire(expiry.expires - 1)
            && !Expire(expiry.expires + 1) && village.heroGold == wallet
            && s.shelf.Count(x => x.id == expiry.item.id) == 1, "expiry once, rollback, no payment");
        forge.SelectShop(60002);
        forge.SelectRecipe(410401);
        forge.ChangeQuantity(2);
        village.items[410401] = 3;
        village.items[76055] = 1;
        village.items[70008] = 10000;
        long price;
        var quote = forge.Quote(village, out price);
        Check(price == 3500 && quote.Count == 1 && quote[76055] == 35, "quote exact shortfall");
        var supply = new ReqEquipmentOperation { action = Action.Supply, recipeId = 410401, quantity = 3,
            price = price, materials = quote };
        village.items[76055] = 2;
        Reject(() => Change(supply), "stale quote");
        village.items[76055] = 1;
        village.items[70008] = price - 1;
        Reject(() => Change(supply), "insufficient diamonds");
        village.items[70008] = 10000;
        int stock = s.shelf.Count;
        Check(Change(supply) == 0 && village.items[70008] == 6500 && village.items[76055] == 36
            && s.shelf.Count == stock
            && village.items[410401] == 3, "supply without manufacture");
        Reject(() => Change(supply), "quote replay");
        // Capacity is isolated from earlier successful inventory cases.
        s.shelf.Clear();
        for (int i = 0; i < 30; i++)
            Make(110001, 10);
        Reject(() => Call("Forge", village), "capacity 300");
        Make(110011, 10);
        Check(s.shelf.Count == 310, "distinct capacity per shop");
        Check(Excel.blacksmithMaterialConfig.Values.Where(x => x.BuyoutPrice > 0).Select(x => x.ID).OrderBy(id => id)
            .SequenceEqual(new[] { 76055, 76077, 76078, 76079 }), "four buyout materials only");
        Console.WriteLine("COMPLETE");
    }
}
