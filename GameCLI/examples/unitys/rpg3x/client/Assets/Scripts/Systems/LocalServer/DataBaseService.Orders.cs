using System.Linq;
using Oathx.Sql;

/// <summary>One buyer at a time, with inventory and payment committed at separate milestones.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Install the trading ledger without taking wood from an existing player.</summary>
    private static void CreateOrders(ISqlSession session)
    {
        session.Execute("CREATE TABLE village_order(serial INTEGER,stage INTEGER,letter INTEGER,"
            + "units INTEGER,counter INTEGER,next_visit INTEGER)");
        session.Execute("INSERT INTO village_order VALUES(0,0,0,0,0,0)");

        int worker = TaskParameters.Worker("LumberMill").id;
        int chop = TaskParameters.Bindings()["Logging"];
        session.Execute("UPDATE master_tasks SET claimed=0,progress=0 WHERE task_id=? AND NOT EXISTS"
            + "(SELECT 1 FROM master_tasks WHERE task_id=? AND claimed=1)", chop, worker);
    }

    /// <summary>Recover the last committed customer milestone on reconnect.</summary>
    private static VillageOrder ReadOrder(ISqlSession session)
    {
        var row = session.Query("SELECT * FROM village_order").Single();

        return new VillageOrder
        {
            serial = Int(row, "serial"),
            stage = (CustomerStage)Int(row, "stage"),
            letter = (VillageLetter)Int(row, "letter"),
            units = Int(row, "units"),
            counter = Int(row, "counter") != 0 && TaskParameters.Worker("Cashier").id != 0,
            millGold = row.GetInt64("mill_gold"),
            nextVisit = row.GetInt64("next_visit")
        };
    }

    /// <summary>
    /// Reserve the buyer route without publishing a collection objective.
    /// </summary>
    private static bool StartVisit(ISqlSession session, int letter)
    {
        return session.Execute("UPDATE village_order SET serial=serial+1,stage=?,letter=?,units=0,counter=0 WHERE stage=?",
            (int)CustomerStage.Arriving, letter, (int)CustomerStage.Away) == 1;
    }

    /// <summary>Keep receipts at the mill while the chief or the building is down.</summary>
    /// <param name="session">Current village transaction.</param>
    /// <returns>Whether the chief can receive this payout.</returns>
    private bool CanCollectMillGold(ISqlSession session)
    {
        var mill = Config.Excel.facilityConfig[lumber.job.facilityId];

        return (long)session.Scalar("SELECT COUNT(*) FROM master_facilities WHERE facility_id=?"
            + " AND NOT EXISTS(SELECT 1 FROM world_buildings WHERE building_id=? AND hp_raw<=0)"
            + " AND NOT EXISTS(SELECT 1 FROM world_fallen WHERE hero_id="
            + "(SELECT main_hero_id FROM master_player WHERE pid=1))", mill.ID, mill.BuildingId) != 0;
    }

    /// <summary>Accept arrivals only for this visit and pay exactly once after pickup.</summary>
    /// <param name="session">Current village transaction.</param>
    /// <param name="request">Customer or collection milestone.</param>
    /// <param name="result">Reply for the accepted transaction.</param>
    /// <param name="stories">Task letters keyed by letter id.</param>
    /// <param name="market">Repeat customer route and stock threshold.</param>
    /// <param name="staffed">Whether the mill employs a lumberjack.</param>
    /// <param name="needsWages">Allow a direct sale to finance the initial hire.</param>
    /// <param name="spare">Available timber outside task reserves.</param>
    /// <param name="gold">Current wallet balance after settlement.</param>
    private void Trade(ISqlSession session, ReqVillageMail request, VillageMailResponse result,
        System.Collections.Generic.Dictionary<int, TaskParameters> stories, TaskParameters market,
        bool staffed, bool needsWages, long spare, ref long gold)
    {
        var order = ReadOrder(session);
        if (request.action == MailAction.CollectMillGold)
        {
            if (staffed && order.millGold > 0 && CanCollectMillGold(session))
            {
                session.Execute("UPDATE village_order SET mill_gold=0");
                gold = AddResource(session, products.gold, order.millGold);
                session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
                result.collectedMillGold = order.millGold;
            }

            return;
        }

        if (order.stage == CustomerStage.Away)
        {
            if ((staffed || needsWages) && spare >= market.minimumStock && request.villageMinute >= order.nextVisit)
                StartVisit(session, (int)VillageLetter.Timber);

            return;
        }

        bool scripted = stories.TryGetValue((int)order.letter, out var shop) && shop.customerId > 0;
        if (!scripted)
            shop = market;

        if (request.serial != order.serial)
            return;

        if (request.action == MailAction.PostOrder && order.stage == CustomerStage.Arriving)
        {
            session.Execute("INSERT OR REPLACE INTO village_mail(id,stage,sent) VALUES(?,0,?)",
                (int)order.letter, request.villageMinute);
            session.Execute("UPDATE village_order SET stage=?", (int)CustomerStage.Waiting);

            if (scripted)
            {
                var rule = Config.Excel.taskDirectorConfig.Values.Single(entry => entry.Mode == "Day"
                    && TaskParameters.Definition(entry.TaskId).letterId == shop.letterId);
                session.Execute("INSERT OR IGNORE INTO task_pending VALUES(?)", rule.TaskId);
            }
        }
        else if (request.action == MailAction.TakeOrder && order.stage == CustomerStage.Stocked)
        {
            int hire = TaskParameters.Worker("Cashier").id;
            session.Execute("UPDATE village_order SET stage=?,counter=EXISTS"
                + "(SELECT 1 FROM master_tasks WHERE task_id=? AND claimed=1)", (int)CustomerStage.Carrying, hire);
        }
        else if (request.action == MailAction.PayOrder && order.stage == CustomerStage.Carrying)
        {
            if (scripted && shop.paymentTaskId > 0 && CurrentTask(ReadTasks(session)) != shop.paymentTaskId)
                return;

            long coins = order.units * MailTerms.unitPrice;
            bool deposit = staffed && order.letter == VillageLetter.Timber && !scripted && !order.counter;
            if (!deposit)
                gold = AddResource(session, products.gold, coins);

            RecordTrade(session, request.villageMinute / 1440, hearth.logging.facilityId, order.units, coins);
            session.Execute("UPDATE village_order SET stage=?,mill_gold=mill_gold+?",
                (int)CustomerStage.Paid, deposit ? coins : 0);
            session.Execute("UPDATE village_mail SET stage=3,gold=?,wood=?,due=0 WHERE id=?",
                coins, -order.units, (int)order.letter);
            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

            if (scripted && shop.paymentTaskId > 0)
            {
                int id = shop.paymentTaskId;
                session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", Config.Excel.taskConfig[id].Target, id);
                ReceiveTaskReward(session, id);
                result.payment = ReadTaskResponse(session);
            }
        }
        else if (request.action == MailAction.LeaveVillage
            && (order.stage == CustomerStage.Paid || order.stage == CustomerStage.Declined))
        {
            session.Execute("UPDATE village_order SET stage=?,next_visit=?", (int)CustomerStage.Away,
                request.villageMinute + shop.intervalMinutes);
        }
    }
}
