using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Config;
using Oathx.Core;
using Oathx.Widget;

/// <summary>Exercises only detached village copies using the actual runtime economy methods.</summary>
public static class EquipmentBoundaries
{
    /// <summary>Original product binding flags for non-public candidate methods.</summary>
    private const BindingFlags methods = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    /// <summary>Single short-lived listener for the original facility lifecycle.</summary>
    private static Action unsubscribe;

    /// <summary>Actual asynchronous outcome from the gated system.</summary>
    private static HomeFacilityOpened outcome;

    /// <summary>Requests the same 10008 activation and completion as a resident visit.</summary>
    /// <param name="building">Declared isolated shop behind task 60972.</param>
    public static void RequestLockedEntry(int building)
    {
        if (building != 60003 && building != 60016)
            throw new InvalidOperationException("Only side shops may be checked.");
        unsubscribe?.Invoke();
        outcome = null;
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().QuerySystem<TaskSystem>();
        var token = system.Subscribe<HomeFacilityOpened>(message =>
        {
            if (message.buildingId == building)
                outcome = message;
        });
        unsubscribe = () => system.Unsubscribe<HomeFacilityOpened>(token);
        XPluginUtility.FireEvent(new SystemActive {
            id = 10008, complete = new BlacksmithOpenRequested { buildingId = building }
        });
    }

    /// <summary>Reads the real response without repeating any request.</summary>
    /// <returns>Null while loading or a terminal gate response.</returns>
    public static string EntryOutcome()
    {
        return outcome == null ? "null" : JsonConvert.SerializeObject(new { outcome.buildingId, outcome.succeeded });
    }

    /// <summary>Verifies the real gate before a scoped, memory-only prerequisite on the isolated 033 input.</summary>
    /// <param name="building">Only a side shop which requires task 60972.</param>
    /// <param name="restore">Restore the actual prerequisite before leaving this test domain.</param>
    /// <returns>Eligibility, original denial and proof the chapter task was never claimed.</returns>
    public static string SideStore(int building, bool restore)
    {
        if (building != 60003 && building != 60016)
            throw new InvalidOperationException("Not an isolated shop.");
        int feature = Excel.homeBuildingConfig[building].FeatureID;
        var row = Excel.homeBuildingConditionConfig.Values.Single(value =>
            value.OwnerID == feature && value.OwnerKind == 1 && value.Type == 6);
        var property = typeof(HomeBuildingCondition).GetProperty("Value");
        if (restore)
            property.SetValue(row, 60972);

        unsubscribe?.Invoke();
        unsubscribe = null;
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var forge = entities.QueryEntity<BlacksmithEntity>();
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        var ui = UISystem.GetSingleton();
        if (row.Value != 60972 || home.village.buildings.Level(building) != 1
            || tasks.IsClaimed(60972) || !tasks.IsClaimed(60329) || home.village.buildings.IsAvailable(building, tasks))
            throw new InvalidOperationException("Invalid isolated gate input.");

        var before = JsonConvert.SerializeObject(home.village.Snapshot());
        bool accepted = false;
        int action = -1;
        if (!restore)
        {
            if (outcome == null || outcome.buildingId != building)
                throw new InvalidOperationException("No response from the actual active facility.");
            accepted = outcome.succeeded;
            int original = forge.buildingId;
            forge.SelectShop(building);
            try
            {
                action = home.village.ExecuteBlacksmith(forge, BlacksmithAction.Collect, tasks, false);
            }
            finally
            {
                forge.SelectShop(original);
            }
            if (accepted || action != Excel.TEXT_BLACKSMITH_LOCKED || ui.TryGetWidget<UIBlacksmith>(out _)
                || before != JsonConvert.SerializeObject(home.village.Snapshot()))
                throw new InvalidOperationException("The locked building must reject entry and actions without ledger changes.");

            property.SetValue(row, 60329);
        }
        if (ui.TryGetWidget<UIHomeBuildingEntries>(out var entry))
            entry.Invalidate(home.village, tasks);

        return JsonConvert.SerializeObject(new {
            building, row.ID, row.Value, accepted, action, claimed = tasks.IsClaimed(60972), restored = restore,
            available = home.village.buildings.IsAvailable(building, tasks),
            unchanged = before == JsonConvert.SerializeObject(home.village.Snapshot())
        });
    }

