using System;
using System.Linq;
using Oathx.Sql;

/// <summary>Mailbox state belongs to the same local profile as village resources.</summary>
public sealed partial class DataBaseService
{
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

            void Deliver(VillageLetter id)
            {
                session.Execute("INSERT OR IGNORE INTO village_mail(id,stage,sent) VALUES(?,0,?)",
                    (int)id, request.villageMinute);
            }

            Deliver(VillageLetter.Welcome);
            if (tasks.Any(t => t.taskId == lumber.id && t.claimed))
            {
                if (wood - locked >= 20)
                    Deliver(VillageLetter.Timber);

                if (wood - locked >= 8)
                    Deliver(VillageLetter.Fence);
            }

            if ((long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=5") != 0)
                Deliver(VillageLetter.Furnace);

            session.Execute("UPDATE village_mail SET stage=3 WHERE stage=2 AND due<=?", now);
            if (request.action == MailAction.Collect)
                session.Execute("UPDATE village_mail SET stage=CASE WHEN id=1 THEN 3 ELSE 1 END WHERE stage=0");
            else if (request.action == MailAction.Approve)
            {
                var valid = MailTerms.Quote(request.id, request.option, wood, locked, out long logs, out long coins);
                if (!valid || request.quantity != logs)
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

                    if (coins != 0)
                        gold = AddResource(session, 70001, coins);

                    bool work = request.id != VillageLetter.Timber && request.option == 1;
                    session.Execute("UPDATE village_mail SET stage=?,due=?,choice=?,wood=?,gold=? WHERE id=?",
                        work ? 2 : 3, work ? now + 10 : now, request.option, logs, coins, (int)request.id);
                }
            }

            result.balances.Add(new TaskResource { id = 70001, number = gold });
            result.balances.Add(new TaskResource { id = woodId, number = wood });
            foreach (var row in session.Query("SELECT * FROM village_mail ORDER BY sent DESC,id"))
            {
                result.letters.Add(new VillageMailData
                {
                    id = (VillageLetter)Int(row, "id"),
                    stage = (MailStage)Int(row, "stage"),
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
