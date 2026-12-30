using System;
using System.Linq;
using Oathx.Sql;

/// <summary>Mailbox state belongs to the same local profile as village resources.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Retire unapproved calendar requests from towns with no recorded death.</summary>
    private static void RemovePrematureRequest(ISqlSession session)
    {
        foreach (var link in TaskParameters.LinkedRequests())
        {
            long removed = session.Execute("DELETE FROM master_tasks WHERE task_id=? AND claimed=0"
                + " AND NOT EXISTS (SELECT 1 FROM master_tasks WHERE task_id=?)"
                + " AND NOT EXISTS (SELECT 1 FROM village_mail WHERE id=? AND stage=3)",
                link.id, link.request.deathTaskId, link.request.letterId);

            if (removed == 0)
                continue;

            foreach (int id in link.request.followUps)
                session.Execute("DELETE FROM master_tasks WHERE task_id=? AND claimed=0", id);

            foreach (var rule in Config.Excel.taskDirectorConfig.Values.Where(entry => entry.TaskId == link.id))
                session.Execute("DELETE FROM task_dispatch WHERE rule_id=?", rule.ID);

            session.Execute("DELETE FROM village_mail WHERE id=?", link.request.letterId);
        }
    }

    /// <summary>Deliver requests and apply at most one decision under the same write lock.</summary>
    /// <param name="request">Authenticated request or request callback.</param>
    /// <returns>Committed letters and balances.</returns>
    public VillageMailResponse VillageMail(ReqVillageMail request)
    {
        return database.Transaction(session =>
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int woodId = Config.Excel.RESOURCE_WOOD;
            var balances = session.Query(
                    "SELECT prop_id,number FROM master_resources WHERE prop_id IN (?,?)", woodId, 70001)
                .ToDictionary(row => Int(row, "prop_id"), row => row.GetInt64("number"));
            balances.TryGetValue(woodId, out long wood);
            balances.TryGetValue(70001, out long gold);
            var result = new VillageMailResponse();
            var tasks = ReadTasks(session);
            long locked = TaskParameters.GetReserve(tasks, woodId);

            void Deliver(VillageLetter id, int stage = 0)
            {
                session.Execute("INSERT OR IGNORE INTO village_mail(id,stage,sent) VALUES(?,?,?)",
                    (int)id, stage, request.villageMinute);
            }

            var stories = TaskParameters.Letters();
            int current = CurrentTask(tasks);
            int offer = 0;
            if (current != 0)
            {
                int early = TaskParameters.Read(current).earlyMailId;
                if (early > 0 && tasks.Any(task => task.taskId == early && !task.claimed)
                    && tasks.Any(task => task.taskId == hearth.collectId && task.progress > 0))
                {
                    var pending = TaskParameters.Read(early);
                    if (request.id == (VillageLetter)pending.letterId
                        && (request.action == MailAction.PostLetter || request.action == MailAction.HandOver))
                        Deliver(request.id, request.action == MailAction.HandOver ? 3 : 0);
                }
            }

            if (current != 0 && Config.Excel.taskConfig[current].Condition == "CollectMail")
            {
                var story = TaskParameters.Read(current);
                var letter = (VillageLetter)story.letterId;
                if (story.mailType == VillageMailType.Task || story.mailType == VillageMailType.Approval)
                    offer = story.letterId;

                if (story.customerId == 0 && story.deliveryRadius <= 0f)
                    Deliver(letter);
                else if (story.customerId == 0 && request.id == letter && (request.action == MailAction.PostLetter
                    || request.action == MailAction.HandOver))
                {
                    if (request.action == MailAction.PostLetter)
                        Deliver(letter);
                    else
                        session.Execute("INSERT OR IGNORE INTO village_mail(id,stage,sent) VALUES(?,?,?)",
                            story.letterId, story.mailType == VillageMailType.Approval ? 1 : 3, request.villageMinute);
                }
            }

            // An innkeeper may reach the mailbox while another objective is tracked.
            if (request.action == MailAction.PostLetter && (int)request.id == mealSupply.letterId
                && (tasks.Any(task => task.taskId == mealTaskId && !task.claimed && !task.failed)
                    || (long)session.Scalar("SELECT COUNT(*) FROM task_pending WHERE task_id=?", mealTaskId) > 0))
                Deliver(request.id);

            bool staffed = tasks.Any(t => t.taskId == lumber.id && t.claimed);
            var shop = stories.Values.First(item => item.binding == "TimberMarket");
            bool timberSale = request.action == MailAction.PayOrder && ReadOrder(session).stage == CustomerStage.Carrying;
            var progress = tasks.ToDictionary(task => task.taskId);
            bool trading = DirectorSystem.IsOpen(shop, progress);
            if (trading)
            {
                bool needsWages = current == lumber.id
                    && lumber.job.costs.Any(cost => cost.id == products.gold && cost.number > gold);
                Trade(session, request, result, stories, shop, staffed, needsWages, wood - locked, ref gold);

                if (shop.businessAfter == 0 || progress.TryGetValue(shop.businessAfter, out var gate) && gate.claimed)
                    ServeShops(session, request, result, shop.businesses, ref gold);
            }

            if (trading && staffed && wood - locked >= 8)
                Deliver(VillageLetter.Fence);

            if (trading && (long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=5") != 0)
                Deliver(VillageLetter.Furnace);

            session.Execute("UPDATE village_mail SET stage=3 WHERE stage=2 AND due>0 AND due<=?", now);
            if (request.action == MailAction.RequestSalary)
            {
                int hero = -(int)request.id;
                long posted = session.Execute("INSERT OR REPLACE INTO village_mail(id,stage,sent,gold)"
                    + " SELECT -h.id,0,?,-p.due FROM server_hero h JOIN hero_payroll p ON p.hero_id=h.id"
                    + " WHERE h.id=? AND h.unlocked=1 AND h.recruit_task_id>0 AND p.due>0"
                    + " AND NOT EXISTS(SELECT 1 FROM village_mail WHERE id=-h.id AND stage<>3)",
                    request.villageMinute, hero);

                if (posted == 1)
                    session.Execute("UPDATE hero_payroll SET due=0 WHERE hero_id=?", hero);
            }
            else if (request.action == MailAction.PaySalary)
            {
                gold = PaySalary(session, request, result, gold);
            }
            else if (request.action == MailAction.Collect)
            {
                foreach (var story in stories.Values)
                {
                    if (story.mailType != VillageMailType.Approval)
                        result.collectedCount += session.Execute(
                            "UPDATE village_mail SET stage=3 WHERE stage=0 AND id=?", story.letterId);
                }

                result.collectedCount += session.Execute("UPDATE village_mail SET stage=1 WHERE stage=0");
            }
            else if (trading && request.action == MailAction.Approve)
            {
                var valid = MailTerms.Quote(request.id, request.option, out long logs, out long coins);
                if (request.id == VillageLetter.Timber && (long)session.Scalar(
                    "SELECT count(*) FROM village_order WHERE stage=? AND letter=? AND serial=?",
                    (int)CustomerStage.Waiting, (int)request.id, request.serial) == 0)
                    result.error = "订单已变化，请重新查看。";
                else if (!valid || request.quantity != logs)
                    result.error = "可出售的木材已变化，请重新选择。";
                else if ((long)session.Scalar(
                    "SELECT count(*) FROM village_mail WHERE id=? AND stage=1", (int)request.id) == 0)
                    result.error = "这封信已处理或尚未领取。";
                else if (wood + logs < 0 || gold + coins < 0)
                    result.error = "库存不足。";
                else
                {
                    if (logs != 0)
                        wood = AddResource(session, woodId, logs);

                    if (request.id == VillageLetter.Timber)
                    {
                        var stage = logs < 0 ? CustomerStage.Stocked : CustomerStage.Declined;
                        session.Execute("UPDATE village_order SET stage=?,units=?", (int)stage, -logs);
                        coins = 0;
                    }

                    if (coins != 0)
                        gold = AddResource(session, 70001, coins);

                    bool sale = request.id == VillageLetter.Timber && logs < 0;
                    bool work = sale || request.option == 1;
                    session.Execute("UPDATE village_mail SET stage=?,due=?,choice=?,wood=?,gold=? WHERE id=?",
                        work ? 2 : 3, sale ? 0 : work ? now + 10 : now, request.option, logs, coins, (int)request.id);
                }
            }

            if (result.paidShop != 0 || timberSale && ReadOrder(session).stage == CustomerStage.Paid)
                RecordSale(session, tasks, result, ref gold);

            result.order = trading ? ReadOrder(session) : new VillageOrder { stage = CustomerStage.Away };
            result.balances.Add(new TaskResource { id = 70001, number = gold });
            result.balances.Add(new TaskResource { id = woodId, number = wood });
            var recruits = session.Query("SELECT h.id,h.recruit_task_id,COALESCE(w.coins,?) AS coins,"
                + "p.day+CASE WHEN p.due>0 THEN 0 ELSE 1 END AS pay_day FROM server_hero h"
                + " LEFT JOIN hero_wallet w ON w.hero_id=h.id JOIN hero_payroll p ON p.hero_id=h.id"
                + " WHERE h.unlocked=1 AND h.recruit_task_id>0", mealSupply.startingGold)
                .ToDictionary(row => Int(row, "id"));
            foreach (var pair in recruits)
            {
                result.wallets.Add(pair.Key, pair.Value.GetInt64("coins"));
                result.payDays.Add(pair.Key, pair.Value.GetInt64("pay_day"));
            }

            foreach (var row in session.Query("SELECT * FROM village_mail ORDER BY sent DESC,id"))
            {
                int id = Int(row, "id");
                var stage = (MailStage)Int(row, "stage");
                if (id < 0)
                {
                    if (recruits.TryGetValue(-id, out var hero))
                    {
                        result.letters.Add(new VillageMailData
                        {
                            id = (VillageLetter)id,
                            type = VillageMailType.Salary,
                            sender = TaskParameters.Definition(Int(hero, "recruit_task_id")).heroName,
                            stage = stage,
                            sent = row.GetInt64("sent"),
                            gold = row.GetInt64("gold")
                        });
                    }

                    continue;
                }

                if (!stories.ContainsKey(id) && !Enum.IsDefined(typeof(VillageLetter), id))
                    continue;

                if (stories.TryGetValue(id, out var definition) ? !DirectorSystem.IsOpen(definition, progress) : !trading)
                    continue;

                result.letters.Add(new VillageMailData
                {
                    id = (VillageLetter)id,
                    type = stories.TryGetValue(id, out var story) ? story.mailType : VillageMailType.Business,
                    taskId = id == offer && (stage == MailStage.Receipt || stage == MailStage.Pending) ? current : 0,
                    stage = stage,
                    sent = row.GetInt64("sent"),
                    due = row.GetInt64("due"),
                    option = Int(row, "choice"),
                    wood = row.GetInt64("wood"),
                    gold = row.GetInt64("gold")
                });
            }

            result.accounts = ReadAccounts(session, request.villageMinute / 1440);

            return result;
        });
    }

    /// <summary>Prorate the first day and leave legacy pay letters intact without retroactive grants.</summary>
    /// <param name="session">Active login or hire transaction.</param>
    /// <param name="minute">Committed village time.</param>
    private static void StartPayroll(ISqlSession session, long minute)
    {
        var rows = session.Query("SELECT h.id,h.config,h.level,m.sent FROM server_hero h"
            + " LEFT JOIN village_mail m ON m.id=-h.id WHERE h.unlocked=1 AND h.recruit_task_id>0"
            + " AND NOT EXISTS(SELECT 1 FROM hero_payroll p WHERE p.hero_id=h.id)");

        foreach (var row in rows)
        {
            int wage = HeroGrowth.Get(Int(row, "config"), Int(row, "level")).Salary;
            long due = (wage * (1440 - minute % 1440) + 1439) / 1440;
            session.Execute("INSERT INTO hero_payroll VALUES(?,?,?)", Int(row, "id"), minute / 1440,
                row.IsNull("sent") ? due : 0L);
        }
    }

    /// <summary>Keep unpaid days separate from the immutable amount already in the mailbox.</summary>
    /// <param name="session">Current village save.</param>
    /// <param name="day">Absolute date of the simulation.</param>
    private static void AccruePayroll(ISqlSession session, long day)
    {
        var rows = session.Query("SELECT h.id,h.config,h.level FROM server_hero h"
            + " JOIN hero_payroll p ON p.hero_id=h.id WHERE h.unlocked=1 AND h.recruit_task_id>0 AND p.day<?", day);

        foreach (var row in rows)
        {
            int wage = HeroGrowth.Get(Int(row, "config"), Int(row, "level")).Salary;
            session.Execute("UPDATE hero_payroll SET due=due+(?-day)*?,day=? WHERE hero_id=?",
                day, wage, day, Int(row, "id"));
        }
    }

    /// <summary>Transfer only the amount recorded on the collected request, once.</summary>
    private long PaySalary(ISqlSession session, ReqVillageMail request, VillageMailResponse result, long gold)
    {
        int id = (int)request.id;
        long amount = (long)session.Scalar("SELECT COALESCE(MAX(-gold),0) FROM village_mail"
            + " WHERE id=? AND id<0 AND stage=1 AND sent=?", id, request.quantity);
        if (amount <= 0)
            result.error = "工资申请已处理或尚未领取。";
        else if (gold < amount)
            result.error = "小镇金币不足，暂时无法发放工资。";
        else
        {
            session.Execute("UPDATE village_mail SET stage=3 WHERE id=?", id);
            session.Execute("INSERT INTO hero_wallet VALUES(?,?) ON CONFLICT(hero_id) DO UPDATE SET coins=coins+?",
                -id, mealSupply.startingGold + amount, amount);
            RecordTrade(session, request.villageMinute / 1440, 0, 0, -amount);

            return AddResource(session, mealSupply.currencyId, -amount);
        }

        return gold;
    }

    /// <summary>Install a durable inbox for new and existing villages.</summary>
    /// <param name="session">Active database transaction.</param>
    private static void CreateMail(ISqlSession session)
    {
        session.Execute("CREATE TABLE village_mail(id INTEGER PRIMARY KEY,stage INTEGER NOT NULL,sent INTEGER NOT NULL,"
            + "due INTEGER DEFAULT 0,choice INTEGER DEFAULT 0,wood INTEGER DEFAULT 0,gold INTEGER DEFAULT 0)");
    }
}