    /// <summary>Checks detached task receipts against the live counter before and after the actual three-piece operation.</summary>
    /// <param name="payload">A dash for activation, otherwise base64 of the detached receipt archive.</param>
    /// <returns>Actual configured tasks after observing the current real village total, without publication or claim.</returns>
    public static string TaskArchive(string payload)
    {
        var saved = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot();
        long total = saved.blacksmith.forged.Values.Sum();
        var previous = payload == "-" ? null : JsonConvert.DeserializeObject<TaskCollectionSave>(
            System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
        var archive = new TaskCollectionSave();
        foreach (var cfg in Excel.taskConfig.Values.Where(row => row.TaskConditionType == ETaskConditionType.ForgeAnyEquipment))
        {
            var task = new TaskEntity(cfg);
            if (previous == null)
                task.ActivateForge(total);
            else
            {
                var prior = previous.tasks.Single(row => row.id == cfg.ID);
                task.Restore(prior.progress, prior.status, prior.forgeBaseline, prior.forgeCarry);
            }
            task.Apply(new TaskProgressReported { taskId = cfg.ID, condition = cfg.TaskConditionType, value = total });
            archive.tasks.Add(new TaskReceipt {
                id = cfg.ID, status = task.status, progress = task.progress,
                forgeBaseline = task.forgeBaseline, forgeCarry = task.forgeCarry
            });
        }

        return JsonConvert.SerializeObject(new { total, archive, detached = true });
    }

    /// <summary>Projects each source affix on a detached item to isolate contributions before battle.</summary>
    /// <returns>Raw configured inputs and detached combat projections for every attribute.</returns>
    public static string AttributeInputs()
    {
        var next = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot();
        var hero = next.heroId;
        var piece = next.blacksmith.equipped[hero];
        piece.recipeId = 520401;
        piece.level = 0;
        var method = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", methods, null,
            new[] { typeof(HomeVillageSave), typeof(int) }, null);
        var results = new JArray();
        foreach (var group in Excel.blacksmithAffixPackConfig.Values.GroupBy(row => row.AttributeID))
        {
            var entry = group.OrderByDescending(row => row.AttributeValue).First();
            piece.affixes.Clear();
            piece.affixes.Add(entry.ID);
            var projected = method.Invoke(null, new object[] { next, hero });
            results.Add(JObject.FromObject(new { entry.AttributeID, entry.ID, projected }));
        }

        return results.ToString(Formatting.None);
    }

