using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Battle.Maths;
using Oathx.Sql;
using Oathx.Rpc;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Editor-only regression runner. Install temporarily in Assets/Editor, never in a build.</summary>
[InitializeOnLoad]
public static class TownReceiptProbe
{
    private const string folder = "Library/TownReceiptTests/";
    private const string marker = folder + "request";
    private const string output = "../runs/20261230-migration-town-receipts/";
    private const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static string log;
    private static LocalServer server;
    private static string account => XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId;
    private static Func<MasterData> factory => (Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),
        typeof(LocalServer).GetMethod("CreateInitialMaster", hidden));

    static TownReceiptProbe()
    {
        EditorApplication.update += Check;
    }

    private static void Check()
    {
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        string action = File.ReadAllText(marker).Trim();
        if (action == "remove" && !EditorApplication.isPlaying)
        {
            File.Delete(marker);
            AssetDatabase.DeleteAsset("Assets/Editor/TownReceiptProbe.cs");

            return;
        }

        if (!EditorApplication.isPlaying || !UnityEngine.Object.FindObjectOfType<UILogin>())
            return;

        File.Delete(marker);
        log = output + action + ".txt";
        File.WriteAllText(log, "RUNNING\n");
        XCoroutine.Run(Guard(Play(action)));
    }

    private static IEnumerator Guard(IEnumerator run)
    {
        while (true)
        {
            bool next;
            try
            {
                next = run.MoveNext();
            }
            catch (Exception e)
            {
                Note("FAIL " + e);

                yield break;
            }

            if (!next)
                break;

            yield return run.Current;
        }

        Note("DONE");
    }

    private static void Note(string message)
    {
        File.AppendAllText(log, message + "\n");
    }

    private static void Require(bool ok, string message)
    {
        if (!ok)
            throw new Exception(message);

        Note("PASS " + message);
    }

    private static ISqlDatabase Storage(DataBaseService db)
    {
        return (ISqlDatabase)typeof(DataBaseService).GetField("database", hidden).GetValue(db);
    }

    private static DataBaseService Open(string seed)
    {
        string path = folder + Guid.NewGuid().ToString("N") + ".sqlite3";
        if (seed != null)
            File.Copy(folder + seed + ".sqlite3", path);

        return new DataBaseService(Path.GetFullPath(path));
    }

    private static MasterData Read(DataBaseService db)
    {
        return db.Login(account, 1, factory).data;
    }

    private static VillageMailResponse Send(DataBaseService db, MailAction action, int visit = 2, int option = 0, long minute = 31360)
    {
        return db.VillageMail(new ReqVillageMail
        {
            action = action,
            villageMinute = minute,
            serial = visit,
            id = VillageLetter.Timber,
            option = option,
            quantity = option == 1 ? -2 : -1
        });
    }

    private static long Gold(VillageMailResponse response)
    {
        return response.balances.Single(item => item.id == 70001).number;
    }

    private static void Sell(DataBaseService db, int serial, int choice, long minute)
    {
        var result = Send(db, MailAction.Sync, serial, 0, minute);
        if (result.order.stage == CustomerStage.Arriving)
            result = Send(db, MailAction.PostOrder, serial, 0, minute);
        Require(result.order.stage == CustomerStage.Waiting, "buyer waiting: " + serial);
        Send(db, MailAction.Collect, serial, 0, minute);
        result = Send(db, MailAction.Approve, serial, choice, minute);
        Require(result.order.stage == CustomerStage.Stocked, "wood reserved: " + result.order.units);
        Send(db, MailAction.TakeOrder, serial, 0, minute);
        result = Send(db, MailAction.PayOrder, serial, 0, minute);
        Require(result.order.stage == CustomerStage.Paid, "paid once; till " + result.order.millGold);
        var again = Send(db, MailAction.PayOrder, serial, 0, minute);
        Require(again.order.millGold == result.order.millGold && Gold(again) == Gold(result), "duplicate payment ignored");
        Send(db, MailAction.LeaveVillage, serial, 0, minute);
    }

    private static void Verify()
    {
        using (var db = Open(null))
        {
            Read(db);
            Require(Storage(db).schemaVersion == 53 && Send(db, MailAction.CollectMillGold).collectedMillGold == 0,
                "fresh save has no receipts");
        }
        using (var db = Open("live"))
        {
            Read(db);
            var check = Send(db, MailAction.Sync);
            Require(Storage(db).schemaVersion == 53 && check.order.stage == CustomerStage.Paid && check.order.millGold == 0
                && Send(db, MailAction.CollectMillGold).collectedMillGold == 0, "v52 old paid order not repaid");
        }
        using (var db = Open("baseline"))
        {
            Read(db);
            Storage(db).Transaction(sql =>
            {
                sql.Execute("UPDATE master_tasks SET claimed=0,progress=0 WHERE task_id=59018");
            });
            var start = Gold(Send(db, MailAction.Sync));
            Sell(db, 2, 2, 31360);
            var paid = Send(db, MailAction.Sync);
            Require(paid.order.millGold == 0 && Gold(paid) == start + 3, "unstaffed buyer paid directly");
        }
        var path = folder + Guid.NewGuid().ToString("N") + ".sqlite3";
        File.Copy(folder + "baseline.sqlite3", path);
        long wallet;
        using (var db = new DataBaseService(Path.GetFullPath(path)))
        {
            Read(db);
            wallet = Gold(Send(db, MailAction.Sync));
            Sell(db, 2, 1, 31360);
            Sell(db, 3, 2, 31550);
            var balance = Send(db, MailAction.Sync, 3, 0, 31551);
            Require(balance.order.stage == CustomerStage.Away && balance.order.millGold == 9 && Gold(balance) == wallet,
                "two sales accrued after both visitors left; wallet unchanged");
        }
        using (var db = new DataBaseService(Path.GetFullPath(path)))
        {
            Read(db);
            var sql = Storage(db);
            Require(Send(db, MailAction.Sync).order.millGold == 9, "receipts survive reopen");
            sql.Transaction(q => { q.Execute("UPDATE world_buildings SET hp_raw=0 WHERE building_id=99992"); });
            Require(Send(db, MailAction.CollectMillGold).collectedMillGold == 0, "destroyed mill holds receipts");
            sql.Transaction(q =>
            {
                q.Execute("UPDATE world_buildings SET hp_raw=4294967296000 WHERE building_id=99992");
                q.Execute("INSERT INTO world_fallen VALUES(1,1)");
            });
            Require(Send(db, MailAction.CollectMillGold).collectedMillGold == 0, "fallen chief cannot collect");
            sql.Transaction(q => { q.Execute("DELETE FROM world_fallen WHERE hero_id=1"); });
            var revenue = sql.Transaction(q => (long)q.Scalar("SELECT SUM(income) FROM town_accounts WHERE site=11"));
            var payment = Send(db, MailAction.CollectMillGold);
            Require(payment.collectedMillGold == 9 && payment.order.millGold == 0 && Gold(payment) == wallet + 9,
                "claimed all 9 coins exactly once");
            var replay = Send(db, MailAction.CollectMillGold);
            Require(replay.collectedMillGold == 0 && Gold(replay) == wallet + 9 && revenue == sql.Transaction(
                q => (long)q.Scalar("SELECT SUM(income) FROM town_accounts WHERE site=11")), "no repeated income or ledger credit");
        }
    }

    private static object Field(object value, string name)
    {
        return value.GetType().GetField(name, hidden).GetValue(value);
    }

    private static object Call(object value, string name, params object[] args)
    {
        return value.GetType().GetMethod(name, hidden).Invoke(value, args);
    }

    private static string InspectBill(HomeDisplayWorld display)
    {
        var mail = (UIMail)Field(display, "inbox");
        mail.Show(display.worldTime);
        Call(mail, "Switch", MailStage.Receipt);
        var letters = (List<VillageMailData>)Field(mail, "letters");
        Call(mail, "Select", letters.Single(x => x.id == VillageLetter.Timber));

        return ((Text)Field(mail,"outcome")).text;
    }

    private static IEnumerator Play(string action)
    {
        if (action == "verify")
            Verify();

        var path = Path.GetFullPath(folder + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        string file = Path.Combine(path, Config.Excel.propConstById(Config.Excel.CONST_LOCAL_DATABASE_FILE).Value);
        File.Copy(folder + "baseline.sqlite3", file);
        server = new LocalServer(path, Application.version);
        var db = (DataBaseService)Field(server, "database");
        Read(db);
        Sell(db, 2, 1, 31360);
        Require(Send(db, MailAction.Sync).order.millGold == 6, "seed a real sale before entering Home");
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        var button = UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentsInChildren<Button>()
            .Single(b => b.name == "Enter");
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        float deadline = Time.realtimeSinceStartup + 65;
        while (!UnityEngine.Object.FindObjectOfType<UIHome>() && Time.realtimeSinceStartup < deadline)
            yield return null;

        yield return new WaitForSecondsRealtime(3);
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", hidden).GetValue(plugin.Query<HomeSystem>());
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var logic = (HomeVirtualWorld)world.virtualWorld;
        var display = (HomeDisplayWorld)world.displayWorld;
        var order = (VillageOrder)Field(world,"visit");
        var marker = (SpriteRenderer)Field(display, "salesCoin");
        Note($"Home {world.state}, chief {logic.position.X.Float},{logic.position.Z.Float}; order {order?.stage}, pending {order?.millGold}; roof {marker?.transform.position}");
        Require(marker && marker.enabled && order.millGold == 6, "sale marker restored far from the mill");
        if (action != "mill")
        {
            Require((bool)Call(world, "OpenExpedition"), "map opened");
            Require((bool)Call(world, "Depart", 1, new int[] { 6, 7 }), "party departure");
            deadline = Time.realtimeSinceStartup + 22f;
            LevelWorld level = null;
            while (Time.realtimeSinceStartup < deadline)
            {
                level = (LevelWorld)Field(world, "level");
                if (level != null && level.state == PlayWorldState.Fight)
                    break;

                yield return null;
            }

            Require(level != null && level.state == PlayWorldState.Fight && level.remaining > 0,
                "level active with enemies " + level?.remaining);
            long tick = logic.currentTick;
            long minute = logic.clock.time.totalMinutes;
            int revision = logic.eventRevision;
            var inputs = (Queue<Action>)Field(typeof(PlayWorld).GetProperty("battleThread", hidden).GetValue(world), "inputs");
            int pending = inputs.Count;
            Require(logic.state.ToString() == "Paused", "Home paused");
            Require(!logic.SpawnGroup(1) && !(bool)typeof(PartyVirtualWorld).GetMethod("SpawnInvasion", hidden)
                .Invoke(logic, new object[] {1,0}), "direct and invasion spawns rejected");
            Call(world, "StartRaid", 1, null, 0);
            Require(inputs.Count == pending, "raid not queued");
            long levelTick = level.virtualWorld.currentTick;
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "expedition.png"));
            yield return new WaitForSecondsRealtime(2.5f);
            Require(logic.currentTick == tick && logic.clock.time.totalMinutes == minute && logic.eventRevision == revision
                && level.virtualWorld.currentTick > levelTick, "Home clock and spawn events frozen; level ticks normally");
            Require(((VillageOrder)Field(world, "visit")).millGold == 6, "departure preserves unclaimed sale");
            Call(world, "Retreat");
            yield return new WaitForSecondsRealtime(1.3f);
            Require(logic.state.ToString() == "Running" && logic.currentTick > tick && Field(world,"departure") == null,
                "Home resumes after retreat");
        }

        var message = InspectBill(display);
        Require(message.Contains("6 金币") && message.Contains("伐木场"), "receipt directs chief to mill: " + message);
        yield return new WaitForSecondsRealtime(.12f);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "bill.png"));
        yield return new WaitForSecondsRealtime(.15f);
        ((UIMail)Field(display, "inbox")).Close();
        yield return new WaitForSecondsRealtime(.22f);
        var site = Config.Excel.facilityConfig[11];
        var bounds = ((Dictionary<int,Bounds>)Field(display,"facilityBounds"))[site.ID];
        Note("mill bounds: " + bounds);
        Require((bool)Call(display, "IsBesideMill", F64Vector3D.FromFloat(bounds.max.x + 1f,0f,bounds.center.z))
            && !(bool)Call(display, "IsBesideMill", F64Vector3D.FromFloat(bounds.max.x + site.Radius + 1f,0f,bounds.center.z)),
            "far side of building in range, outside radius rejected");
        var initial = master.GetResourceValue(70001);
        Require(marker && marker.enabled, "roof marker visible until pickup");
        var goal = new Vector3(site.X, 0f, site.Z);
        Require((bool)Call(world,"QueueMove",goal,site.Radius,false,false), "navigate to walkable approach beside the yard");
        var retryAt = Time.realtimeSinceStartup + 3f;
        var origin = logic.position;
        deadline = Time.realtimeSinceStartup + 29;
        bool before = false, flying = false;
        float flight = 0;
        while (Time.realtimeSinceStartup < deadline)
        {
            var p = logic.position;
            if (p == origin && Time.realtimeSinceStartup > retryAt)
            {
                Note($"Retry at {p.X.Float},{p.Z.Float} | {logic.state}, {logic.actor.input}, menu {Field(world,"menuVisible")}, tick {logic.currentTick}");
                retryAt = Time.realtimeSinceStartup + 5f;
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "route.png"));
                Call(world, "QueueMove", new Vector3(bounds.max.x + 1.2f,0,bounds.center.z), 1f, false, false);
            }
            var point = new Vector3(p.X.Float,0,p.Z.Float);
            if (!before && (point - new Vector3(site.X,0,site.Z)).sqrMagnitude < 240f)
            {
                before = true;
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "approach.png"));
            }

            if (((VillageOrder)Field(world,"visit")).millGold == 0)
            {
                if (flight == 0)
                {
                    flight = Time.realtimeSinceStartup;
                    Note("collection at " + point);
                }

                if (GameObject.Find("Delivery_70001"))
                    flying = true;
                if (Time.realtimeSinceStartup - flight > .27f)
                {
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "receipt.png"));
                    break;
                }
            }
            yield return null;
        }
        Note($"location {logic.position.X.Float},{logic.position.Z.Float} wallet {initial} -> {master.GetResourceValue(70001)}");
        Require(flying && !marker.enabled, "roof icon clears and coin flies to chief");
        Require(master.GetResourceValue(70001) == initial + 6, "all 6 gold credited to HUD");
        yield return new WaitForSecondsRealtime(2.4f);
        Require(!marker.enabled && master.GetResourceValue(70001) == initial + 6 && !GameObject.Find("Delivery_70001"),
            "no second credit or lingering animation");
        Require(InspectBill(display) == "已办结", "receipt settled after approach");
        ((UIMail)Field(display, "inbox")).Close();
    }
}

