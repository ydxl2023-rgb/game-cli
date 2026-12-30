using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Oathx.Entity;

/// <summary>Read a signed-off gameplay checkpoint only through the offline store.</summary>
internal static partial class RelicStorageChecks
{
    /// <summary>Register real entity instances without the native Editor logging callback.</summary>
    private static HomeVillageEntity RestoreVillage()
    {
        var manager = XEntityManager.GetSingleton();
        var entities = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance)
            .GetValue(manager);
        var tasks = new TaskCollectionEntity();
        entities.Add(nameof(TaskCollectionEntity), tasks);
        entities.Add(nameof(ExploreEntity), new ExploreEntity());
        tasks.Restore();
        Check(tasks.chapterId == 113 && tasks.IsClaimed(63213), "original chapter and claim");
        var village = new HomeVillageEntity(0);
        Check(village.HasTaskReceipt(63213), "village claim retained");
        return village;
    }

    private static void Checkpoint(string phase)
    {
        var village = RestoreVillage();
        var saved = Load();
        int day = new ExploreEntity().ReadServerDay(saved, DateTime.UtcNow.Ticks);
        var type = typeof(HomeVillageEntity);
        var draw = type.GetMethod("TryDrawRelic", instance);
        var close = type.GetMethod("AcknowledgeRelicDraw", instance);
        var gate = type.GetMethod("CanDrawRelic", instance);
        bool CanDraw(int pool) => (bool)gate.Invoke(village, new object[] { pool });
        bool Draw(int pool, long version, int count) =>
            (bool)draw.Invoke(village, new object[] { pool, version, count });
        bool Close(long version) => (bool)close.Invoke(village, new object[] { version });
        Check(CanDraw(1) == (day >= 2) && CanDraw(2) == (day >= 22), "calendar gates day " + day);
        bool Quote(int pool, int count, long expectedCost, long expectedBalance)
        {
            object[] args = { pool, count, 0L, 0L };
            bool quoted = (bool)type.GetMethod("TryQuoteRelic", instance).Invoke(village, args);
            return quoted == (expectedCost >= 0) && (long)args[2] == expectedCost && (long)args[3] == expectedBalance;
        }

        object Availability(string operation, int relicId, long revision, string expected, int amount = 1)
        {
            var action = Enum.Parse(type.Assembly.GetType("RelicOperation"), operation);
            var quote = type.GetMethod("QuoteRelic", instance).Invoke(village,
                new object[] { action, relicId, revision, amount });
            Check(Field(quote, "status").ToString() == expected, $"availability {operation} {relicId} {expected}");
            return quote;
        }

        object Field(object quote, string field) => quote.GetType().GetProperty(field, instance).GetValue(quote);
        long Line(object quote, string field, int item) => ((IReadOnlyDictionary<int, long>)Field(quote, field))[item];

        bool DrawIndicator() => (bool)type.GetProperty("relicDrawRedDot", instance).GetValue(village);
        void InspectCollection()
        {
            var group = type.GetMethod("RelicGroup", instance);
            var dots = type.GetMethod("RelicRedDots", instance);
            var sets = type.GetMethod("ReadRelicSet", instance);
            var current = Load().relicDraw;
            var owned = current?.owned ?? new Dictionary<int, OwnedRelic>();
            var revision = current?.progressRevision ?? 0L;
            var keys = new HashSet<int>();
            foreach (var pool in Config.Excel.relicPoolConfig.Values)
            {
                foreach (int quality in pool.Qualities)
                {
                    var args = new object[] { pool.ID, quality };
                    var members = (IReadOnlyList<int>)group.Invoke(village, args);
                    if (!ReferenceEquals(members, group.Invoke(village, args)))
                        throw new InvalidOperationException("Unstable group");
                    foreach (int key in members)
                    {
                        var definition = Config.Excel.relicDefinitionConfig[key];
                        if (definition.PoolID != pool.ID || definition.Quality != quality || !keys.Add(key))
                            throw new InvalidOperationException("Invalid membership");
                        var flags = (ValueTuple<bool, bool>)dots.Invoke(village, new object[] { key });
                        bool Ready(string operation)
                        {
                            var action = Enum.Parse(type.Assembly.GetType("RelicOperation"), operation);
                            var quote = type.GetMethod("QuoteRelic", instance).Invoke(village,
                                new object[] { action, key, revision, 1 });
                            return Field(quote, "status").ToString() == "Ready";
                        }

                        if (flags.Item1 != Ready(owned.ContainsKey(key) ? "Level" : "Synthesize")
                            || flags.Item2 != Ready("Star"))
                            throw new InvalidOperationException("Incorrect indicator " + key);
                    }
                }
            }

            Check(keys.Count == 46, "roster and both indicators agree for all 46 definitions");
            foreach (var set in Config.Excel.relicSetConfig.Values)
            {
                var args = new object[] { set.ID, 0 };
                int active = (int)sets.Invoke(village, args);
                var have = set.Members.Where(owned.ContainsKey).ToList();
                int expected = day >= set.RequiredDay && have.Count == set.Members.Count
                    ? have.Min(key => owned[key].star) : -1;
                if ((int)args[1] != have.Count || active != expected)
                    throw new InvalidOperationException("Incorrect set " + set.ID);
            }

            Check(Config.Excel.relicSetConfig.Count == 16, "tier check for all sets at ownership " + owned.Count);
        }

        BlacksmithAttributes Preview(string operation, int relicId, long revision)
        {
            var action = Enum.Parse(type.Assembly.GetType("RelicOperation"), operation);
            return (BlacksmithAttributes)type.GetMethod("PreviewRelic", instance).Invoke(village,
                new object[] { 125, action, relicId, revision });
        }

        void Compare(BlacksmithAttributes preview, string operation)
        {
            var projection = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", flags, null,
                new[] { typeof(HomeVillageSave), typeof(int) }, null);
            var actual = (BlacksmithAttributes)projection.Invoke(null, new object[] { Load(), 125 });
            Check(preview != null && Newtonsoft.Json.JsonConvert.SerializeObject(preview)
                == Newtonsoft.Json.JsonConvert.SerializeObject(actual), "preview matches committed hero " + operation);
        }

        if (phase == "economy")
        {
            var shop = new ShopEntity();
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            Check(village.Count(190004) == 21 && village.settlementLevel == 16, "checkpoint initial tickets and tier");
            foreach (int offerId in new[] { 406, 419, 428, 437, 447 })
            {
                var offer = Config.Excel.shopGoodsConfig[offerId];
                Check(shop.ChangePage(offer.ShopType, offer.Tier), "switch to shop for " + offerId);
                long balance = village.Count(offer.CurrencyID);
                long tickets = village.Count(190004);
                var result = shop.Select(offerId, village, tasks);
                if (offerId != 406 && offerId != 428)
                {
                    Check(result == ShopPurchaseResult.Locked && village.Count(offer.CurrencyID) == balance
                        && village.Count(190004) == tickets, "inactive gold shop tier " + offerId);
                    continue;
                }

                Check(result == ShopPurchaseResult.Success && shop.Confirm(village, tasks) == ShopPurchaseResult.Success
                    && shop.Confirm(village, tasks) == ShopPurchaseResult.NoSelection
                    && village.Count(offer.CurrencyID) == balance - offer.Price
                    && village.Count(190004) == tickets + offer.Amount, "shop debit and grant once " + offerId);
            }

            foreach (int offerId in new[] { 5002, 5003 })
            {
                var offer = Config.Excel.arenaShopConfig[offerId];
                var view = village.ReadArena();
                long points = village.Count(offer.PriceItemID);
                long inventory = village.Count(offer.ItemID);
                Check(village.ExchangeArena(view.revision, offerId, 1) && !village.ExchangeArena(view.revision, offerId, 1)
                    && village.Count(offer.PriceItemID) == points - offer.PriceAmount
                    && village.Count(offer.ItemID) == inventory + offer.Amount, "arena debit and grant once " + offerId);
            }

            Check(Quote(1, 10, 10, 29) && Draw(1, 0, 10) && Close(1) && Draw(1, 1, 10) && Close(2),
                "consume twenty of twenty-nine tickets");
            return;
        }

        if (phase == "economy-resume")
        {
            Check(!DrawIndicator(), "indicator off at nine despite a free single");
            Check(village.Count(190004) == 9 && Quote(1, 1, 0, 9) && Draw(1, 2, 1) && Close(3),
                "restart retains nine paid singles and free attempt");
            for (long revision = 3; revision < 12; revision++)
                Check(Draw(1, revision, 1) && Close(revision + 1), "paid single " + revision);
            Check(!Draw(1, 12, 1) && village.Count(190004) == 0 && Load().relicDraw.totalDraws == 30,
                "all shop and arena tickets consumed exactly once");
            return;
        }

        if (phase == "star-reopen")
        {
            var members = saved.relicDraw.owned.Where(x => x.Value.quality == 0).ToArray();
            Check(members.Count(x => x.Value.star == 5) == 1 && members.Count(x => x.Value.star == 1) == 1
                && village.Count(190006) >= 3 && saved.relicDraw.pending == null,
                "restart retains both stars and converted surplus");
            var selected = members.Single(x => x.Value.star == 5);
            var credit = type.GetMethod("CreditGmBalance", instance);
            foreach (int material in new[] { 190003, 190002 })
                Check((bool)credit.Invoke(village, new object[] { false, material, village.Count(material), 220 }),
                    "assisted item for map boundary " + material + " quantity 220");

            var levelUp = type.GetMethod("TryProgressRelic", instance);
            var action = Enum.Parse(type.Assembly.GetType("RelicOperation"), "Level");
            long version = saved.relicDraw.progressRevision;
            bool Level() => (bool)levelUp.Invoke(village, new object[] { action, selected.Key, version, 1 });
            Check(saved.explore.unlockedAreas.Contains(6) && !saved.explore.unlockedAreas.Contains(7),
                "original map six available and map seven locked");
            for (int level = selected.Value.level + 1; level <= 19; level++)
            {
                var row = Config.Excel.relicLevelConfig[selected.Key * 1000 + level];
                long balance = village.Count(row.CostIDs[0]);
                Check(Level() && village.Count(row.CostIDs[0]) == balance - row.CostAmounts[0],
                    $"map {row.RequiredMap} paid for level {level}");
                version++;
            }

            var blocked = Config.Excel.relicLevelConfig[selected.Key * 1000 + 20];
            long beforeBlock = village.Count(blocked.CostIDs[0]);
            var gateQuote = Availability("Level", selected.Key, version, "MapLocked");
            Check((int)Field(gateQuote, "requiredMap") == 7, "correct missing map");
            Check(blocked.RequiredMap == 7 && beforeBlock >= blocked.CostAmounts[0]
                && Preview("Level", selected.Key, version) == null && !Level()
                && village.Count(blocked.CostIDs[0]) == beforeBlock, "map gate prevents level twenty with sufficient funds");
            InspectCollection();
            var retained = Load().relicDraw;
            Check(retained.progressRevision == version && retained.owned[selected.Key].level == 19
                && retained.owned[selected.Key].star == 5, "map rejection preserves star, level, revision");
            return;
        }

        if (phase == "stars")
        {
            var blues = Config.Excel.relicDefinitionConfig.Values.Where(row => row.PoolID == 1
                && row.Quality == 0 && saved.relicDraw.owned.ContainsKey(row.ID)).OrderBy(row => row.ID).ToList();
            var credit = type.GetMethod("CreditGmBalance", instance);
            void Supply(int item, int amount)
            {
                Check((bool)credit.Invoke(village, new object[] { false, item, village.Count(item), amount }),
                    $"assisted item {item} quantity {amount}");
            }

            long sequence = saved.relicDraw.revision;
            for (int attempt = 0; attempt < 150 && blues.All(row => village.Count(row.FragmentID) < 183); attempt++)
            {
                if (village.Count(190004) < 10)
                    Supply(190004, 100);
                Check(Draw(1, sequence, 10) && Close(++sequence), "random duplicate collection " + sequence);
            }

            var target = blues.First(row => village.Count(row.FragmentID) >= 183);
            var other = blues.First(row => row.ID != target.ID);
            long version = saved.relicDraw.progressRevision;
            var batch = type.GetMethod("TryStarRelics", instance);
            var purchase = type.GetMethod("TryProgressRelic", instance);
            var kind = type.Assembly.GetType("RelicOperation");
            bool Spend(string operation, long revision, int amount) => (bool)purchase.Invoke(village,
                new object[] { Enum.Parse(kind, operation), target.ID, revision, amount });
            bool Batch(int second, long revision) => (bool)batch.Invoke(village,
                new object[] { new[] { target.ID, second }, revision });
            if (village.Count(190009) < 220)
                Supply(190009, 220 - (int)village.Count(190009));
            long stones = village.Count(190009);
            long pieces = village.Count(target.FragmentID);
            long output = village.Count(target.ConvertID);
            Availability("Convert", target.ID, version, "RequiresMaxStar", 3);
            Availability("Synthesize", target.ID, version, "AlreadyOwned");
            Check(!Spend("Convert", version, 3) && !Batch(target.ID, version)
                && village.Count(190009) == stones && village.Count(target.FragmentID) == pieces,
                "reject premature conversion and duplicate batch selection");
            var priceBatch = type.GetMethod("QuoteRelicStars", instance);
            var total = priceBatch.Invoke(village, new object[] { new[] { target.ID, other.ID }, version });
            Check(Field(total, "status").ToString() == "Ready" && Line(total, "costs", 190009) == 40,
                "batch quote aggregates both shared stone debits");
            Check(Batch(other.ID, version) && !Batch(other.ID, version) && village.Count(190009) == stones - 40,
                "two distinct upgrades in one batch and no replay");
            version++;
            for (int step = 2; step <= 5; step++)
            {
                var forecast = Preview("Star", target.ID, version);
                Check(Spend("Star", version, 1), "single star payment " + step);
                Compare(forecast, "star " + step);
                version++;
            }

            Check(village.Count(190009) == stones - 220 && village.Count(target.FragmentID) == pieces - 180
                && !Batch(other.ID, version) && !Spend("Star", version, 1), "full star rejects entire batch");
            Availability("Star", target.ID, version, "MaxStar");
            InspectCollection();
            var conversion = Availability("Convert", target.ID, version, "Ready", 3);
            Check(Line(conversion, "costs", target.FragmentID) == 3 && Line(conversion, "grants", target.ConvertID) == 3,
                "conversion quote matches quality and units");
            Check(Spend("Convert", version, 3) && !Spend("Convert", version, 3)
                && village.Count(target.FragmentID) == pieces - 183 && village.Count(target.ConvertID) == output + 3,
                $"surplus {target.ID} converted once at one to one");
            version++;
            var untouched = blues.Where(x => x.ID != target.ID && x.ID != other.ID).Take(2).Select(x => x.ID).ToArray();
            if (village.Count(190009) < 20)
                Supply(190009, 20 - (int)village.Count(190009));
            long funds = village.Count(190009);
            if (funds < 40)
            {
                foreach (int id in untouched)
                    Availability("Star", id, version, "Ready");
                var selection = new object[] { untouched, version };
                var combined = priceBatch.Invoke(village, selection);
                Check(Field(combined, "status").ToString() == "Insufficient"
                    && (long)Field(combined, "shortage") == 40 - funds && (int)Field(combined, "missingItem") == 190009
                    && !(bool)batch.Invoke(village, selection) && village.Count(190009) == funds
                    && Load().relicDraw.progressRevision == version, "batch shortage despite two affordable singles");
            }
            else
                Console.WriteLine("SKIP randomly funded both upgrades");
            return;
        }

        if (phase == "assisted")
        {
            village.PrepareDaily(false);
            Check(Draw(1, 0, 10) && Close(1) && village.Count(190004) == 11, "ten first pays tickets");
            Check(village.CaptureDaily().Rows().Single(r => r.configuration.ID == 80010).status == TaskStatus.Completed,
                "ten first completes daily");
            Check(Draw(1, 1, 1) && Close(2) && village.Count(190004) == 11, "free single remains after ten");
            var credit = type.GetMethod("CreditGmBalance", instance);
            void Supply(int item, int amount)
            {
                Check((bool)credit.Invoke(village, new object[] { false, item, village.Count(item), amount }),
                    $"assisted item {item} quantity {amount}");
            }

            long sequence = 2;
            var current = Load().relicDraw;
            while (current.owned.Count == 0 && sequence < 20)
            {
                if (village.Count(190004) < 10)
                    Supply(190004, 10);
                Check(Draw(1, sequence, 10) && Close(++sequence), "draw for ownership");
                current = Load().relicDraw;
            }

            Check(current.owned.Count > 0, "randomly acquired an eligible relic");
            int target = current.owned.Keys.First();
            Supply(190003, 220);
            Supply(190002, 10);
            long rare = village.Count(190003);
            long epic = village.Count(190002);
            long currency = village.Count(70008);
            var purchase = type.GetMethod("TryProgressRelic", instance);
            var kind = type.Assembly.GetType("RelicOperation");
            bool Buy(string name, long revision) => (bool)purchase.Invoke(village,
                new object[] { Enum.Parse(kind, name), target, revision, 1 });
            for (int i = 0; i < 11; i++)
                Check(Buy("Level", i), "configured level " + (i + 1));
            Check(village.Count(190003) == rare - 220 && village.Count(190002) == epic - 10,
                "level eleven costs 220 rare and 10 epic");
            // Inspect the settlement projection without opening the expired trial or claiming a reward.
            var capture = type.GetMethod("CaptureTrial", instance);
            var duration = Config.Excel.growthTrialSettingConfig[5].DurationDays;
            GrowthTrialSnapshot Projection() => (GrowthTrialSnapshot)capture.Invoke(village,
                new object[] { Load().growthTrial, duration, 0L });
            var first = Projection();
            Check(first.values[90041] == 1 && first.values[90042] == 1 && first.values[90043] == 1
                && first.values[90044] == 1 && first.values[90045] == 1, "one leveled owner, both thresholds");
            long version = 11;
            void Spend(string operation, int relic)
            {
                Check((bool)purchase.Invoke(village, new object[] { Enum.Parse(kind, operation), relic, version, 1 }),
                    $"transaction {operation} {relic} revision {version}");
                version++;
            }

            var definitions = Config.Excel.relicDefinitionConfig.Values.Where(r => r.PoolID == 1).OrderBy(r => r.ID);
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var inventory = Load().relicDraw.owned;
                if (inventory.Values.Count(x => x.quality == 0) >= 5 && inventory.Values.Count(x => x.quality == 1) >= 3)
                    break;

                foreach (var definition in definitions)
                    if (!inventory.ContainsKey(definition.ID) && village.Count(definition.FragmentID) >= definition.Synthesis)
                        Spend("Synthesize", definition.ID);

                if (village.Count(190004) < 10)
                    Supply(190004, 100);
                Check(Draw(1, sequence, 10) && Close(++sequence), "ten for quality coverage " + sequence);
            }

            var owners = Load().relicDraw.owned;
            var candidates = owners.Keys.Where(key => key != target).OrderBy(key => key).Take(4).ToArray();
            Supply(190003, 140);
            for (int n = 0; n < candidates.Length; n++)
                for (int step = 0; step < (n < 2 ? 5 : 3); step++)
                    Spend("Level", candidates[n]);

            var complete = Projection();
            for (int key = 90041; key <= 90049; key++)
                Check(complete.status[key] == TaskStatus.Completed
                    && complete.values[key] == Config.Excel.taskConfig[key].FinishValue, "projection reached " + key);

            long beforeRefund = village.Count(190003);
            long beforeEpic = village.Count(190002);
            currency = village.Count(70008);
            long resetRevision = version;
            var refund = Availability("Reset", target, resetRevision, "Ready");
            Check(Line(refund, "costs", 70008) == 100 && Line(refund, "grants", 190003) == 270
                && Line(refund, "grants", 190002) == 10, "quote refund respects published schedule");
            Check(Buy("Reset", resetRevision) && !Buy("Reset", resetRevision), "one reset at level eleven");
            var afterReset = Projection();
            Check(afterReset.values[90043] == 4 && afterReset.values[90045] == 2
                && afterReset.status[90043] == TaskStatus.Active && afterReset.status[90045] == TaskStatus.Active,
                "reset drops five owners to four and three owners to two");
            Check(new[] { 90041, 90042, 90044, 90046, 90047, 90048, 90049 }
                .All(key => afterReset.status[key] == TaskStatus.Completed), "remaining seven predicates retained");
            Check(!Load().growthTrial.pendingTasks.Keys.Any(key => key >= 90041 && key <= 90049),
                "read-only projections never grant post-expiry rewards");
            var reopened = Load();
            Check(reopened.items[190003] == beforeRefund + 270 && reopened.items[190002] == beforeEpic + 10
                && reopened.items[70008] == currency - 100 && reopened.relicDraw.owned[target].level == 0,
                "approved 270 rare refund with 100 currency fee and no replay");
            return;
        }

        if (phase == "checkpoint")
        {
            InspectCollection();
            Check(DrawIndicator(), "exploration indicator enabled before first draw");
            var missing = Availability("Synthesize", 10001, 0, "Insufficient");
            Check((int)Field(missing, "missingItem") == 160001
                && (long)Field(missing, "shortage") == 50 - village.Count(160001), "precise fragment shortage");
            Availability("Level", 10001, 0, "NotOwned");
            Availability("Star", -1, 0, "Invalid");
            Availability("Synthesize", 10001, 1, "Stale");
            Check(Quote(1, 1, 0, 21) && Quote(1, 10, 10, 21) && Quote(1, 1, 0, 21)
                && Load().relicDraw == null, "quote does not consume the free single or initialize ownership");
            Check(Quote(1, 2, -1, 21) && Quote(999, 1, -1, 0)
                && (day >= 22 || Quote(2, 1, -1, 0)), "quote rejects invalid count and locked pools");
            Check(saved.relicDraw == null && village.Count(190004) == 21, "no regrant on legacy migration");
            village.PrepareDaily(false);
            var daily = village.CaptureDaily();
            Check(daily.Rows().Single(r => r.configuration.ID == 80010).status == TaskStatus.Active,
                "daily task active after normal rollover");
            if (day < 22)
                Check(!Draw(2, 0, 1), "second pool locked without payment");
            Check(Draw(1, 0, 1) && village.Count(190004) == 21, "first free draw");
            Availability("Star", 10001, 0, "Pending");
            Check(Quote(1, 1, -1, 21), "quote blocked during pending receipt");
            Check(!Draw(1, 0, 1) && !Draw(1, 1, 10), "unacknowledged batch blocks replay and next draw");
            Check(village.CaptureDaily().Rows().Single(r => r.configuration.ID == 80010).status == TaskStatus.Completed,
                "daily task completed by draw");
            return;
        }

        if (phase == "claim")
        {
            Check(saved.relicDraw.totalDraws == 1 && saved.relicDraw.pending.results.Count == 1
                && Close(1) && !Close(1), "resume and acknowledge exactly once");
            Check(Quote(1, 1, 1, 21), "quote after free draw");
            Check(Draw(1, 1, 1) && Close(2) && village.Count(190004) == 20, "paid single");
            Check(Draw(1, 2, 10) && Close(3) && village.Count(190004) == 10 && DrawIndicator(),
                "indicator still enabled at ten tickets");
            Check(Draw(1, 3, 10) && Close(4) && !DrawIndicator(), "indicator off after second ten");
            InspectCollection();
            Check(Quote(1, 10, 10, 0), "quote shows shortage without payment");
            Check(village.Count(190004) == 0 && !Draw(1, 4, 1) && !Draw(1, 4, 10), "insufficient balance");
            long today = HomeVillageSave.dailyDay;
            long before = village.Count(20005);
            var grants = village.ReceiveDaily(today, 0);
            Check(grants[20005] >= 10 && village.Count(20005) == before + grants[20005]
                && village.CaptureDaily().tasks.Contains(80010), "daily payment includes 80010");
            Check(village.ReceiveDaily(today, 0).Count == 0, "repeat claim rejected");
            return;
        }

        Check(saved.relicDraw.totalDraws == 22 && saved.relicDraw.pending == null
            && saved.relicDraw.revision == 4 && village.Count(190004) == 0, "22 settled draws on reopen");
        Check(village.CaptureDaily().tasks.Contains(80010) && village.ReceiveDaily(HomeVillageSave.dailyDay, 0).Count == 0,
            "claim persisted and cannot repeat");
        Check(Config.Excel.taskChapterConfig[113].NextChapterID == 0, "terminal chapter retained");
        if (phase == "reopen")
            return;

        var progress = type.GetMethod("TryProgressRelic", instance);
        var operations = type.Assembly.GetType("RelicOperation");
        bool Advance(string operation, int id, long revision) => (bool)progress.Invoke(village,
            new object[] { Enum.Parse(operations, operation), id, revision, 1 });
        if (phase == "resonance")
        {
            var trial = saved.growthTrial;
            Check(trial != null && GrowthTrialSave.today - trial.period >= Config.Excel.growthTrialSettingConfig[5].DurationDays,
                "historic trial actually expired");
            if (saved.relicDraw.owned.Count == 0)
            {
                Console.WriteLine("SKIP no whole drop in this natural batch");
                return;
            }

            int id = saved.relicDraw.owned.Keys.First();
            long before = village.Count(190003);
            long fee = village.Count(70008);
            Console.WriteLine($"natural id={id} resonance stones={before} reset currency={fee}");
            long version = saved.relicDraw.progressRevision;
            foreach (int cost in new[] { 5, 5, 10, 10, 20 })
            {
                var forecast = Preview("Level", id, version);
                Check(village.Count(190003) == before && Load().relicDraw.progressRevision == version,
                    "preview leaves inventory and revision unchanged");
                Check(Advance("Level", id, version) && !Advance("Level", id, version), "pay once " + cost);
                Compare(forecast, "level");
                Check(Preview("Level", id, version) == null, "preview rejects stale revision");
                before -= cost;
                Check(village.Count(190003) == before, "remaining stones " + before);
                version++;
            }

            Check(Load().relicDraw.owned[id].level == 5, "level five reached through purchases");
            Check(!village.TryGetGrowthTrial(out var view), "no reopening expired activity");
            var sealedTrial = Load().growthTrial;
            Check(sealedTrial.pendingTasks != null && !sealedTrial.pendingTasks.Keys.Any(k => k >= 90041 && k <= 90049),
                "post-expiration collection not added to sealed rewards");
            var resetPreview = Preview("Reset", id, version);
            Check(Advance("Reset", id, version) && village.Count(70008) == fee - 100
                && village.Count(190003) == before + 50, "reset paid and refund exact");
            Compare(resetPreview, "reset");
            Availability("Reset", id, version + 1, "NoResonance");
            InspectCollection();
            Check(Advance("Level", id, version + 1), "level after reset");
            return;
        }

        if (saved.relicDraw.owned.Count == 0)
            return;

        int ownedId = saved.relicDraw.owned.Keys.First();
        Check(saved.relicDraw.owned[ownedId].level == 1 && saved.relicDraw.lastResetUtc > 0,
            "level and reset timestamp restored");
        Check(Preview("Reset", ownedId, saved.relicDraw.progressRevision) == null, "preview respects cooldown");
        var delay = Availability("Reset", ownedId, saved.relicDraw.progressRevision, "Cooldown");
        long remaining = (long)Field(delay, "seconds");
        Check(remaining > 0 && remaining <= 86400, "cooldown quote after process restart");
        Check(!Advance("Reset", ownedId, saved.relicDraw.progressRevision), "cooldown rejects repeat after reopen");
        Check(!village.TryGetGrowthTrial(out var closed), "expired trial stays closed");

    }
}