    /// <summary>One reproducible isolated input. No event is published and no player preference is written.</summary>
    /// <param name="category">Requested group of economy boundaries.</param>
    /// <returns>Exact candidate states, original source IDs and return values.</returns>
    public static string Inspect(string category)
    {
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var tasks = manager.QueryEntity<TaskCollectionEntity>();
        var village = home.village;
        var next = village.Snapshot();
        var ledger = next.blacksmith;
        var forge = new BlacksmithEntity();
        var events = new JArray();
        var execute = typeof(BlacksmithEntity).GetMethod("Execute", methods);
        var change = typeof(BlacksmithEntity).GetMethod("Change", methods);
        var expire = typeof(BlacksmithEntity).GetMethod("Expire", methods);
        var hero = next.heroId;
        var initial = JsonConvert.SerializeObject(next);
        const long first = 9007199254740993L;
        ledger.nextId = first;
        ledger.randomState = 305419896u;
        next.buildings[60002] = 2;
        next.buildings[60003] = 1;
        next.buildings[60016] = 1;
        next.items[70001] = 4000000;
        next.items[70008] = 500000;
        next.heroGold = 1000000;
        var areas = next.explore.unlockedAreas;
        areas.Remove(6);
        areas.Remove(7);
        var seal = new Func<string>(() => JsonConvert.SerializeObject(new {
            next.items, next.heroGold, next.heroGoldById, next.healthPoints, next.blacksmith
        }));
        var record = new Action<string, int>((name, code) => events.Add(JObject.FromObject(new {
            name, code, data = JObject.Parse(seal()), orders = forge.CapturePurchases()
        })));
        var perform = new Func<BlacksmithAction, int>(action =>
            (int)execute.Invoke(forge, new object[] { action, next, tasks }));
        var apply = new Func<ReqEquipmentOperation, long, int>((request, time) =>
            (int)change.Invoke(forge, new object[] { next, request, time }));
        var at = DateTime.UtcNow.Ticks;
        var actionFor = new Func<BlacksmithAction, long[], int>((action, ids) =>
            apply(new ReqEquipmentOperation { action = action, ids = ids }, at));
        try
        {
            forge.SelectHero(village, hero);
            forge.SelectShop(60002);
            forge.SelectRecipe(520401);
            forge.ChangeQuantity(2);
            foreach (var cost in Excel.blacksmithCostConfig.Values.Where(row => row.RecipeID == 520401))
                next.items[cost.ItemID] = cost.Amount * 3;
            next.items[520401] = 2;
            record("two-papers", 0);
            record("reject-short", perform(BlacksmithAction.Forge));
            next.items[520401] = 3;
            record("three-papers", 0);
            record("forge", perform(BlacksmithAction.Forge));
            if (category == "stock")
            {
                record("replay-without-input", perform(BlacksmithAction.Forge));
                record("lock", actionFor(BlacksmithAction.Lock, new[] { first }));
                record("locked-batch", actionFor(BlacksmithAction.Dismantle, new[] { first, first + 1 }));
                record("duplicate", actionFor(BlacksmithAction.Dismantle, new[] { first + 1, first + 1 }));
                forge.SelectEquipment(first + 1);
                record("reserve", perform(BlacksmithAction.Sell));
                record("compete", perform(BlacksmithAction.Sell));
                record("reserved", actionFor(BlacksmithAction.Dismantle, new[] { first + 1 }));
                forge.CancelPurchases();
                var piece = ledger.shelf.Single(row => row.id == first + 1);
                piece.level = 9;
                record("declared-level-nine", 0);
                record("batch", actionFor(BlacksmithAction.Dismantle, new[] { first + 1, first + 2 }));
                ledger.shelf.Clear();
                for (int i = 0; i < 301; i++)
                    ledger.shelf.Add(new BlacksmithEquipment { id = ledger.nextId++, recipeId = 110001 });
                next.items[520401] = 3;
                foreach (var cost in Excel.blacksmithCostConfig.Values.Where(row => row.RecipeID == 520401))
                    next.items[cost.ItemID] = cost.Amount * 3;
                forge.SelectRecipe(520401);
                record("overflow", 0);
                record("capacity", perform(BlacksmithAction.Forge));
            }
            else if (category == "enhance")
            {
                var piece = ledger.shelf.Single(row => row.id == first);
                ledger.shelf.Remove(piece);
                ledger.equipped[hero] = piece;
                foreach (var row in Excel.blacksmithEnhanceConfig.Values.Where(row => row.RecipeID == 520401))
                    foreach (int item in row.NeedItems)
                        next.items[item] = 10000000;
                var request = new ReqEquipmentOperation { action = BlacksmithAction.Enhance, ids = new[] { first } };
                record("declared-equipped", 0);
                record("locked-region", apply(request, at));
                areas.Add(7);
                for (int level = 0; level < 10; level++)
                {
                    request.level = level;
                    record("from-" + level, apply(request, at));
                    if (level == 0)
                        record("stale-level", apply(request, at));
                }
                piece.recipeId = 520301;
                piece.level = 0;
                request.level = 0;
                record("declared-no-next", 0);
                record("no-next", apply(request, at));
            }
            else if (category == "resale")
            {
                next.items[70001] = 4000000;
                areas.Add(6);
                forge.SelectEquipment(first);
                record("before", 0);
                record("reserve", perform(BlacksmithAction.Sell));
                var order = forge.CapturePurchases().Single();
                long wallet = next.heroGold;
                next.heroGold = 0;
                record("wallet-changed", forge.CompletePurchase(next, order.purchaseId));
                next.heroGold = wallet;
                record("complete", forge.CompletePurchase(next, order.purchaseId));
                forge.MarkPurchaseCommitted(order.purchaseId);
                forge.CancelPurchases();
                var entry = ledger.listings.Single();
                var buy = new ReqEquipmentOperation {
                    action = BlacksmithAction.Buyback, ids = new[] { entry.item.id },
                    expires = entry.expires, price = entry.price
                };
                record("buy", apply(buy, entry.expires - 1));
                record("repeat", apply(buy, entry.expires - 1));
                forge.SelectEquipment(first + 1);
                perform(BlacksmithAction.Sell);
                order = forge.CapturePurchases().Single();
                record("second", forge.CompletePurchase(next, order.purchaseId));
                forge.CancelPurchases();
                entry = ledger.listings.Single();
                buy.ids = new[] { entry.item.id };
                buy.expires = entry.expires;
                buy.price = entry.price;
                record("at-expiry", apply(buy, entry.expires));
                record("expire", (bool)expire.Invoke(null, new object[] { ledger, entry.expires }) ? 1 : 0);
                record("rollback", apply(buy, entry.expires - 1));
            }
            else if (category == "supply")
            {
                var cost = Excel.blacksmithCostConfig.Values.First(row => row.ItemID == 76077);
                int recipe = cost.RecipeID;
                var definition = Excel.blacksmithRecipeConfig[recipe];
                forge.SelectShop(definition.BuildingID);
                forge.SelectRecipe(recipe);
                forge.ChangeQuantity(2);
                if (definition.PaperID > 0)
                    next.items[definition.PaperID] = 3;
                else
                    next.buildings[definition.BuildingID] = definition.Level;
                foreach (var input in Excel.blacksmithCostConfig.Values.Where(row => row.RecipeID == recipe))
                    next.items[input.ItemID] = 0;
                var missing = forge.Quote(next, out long price);
                var request = new ReqEquipmentOperation {
                    action = BlacksmithAction.Supply, recipeId = recipe, quantity = 3, price = price, materials = missing
                };
                events.Add(JObject.FromObject(new { name = "quote", request }));
                next.items[76077] = 1;
                record("changed", 0);
                record("stale", apply(request, at));
                next.items[76077] = 0;
                record("before", 0);
                record("buy", apply(request, at));
                record("repeat", apply(request, at));
            }
            else
                throw new ArgumentOutOfRangeException(nameof(category));

            return JsonConvert.SerializeObject(new {
                category, hero, first, events, detached = true, noLiveChange = initial == JsonConvert.SerializeObject(village.Snapshot())
            });
        }
        finally
        {
            forge.CancelPurchases();
            forge.Destroy();
        }
    }
}
