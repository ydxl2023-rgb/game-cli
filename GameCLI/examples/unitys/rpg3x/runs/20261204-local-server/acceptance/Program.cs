using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Sql;
class Program
{
    static int checks;
    static void Check(bool result, string name)
    {
        if (!result)
            throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }
    static async Task Main()
    {
        var root = Path.Combine(Path.GetTempPath(), "local-server-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            var id = Config.Excel.characterConfig.Values.First(value => value.Type == 1).ID;
            var hero = new HeroEntity(id, id);
            hero.Unlock();
            var data = hero.Capture();
            var db = Path.Combine(root, "new.db");
            var legacy = Path.Combine(root, "hero.json");
            string guid;
            using (var server = new LocalServer(db, data, legacy))
            {
                data.level = 999;
                var first = await server.EnterHomeAsync(id);
                Check(first.error == ServerError.None && first.data.hero.level == 1, "create and isolate trusted defaults");
                Check(first.data.revision == 1 && first.data.hero.unlocked, "revision and unlocked");
                guid = (string)first.data.hero.equipment.First().Value["guid"];
                first.data.hero.level = 999;
                var replies = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => server.EnterHomeAsync(id)));
                Check(replies.All(value => value.error == ServerError.None && value.data.hero.level == 1), "response isolation");
                Check(replies.Select(value => value.requestId).Distinct().Count() == 12, "request correlations");
                Check(replies.All(value => (string)value.data.hero.equipment.First().Value["guid"] == guid), "idempotent GUID");
                Check((await server.EnterHomeAsync(-1)).error == ServerError.InvalidRequest, "invalid configuration");
            }
            using (var server = new LocalServer(db, hero.Capture(), legacy))
                Check((string)(await server.EnterHomeAsync(id)).data.hero.equipment.First().Value["guid"] == guid, "server disk reopen");
            var closed = new LocalServer(db, hero.Capture(), legacy);
            closed.Dispose();
            Check((await closed.EnterHomeAsync(id)).error == ServerError.Unavailable, "disposed request completes");
            hero.SetLevel(2);
            var item = hero.Capture().equipment.First();
            item.Value["custom"] = new JObject { ["decimal"] = 123.456789m };
            item.Value["viceAttrs"] = new JArray(new JObject {
                ["attrId"] = 999999, ["type"] = "ADD", ["value"] = 123.4567890123456789012345678m,
                ["entryId"] = 42, ["effectType"] = 0
            });
            item.Value["slotAttrs"] = new JArray(new JObject { ["type"] = 1, ["value"] = 123 });
            item.Value["skillAttrs"] = new JArray(new JObject {
                ["entryId"] = 12, ["effectType"] = 1, ["skillId"] = 999999
            });
            item.Value["resolvePrice"] = new JArray(1, 125);
            hero.SetEquipment(item.Key, item.Value);
            HeroStore.Save(legacy, hero);
            var original = File.ReadAllText(legacy);
            var importedDb = Path.Combine(root, "import.db");
            using (var server = new LocalServer(importedDb, new HeroEntity(id, id).Capture(), legacy))
            {
                var reply = await server.EnterHomeAsync(id);
                Check(reply.error == ServerError.None && reply.data.hero.level == 2 && reply.data.importedLegacy, "legacy import");
                Check((decimal)reply.data.hero.equipment.First().Value["custom"]["decimal"] == 123.456789m, "extension precision");
                Check(File.ReadAllText(legacy) == original, "legacy file untouched");
                Check(JToken.DeepEquals(JObject.FromObject(hero.Capture()), JObject.FromObject(reply.data.hero)),
                    "complete graph import including unknown attribute IDs and decimal precision");
            }
            File.WriteAllText(legacy, "broken");
            using (var server = new LocalServer(importedDb, hero.Capture(), legacy))
                Check((await server.EnterHomeAsync(id)).data.hero.level == 2, "database authority");
            var brokenDb = Path.Combine(root, "broken.db");
            using (var server = new LocalServer(brokenDb, hero.Capture(), legacy))
            {
                Check((await server.EnterHomeAsync(id)).error == ServerError.StorageFailure, "bad import rejected");
                using (var storage = SqlDatabase.Open(brokenDb))
                    Check((long)storage.Scalar("SELECT count(*) FROM server_hero") == 0
                        && (long)storage.Scalar("SELECT count(*) FROM hero_items") == 0, "failed import rolls back rows");
                File.WriteAllText(legacy, original);
                Check((await server.EnterHomeAsync(id)).error == ServerError.None, "bad import can retry");
            }
            File.Copy(legacy, legacy + ".bak", true);
            File.WriteAllText(legacy, "broken");
            using (var server = new LocalServer(Path.Combine(root, "backup.db"), hero.Capture(), legacy))
            {
                var reply = await server.EnterHomeAsync(id);
                Check(reply.error == ServerError.None && reply.data.recoveredFromBackup, "backup import");
            }
            var home = new HomeEntity();
            var snapshot = new ServerHeroData { hero = hero.Capture(), revision = 1 };
            Check(home.ApplyHero(snapshot) && home.hero.level == 2 && home.revision == 1, "HomeEntity initial apply");
            var reference = home.hero;
            var next = new ServerHeroData { hero = hero.Capture(), revision = 2 };
            next.hero.level = 1;
            Check(home.ApplyHero(next) && ReferenceEquals(reference, home.hero)
                && home.hero.level == 1, "HomeEntity preserves owned hero identity");
            next.hero.level = 999;
            Check(home.hero.level == 1, "HomeEntity owns detached state");
            Check(!home.ApplyHero(snapshot) && home.hero.level == 1 && home.revision == 2, "HomeEntity rejects stale revision");
            var invalid = new ServerHeroData { hero = hero.Capture(), revision = 3 };
            invalid.hero.level = -1;
            var rejected = false;
            try
            {
                home.ApplyHero(invalid);
            }
            catch (Exception)
            {
                rejected = true;
            }
            Check(rejected && home.revision == 2 && home.hero.level == 1
                && ReferenceEquals(reference, home.hero), "HomeEntity invalid apply is atomic");
            home.Destroy();
            Check(home.hero == null && home.revision == 0, "HomeEntity destroys client state");
            var source = File.ReadAllText("../../../client/Assets/Scripts/Systems/Home/HomeEntity.cs");
            Check(!source.Contains("HeroStore") && !source.Contains("System.IO")
                && !source.Contains("SqlDatabase"), "HomeEntity storage-free boundary");
            using (var storage = SqlDatabase.Open(importedDb))
                Check((long)storage.Scalar("SELECT count(*) FROM hero_items") > 0
                    && (long)storage.Scalar("SELECT count(*) FROM hero_ranks") > 0
                    && (long)storage.Scalar("SELECT count(*) FROM item_extensions") > 0, "relational equipment progression and extension tables");
            var racing = new LocalServer(Path.Combine(root, "racing.db"), hero.Capture(), legacy);
            var pending = Enumerable.Range(0, 100).Select(_ => racing.EnterHomeAsync(id)).ToArray();
            racing.Dispose();
            await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(10));
            Check(pending.All(task => task.IsCompletedSuccessfully), "dispose drains or fails all pending requests");
            Console.WriteLine("Assertions=" + checks);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}

