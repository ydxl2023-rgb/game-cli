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
public static class HeroGrowthProbe
{
    private const string folder = "Library/GrowthTests/";
    private const string marker = folder + "request";
    private const string output = "../runs/20261230-hero-growth/";
    private const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static string log;
    private static LocalServer server;
    private static string account => XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId;
    private static Func<MasterData> factory => (Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),
        typeof(LocalServer).GetMethod("CreateInitialMaster", hidden));

    static HeroGrowthProbe()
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
            AssetDatabase.DeleteAsset("Assets/Editor/HeroGrowthProbe.cs");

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


    private static object Field(object value, string name)
    {
        return value.GetType().GetField(name, hidden).GetValue(value);
    }

    private static VillageMailResponse Wages(DataBaseService db, MailAction action, long at, long stamp = 0)
    {
        return db.VillageMail(new ReqVillageMail
        {
            action = action,
            villageMinute = at,
            id = VillageMailData.SalaryLetter(6),
            quantity = stamp
        });
    }

    private static long Value(ISqlDatabase sql, string query)
    {
        return sql.Transaction(q => (long)q.Scalar(query));
    }

    private static void Execute(ISqlDatabase sql, string command)
    {
        sql.Transaction(q => { q.Execute(command); });
    }

    private static ItemData Piece(int id, UnitProperty property, int value)
    {
        var attr = new ItemAttribute { attrId = (int)property, type = ItemAttributeOperation.Add, value = value };

        return new ItemData { guid = Guid.NewGuid().ToString("N"), propId = id, mainAttrs = new[] { attr } };
    }

    private static void Verify()
    {
        using (var db = Open(null))
        {
            var data = Read(db);
            var main = new HeroEntity(data.heros.Single(hero => hero.heroId == data.mainHeroId));
            Require(main.growth.Salary == 0 && main.satietyPercent == 80, "new profile and unpaid chief");
            main.Destroy();
        }

        var offDuty = new HeroEntity(400, 10004, 10);
        Require(offDuty.satietyPercent == 80 && offDuty.satietyMax == 118 && offDuty.satiety == 94,
            "undeployed hero uses configured initial percentage");
        offDuty.Destroy();

        using (var db = Open("live"))
        {
            var data = Read(db);
            var sql = Storage(db);
            long day = Value(sql, "SELECT day FROM hero_payroll WHERE hero_id=6");
            long now = day * 1440 + 720;
            var start = typeof(DataBaseService).GetMethod("StartPayroll", hidden);
            sql.Transaction(session =>
            {
                session.Execute("DELETE FROM village_mail WHERE id=-6");
                session.Execute("DELETE FROM hero_payroll WHERE hero_id=6");
                start.Invoke(null, new object[] { session, now });
            });
            Require(Value(sql, "SELECT due FROM hero_payroll WHERE hero_id=6") == 4
                && Wages(db, MailAction.Sync, now).payDays[6] == day, "midday recruitment registers half pay in sync");
            var hero = data.heros.Single(x => x.heroId == 6);
            int attr = Config.Excel.characterConfig[hero.configurationId].Attr;
            int cost = Config.Excel.attrConfig[attr + hero.level].MaxExp;
            Execute(sql, "UPDATE server_hero SET experience=" + (cost - 1) + " WHERE id=6");
            var world = data.homeWorld;
            world.killCount++;
            world.kills.Add(new HomeKill
            {
                characterId = Config.Excel.characterConfig.Values.First(x =>
                    x.DropId > 0 && Config.Excel.monsterDropConfig[x.DropId].Experience > 0).ID,
                heroIds = new[] { 6 }
            });
            db.SaveWorld(world);
            var won = Read(db);
            Require(won.heros.Single(x => x.heroId == 6).level == 5 && won.homeWorld.nutrition[6].capacity == 6480
                && won.homeWorld.nutrition[6].units == 3111, "kill promotes hero and saves resized satiety");
        }

        int count = 0;
        foreach (var row in Config.Excel.heroGrowthConfig.Values)
        {
            if (HeroGrowth.Get(row.HeroId, row.Level) != row || row.Capacity != 98 + 2 * row.Level
                || row.TargetPower != row.BasePower + row.GearPower)
                throw new Exception("growth row " + row.ID);

            count++;
        }

        Require(count == 2400, "all growth rows loaded by GamePlugin");
        var rogue = new HeroEntity(42, 10004, 10);
        Require(rogue.combatPower == 800 && rogue.growth.TargetPower == 827, "rogue permanent power 800 / 827");
        var set = rogue.Capture();
        set.equipment[1] = Piece(2000007, UnitProperty.Defense, 8);
        set.equipment[2] = Piece(2000025, UnitProperty.Defense, 7);
        set.equipment[5] = Piece(2000115, UnitProperty.Defense, 6);
        rogue.Restore(set);
        var sword = Piece(2000381, UnitProperty.Attack, 20);
        Require(EquipmentPower.TryPreview(set, sword, out int power) && power == 841 && rogue.combatPower == 821,
            "outfit preview raises 821 to 841 without mutation");
        double attack = rogue.GetPropertyValue(UnitProperty.Attack);
        set.equipment[11] = sword;
        rogue.Restore(set);
        Require(rogue.combatPower == power && rogue.GetPropertyValue(UnitProperty.Attack) == attack + 20,
            "equipped score matches actual attack");
        rogue.ApplyProgress(new HeroProgress { heroId = 42, level = 60 });
        Require(rogue.satietyMax == 218 && rogue.growth.Salary == 64 && rogue.combatPower == 3727, "promotion retained outfit");
        rogue.Destroy();

        var food = new HeroNutrition { units = 4200 };
        Require(food.AdjustCapacity(118) && food.units == 4956 && !food.Below(70), "strict 70 percent after migration");
        food.Consume(1, 5);
        Require(food.units == 4951 && food.remainder == 90 && food.Below(70), "fractional use");
        food.Consume(59, 5);
        Require(food.units == 4602 && food.remainder == 0 && !food.AdjustCapacity(118), "one hour and idempotent resizing");
        food.units = 708;
        Require(food.AtMost(10) && !food.Below(10), "starvation threshold");
        food.Restore(20);
        Require(food.Percent() == 20 && !food.Below(20), "revival minimum");
        var file = Path.GetFullPath(folder + Guid.NewGuid().ToString("N") + ".sqlite3");
        File.Copy(folder + "live.sqlite3", file);
        using (var db = new DataBaseService(file))
        {
            var data = Read(db);
            var sql = Storage(db);
            var world = data.homeWorld;
            var state = world.nutrition[6];
            Require(sql.schemaVersion == 54 && state.capacity == 6360 && state.units == 3053,
                "v52 legacy 2880/6000 -> 3053/6360 in SQL login");
            Require(world.nutrition[1].portions == 10 && world.nutrition[7].capacity == 6240, "other heroes and portion counters preserved");
            Require(Value(sql, "select sum(due) from hero_payroll") == 0, "legacy salary letters did not generate backpay");
            Require(Value(sql, "select count(*) from master_tasks") > 0 && data.heros.Count == 7, "roster and tasks survived upgrade");
            Execute(sql, "UPDATE server_hero SET level=10,experience=0 WHERE id=6");
            Execute(sql, "UPDATE village_mail SET stage=1,gold=-5 WHERE id=-6");
            long stamp = Value(sql, "SELECT sent FROM village_mail WHERE id=-6");
            long gold = Value(sql, "select number from master_resources where prop_id=70001");
            var response = Wages(db, MailAction.PaySalary, 31207, stamp);
            Require(response.wallets[6] == 6 && Value(sql, "select number from master_resources where prop_id=70001") == gold - 5,
                "outstanding salary amount frozen on promotion");
            Require(Wages(db, MailAction.PaySalary, 31207, stamp).wallets[6] == 6, "old wage cannot be collected twice");
        }

        using (var db = new DataBaseService(file))
        {
            var data = Read(db);
            var world = data.homeWorld;
            var sql = Storage(db);
            var first = world.nutrition[6].units;
            Require(first == 3399 && Read(db).homeWorld.nutrition[6].units == first, "reload resized once, original percentage kept");
            long before = Value(sql, "SELECT day FROM hero_payroll WHERE hero_id=6");
            world.elapsedRaw += f64.FromInt(480).Raw;
            db.SaveWorld(world);
            long day = Value(sql, "SELECT day FROM hero_payroll WHERE hero_id=6");
            Require(day == before + 1 && Value(sql, "SELECT due FROM hero_payroll WHERE hero_id=6") == 14,
                "one day accrues 14 gold at level 10");
            db.SaveWorld(world);
            Require(Value(sql, "SELECT due FROM hero_payroll WHERE hero_id=6") == 14,"same checkpoint does not accrue twice");
            long minute = day * 1440 + 1000;
            Wages(db, MailAction.RequestSalary, minute);
            Wages(db, MailAction.RequestSalary, minute + 1);
            var collected = Wages(db, MailAction.Collect, minute + 2);
            Require(collected.letters.Single(x => (int)x.id == -6).gold == -14, "duplicate post keeps one 14 gold request");
            long previous = Value(sql, "SELECT number FROM master_resources WHERE prop_id=70001");
            Execute(sql, "UPDATE master_resources SET number=0 WHERE prop_id=70001");
            Require(Wages(db, MailAction.PaySalary, minute + 3, minute).wallets[6] == 6, "insufficient treasury retains letter");
            Execute(sql, "UPDATE master_resources SET number=" + previous + " WHERE prop_id=70001");
            var paid = Wages(db, MailAction.PaySalary, minute + 4, minute);
            Require(paid.wallets[6] == 20 && Value(sql, "SELECT number FROM master_resources WHERE prop_id=70001") == previous - 14,
                "approved payroll exactly balanced");
            Wages(db, MailAction.RequestSalary, minute + 5);
            Require(Value(sql, "SELECT stage FROM village_mail WHERE id=-6") == 3, "no second request on same day");

            Execute(sql, "INSERT OR REPLACE INTO master_resources VALUES(77101,12)");
            Execute(sql, "UPDATE hero_wallet SET coins=3 WHERE hero_id=6");
            Execute(sql, "DELETE FROM world_recovery WHERE hero_id=6");
            world.recoveries.RemoveAll(x => x.heroId == 6);
            world.recoveries.Add(new HeroRecovery { heroId=6, surgery=true, ticks=HeroRecovery.waiting });
            long treasury = Value(sql, "SELECT number FROM master_resources WHERE prop_id=70001");
            var care = db.SaveWorld(world).clinic;
            Require(care != null && care.fees[6] == 3 && care.income.number == treasury + 3 &&
                Value(sql, "SELECT coins FROM hero_wallet WHERE hero_id=6") == 0, "emergency care credits only the actual fee");
            world.recoveries.Single(x => x.heroId == 6).ticks = HeroRecovery.waiting;
            Require(db.SaveWorld(world).clinic == null, "treatment replay not charged twice");
        }
    }

    private static IEnumerator Play(string action)
    {
        if (action == "verify")
            Verify();

        var path = Path.GetFullPath(folder + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        string file = Path.Combine(path, Config.Excel.propConstById(Config.Excel.CONST_LOCAL_DATABASE_FILE).Value);
        File.Copy(folder + "live.sqlite3", file);
        server = new LocalServer(path, Application.version);
        var db = (DataBaseService)Field(server, "database");
        Read(db);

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

        Require(world != null && master.GetHero(6).satietyMax == 106, "Home loaded migrated copy");
        var show = typeof(HomeWorld).GetMethod("ShowTownReport", hidden);
        var page = Enum.Parse(show.GetParameters()[1].ParameterType, "Heroes");
        Require((bool)show.Invoke(world, new object[] { master, page }), "town hero page opened");
        yield return new WaitForSecondsRealtime(1);
        var labels = UnityEngine.Object.FindObjectsOfType<Text>().Select(t => t.text).ToArray();
        Note("UI " + string.Join(" | ", labels.Where(x => x.Contains("战力") || x.Contains("日薪") || x.Contains("饱食"))));
        Require(labels.Any(x => x.Contains("战力")) && labels.Any(x => x.Contains("日薪")), "hero rating and pay visible");
    }
}


