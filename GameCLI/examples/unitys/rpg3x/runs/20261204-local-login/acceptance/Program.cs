using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Sql;
using Oathx.Rpc;
partial class Program
{
    static int checks;
    static void Check(bool result, string name)
    {
        if (!result)
            throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }
    static void Main()
    {
        var root = Path.Combine(Path.GetTempPath(), "local-server-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            var id = Config.Excel.characterConfig.Values.First(value => value.Type == 1).ID;
            var hero = new HeroEntity(id, id);
            hero.Unlock();
            AuthChecks(root, hero, id);
            var data = hero.Capture();
            var db = Path.Combine(root, "new.db");
            var legacy = Path.Combine(root, "hero.json");
            string guid;
            using (var server = new ServerHarness(db, data, legacy))
            {
                data.level = 999;
                var first = server.Invoke(id);
                Check(first.error == ServerError.None && first.data.hero.level == 1, "create and isolate trusted defaults");
                Check(first.data.revision == 1 && first.data.hero.unlocked, "revision and unlocked");
                guid = (string)first.data.hero.equipment.First().Value["guid"];
                var request = new ReqEnterHome { requestId = "serialized-copy", characterId = id,
                    pid = server.login.pid, serverId = server.login.serverId, sessionToken = server.login.sessionToken };
                var copied = server.Send(request);
                request.requestId = "mutated";
                request.characterId = -1;
                Thread.Sleep(50);
                server.UpdateServer();
                Check(!copied.IsCompleted, "reply requires XNetRpc.Update after worker Update");
                server.Pump(copied);
                Check(copied.Result.requestId == "serialized-copy" && copied.Result.error == ServerError.None,
                    "request serialized before caller mutation");
                var observer = new ReplyObserver();
                XNetRpc.RegisterProtocol(observer);
                server.Invoke(id);
                Check(observer.count == 1, "registered response observer receives packet");
                XNetRpc.UnregisterProtocol(observer);
                server.Invoke(id);
                Check(observer.count == 1, "unregistered observer receives no later packet");
                var inflight = server.Send(id);
                var remote = new RecordingSession();
                XNetRpc.BindSession(XRpcType.Tcp, remote);
                var remoteRequest = new ReqEnterHome { requestId = "remote-route", characterId = id };
                XRpc.EnterHome(remoteRequest);
                Check(remote.packets == 1 && remote.request.requestId == "remote-route"
                    && !ReferenceEquals(remote.request, remoteRequest), "same generated RPC uses replacement socket route and serialization");
                server.Pump(inflight);
                Check(inflight.Result.error == ServerError.None, "route switch preserves accepted local request reply");
                server.RestoreLocalRoute();
                Check(remote.closed && server.Invoke(id).error == ServerError.None,
                    "replacing route closes session but preserves owned server");
                using (var lockReady = new ManualResetEventSlim())
                using (var release = new ManualResetEventSlim())
                {
                    var lockTask = Task.Run(() => {
                        using (var storage = SqlDatabase.Open(db))
                            storage.Transaction(session => {
                                session.Execute("UPDATE server_hero SET revision=revision");
                                lockReady.Set();
                                release.Wait(TimeSpan.FromSeconds(5));
                            });
                    });
                    Check(lockReady.Wait(TimeSpan.FromSeconds(5)), "SQLite lock acquired for nonblocking test");
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    var blocked = server.Send(id);
                    timer.Stop();
                    Check(timer.Elapsed < TimeSpan.FromMilliseconds(500), "serialized request does not wait for SQL worker");
                    release.Set();
                    lockTask.GetAwaiter().GetResult();
                    server.Pump(blocked);
                    Check(blocked.Result.error == ServerError.None, "serialized request completes after lock released");
                }
                first.data.hero.level = 999;
                var pendingRequests = Enumerable.Range(0, 12).Select(_ => server.Send(id)).ToArray();
                server.Pump(pendingRequests);
                var replies = pendingRequests.Select(task => task.Result).ToArray();
                Check(replies.All(value => value.error == ServerError.None && value.data.hero.level == 1), "response isolation");
                Check(replies.Select(value => value.requestId).Distinct().Count() == 12, "request correlations");
                Check(replies.All(value => (string)value.data.hero.equipment.First().Value["guid"] == guid), "idempotent GUID");
                Check((server.Invoke(-1)).error == ServerError.InvalidRequest, "invalid configuration");
            }
            using (var server = new ServerHarness(db, hero.Capture(), legacy))
                Check((string)(server.Invoke(id)).data.hero.equipment.First().Value["guid"] == guid, "server disk reopen");

            hero.SetLevel(2);
            var item = hero.Capture().equipment.First();
            item.Value["custom"] = new JObject { ["decimal"] = 123.456789m, ["payload"] = new string('x', 18000) };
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
            using (var server = new ServerHarness(importedDb, new HeroEntity(id, id).Capture(), legacy))
            {
                var reply = server.Invoke(id);
                Check(reply.error == ServerError.None && reply.data.hero.level == 2 && reply.data.importedLegacy, "legacy import");
                Check((decimal)reply.data.hero.equipment.First().Value["custom"]["decimal"] == 123.456789m, "extension precision");
                Check(File.ReadAllText(legacy) == original, "legacy file untouched");
                Check(JToken.DeepEquals(JObject.FromObject(hero.Capture()), JObject.FromObject(reply.data.hero)),
                    "complete graph import including unknown attribute IDs and decimal precision");
            }
            File.WriteAllText(legacy, "broken");
            using (var server = new ServerHarness(importedDb, hero.Capture(), legacy))
                Check((server.Invoke(id)).data.hero.level == 2, "database authority");
            var brokenDb = Path.Combine(root, "broken.db");
            using (var server = new ServerHarness(brokenDb, hero.Capture(), legacy))
            {
                Check((server.Invoke(id)).error == ServerError.StorageFailure, "bad import rejected");
                using (var storage = SqlDatabase.Open(brokenDb))
                    Check((long)storage.Scalar("SELECT count(*) FROM server_hero") == 0
                        && (long)storage.Scalar("SELECT count(*) FROM hero_items") == 0, "failed import rolls back rows");
                File.WriteAllText(legacy, original);
                Check((server.Invoke(id)).error == ServerError.None, "bad import can retry");
            }
            File.Copy(legacy, legacy + ".bak", true);
            File.WriteAllText(legacy, "broken");
            using (var server = new ServerHarness(Path.Combine(root, "backup.db"), hero.Capture(), legacy))
            {
                var reply = server.Invoke(id);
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
            var racing = new ServerHarness(Path.Combine(root, "racing.db"), hero.Capture(), legacy);
            var pending = Enumerable.Range(0, 100).Select(_ => racing.Send(id)).ToArray();
            racing.Pump(pending);
            Check(pending.All(task => task.IsCompletedSuccessfully), "100 serialized concurrent requests complete");
            var discarded = racing.Send(id);
            racing.Dispose();
            Check(!discarded.IsCompleted, "application shutdown discards unobserved reply");
            XNetRpc.Startup(new object[] { new CustomHashProtocol() }, flag: XRpcSessionFlag.Local);
            var hashReceiver = new CustomHashReceiver();
            XNetRpc.RegisterProtocol(hashReceiver);
            XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(new CustomHashServer()));
            Check(XNetRpc.CallHash(XRpcType.Tcp, 123456, 41), "custom hash request admitted through actual protocol map");
            XNetRpc.Update(0);
            Check(hashReceiver.value == 42, "custom hash reply resolved through CallLocal and Update");
            XNetRpc.UnregisterProtocol(hashReceiver);
            XNetRpc.Shutdown();
            Console.WriteLine("Assertions=" + checks);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}

