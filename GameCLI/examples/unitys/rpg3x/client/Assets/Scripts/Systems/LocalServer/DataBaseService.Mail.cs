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

            bool staffed = tasks.Any(t => t.taskId == lumber.id && t.claimed);
            var shop = stories.Values.First(item => item.binding == "TimberMarket");
            bool timberSale = request.action == MailAction.PayOrder && ReadOrder(session).stage == CustomerStage.Carrying;
            var progress = tasks.ToDictionary(task => task.taskId);
            bool trading = DirectorSystem.IsOpen(shop, progress);
            if (trading)
            {
                Trade(session, request, result, stories, shop, offer, staffed, wood - locked, ref gold);
                ServeShops(session, request, result, shop.businesses, ref gold);
            }

            if (trading && staffed && wood - locked >= 8)
                Deliver(VillageLetter.Fence);

            if (trading && (long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=5") != 0)
                Deliver(VillageLetter.Furnace);

            session.Execute("UPDATE village_mail SET stage=3 WHERE stage=2 AND due>0 AND due<=?", now);
            if (request.action == MailAction.Collect)
            {
                foreach (var story in stories.Values)
                {
                    if (story.mailType != VillageMailType.Approval)
                        session.Execute("UPDATE village_mail SET stage=3 WHERE stage=0 AND id=?", story.letterId);
                }

                session.Execute("UPDATE village_mail SET stage=1 WHERE stage=0");
            }
            else if (trading && request.action == MailAction.Approve)
            {
                var valid = MailTerms.Quote(request.id, request.option, wood, locked, out long logs, out long coins);
                if (request.id == VillageLetter.Timber && (long)session.Scalar(
                    "SELECT count(*) FROM village_order WHERE stage=? AND letter=? AND serial=?",
                    (int)CustomerStage.Waiting, (int)request.id, request.serial) == 0)
                    result.error = "订单已变化，请重新查看。";
                else if (!valid || request.quantity != logs)
                    result.error = "可出售的木材已变化，请重新选择。";
                else if ((long)session.Scalar(
                    "SELECT count(*) FROM village_mail WHERE id=? AND stage=1", (int)request.id) == 0)
                    result.error = "这封信已处理或尚未领取。";
                else if ((logs < 0 && wood + logs < locked)
                    || (coins < 0 && gold + coins < TaskParameters.GetReserve(tasks, 70001)))
                    result.error = "可用资源不足，主线预留不能动用。";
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
            foreach (var row in session.Query("SELECT * FROM village_mail ORDER BY sent DESC,id"))
            {
                int id = Int(row, "id");
                var stage = (MailStage)Int(row, "stage");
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

            return result;
        });
    }

    /// <summary>Install a durable inbox for new and existing villages.</summary>
    /// <param name="session">Active database transaction.</param>
    private static void CreateMail(ISqlSession session)
    {
        session.Execute("CREATE TABLE village_mail(id INTEGER PRIMARY KEY,stage INTEGER NOT NULL,sent INTEGER NOT NULL,"
            + "due INTEGER DEFAULT 0,choice INTEGER DEFAULT 0,wood INTEGER DEFAULT 0,gold INTEGER DEFAULT 0)");
    }
}
