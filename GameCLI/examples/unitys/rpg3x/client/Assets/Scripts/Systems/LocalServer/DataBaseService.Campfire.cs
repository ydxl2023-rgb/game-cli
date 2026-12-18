using System;
using System.Linq;
using Oathx.Sql;

/// <summary>Persist daily wood placement, task progress and campfire fuel atomically.</summary>
public sealed partial class DataBaseService
{

    /// <summary>Session snapshot of the survival objective configuration.</summary>
    private CampfireRules hearth;

    /// <summary>Validate, apply and publish the state of one campfire command.</summary>
    /// <param name="request">Requested operation.</param>
    /// <returns>Updated supply and objectives.</returns>
    public TaskResponse Campfire(ReqCampfire request)
    {
        return database.Transaction(session =>
        {
            var row = session.Query("SELECT * FROM village_fire WHERE id=1").FirstOrDefault();
            var data = row == null ? new CampfireData() : new CampfireData
            {
                version = row.GetInt64("version"),
                minute = row.GetInt64("minute"),
                fuel = Int(row, "fuel"),
                lit = Int(row, "lit") != 0,
                boards = Int(row, "boards")
            };
            long now = Math.Max(data.minute, request.minute);
            bool refresh = row == null || hearth.Day(now) != hearth.Day(data.minute);
            if (refresh)
            {
                var random = new Random(Guid.NewGuid().GetHashCode());
                data.boards = 0;
                var candidates = Enumerable.Range(0, hearth.points.Length).OrderBy(i => random.Next());
                foreach (int slot in candidates.Take(hearth.slots))
                    data.boards |= 1 << slot;
            }

            int fuel = hearth.Remaining(data, now);
            data.lit = hearth.Burning(data, now);
            data.minute = now;
            data.fuel = fuel;
            if (request.action != CampfireAction.Sync)
            {
                if (request.version != data.version || refresh)
                    data.error = "木材或火堆状态已更新，请重试。";
                else
                    data.error = ApplyCampfire(session, request, data);

                if (string.IsNullOrEmpty(data.error))
                {
                    data.action = request.action;
                    data.slot = request.slot;
                    session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
                }
            }

            if (refresh || data.action != CampfireAction.Sync)
                data.version++;

            session.Execute("INSERT OR REPLACE INTO village_fire VALUES(1,?,?,?,?,?)",
                data.version, data.minute, data.fuel, data.lit ? 1 : 0, data.boards);
            var response = ReadTaskResponse(session);
            response.campfire = data;

            return response;
        });
    }

    /// <summary>Install the single village hearth alongside the local profile.</summary>
    /// <param name="session">Current transaction.</param>
    private static void CreateCampfire(ISqlSession session)
    {
        session.Execute("CREATE TABLE village_fire(id INTEGER PRIMARY KEY, version INTEGER, minute INTEGER,"
            + "fuel INTEGER, lit INTEGER, boards INTEGER)");
    }

    /// <summary>Count spare boards already gathered when the evening objective opens.</summary>
    /// <param name="session">Transaction completing the time gate.</param>
    private void CountStoredWood(ISqlSession session)
    {
        var task = Config.Excel.taskConfig[hearth.collectId];
        long wood = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
            hearth.resource);
        session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", Math.Min(wood, task.Target), task.ID);

        if (wood >= task.Target && task.AutoReceive != 0)
            ReceiveTaskReward(session, task.ID);
    }

    /// <summary>Check distance and reserve before consuming wood or marking a pickup.</summary>
    /// <param name="session">Current transaction.</param>
    /// <param name="request">Requested operation.</param>
    /// <param name="data">Fuel snapshot.</param>
    /// <returns>Rejection message or null.</returns>
    private string ApplyCampfire(ISqlSession session, ReqCampfire request, CampfireData data)
    {
        if (request.action == CampfireAction.Destroyed)
        {
            data.lit = false;
            data.fuel = 0;

            return null;
        }

        var tasks = ReadTasks(session);
        int current = CurrentTask(tasks);
        var collect = tasks.First(t => t.taskId == hearth.collectId);
        string condition;
        int progress;
        if (request.action == CampfireAction.ChopWood)
        {
            var rule = hearth.logging;
            if (request.slot < 0 || request.slot >= rule.sites.Length
                || current != hearth.chopId && !tasks.Any(task => task.taskId == hearth.chopId && task.claimed)
                    && (long)session.Scalar(
                    "SELECT count(*) FROM master_facilities WHERE facility_id=?", rule.facilityId) == 0)
                return "请先修复伐木场。";

            var point = rule.sites[request.slot];
            float dx = point.x - request.x;
            float dz = point.z - request.z;
            if (!(dx * dx + dz * dz <= rule.reach * rule.reach))
                return "请靠近可砍伐的树木。";

            AddResource(session, hearth.resource, 1);
            condition = current == hearth.collectId ? "CollectResource" : "ChopWood";
            progress = 1;
        }
        else if (request.action == CampfireAction.Pickup)
        {
            int slot = request.slot;
            bool gathering = current == hearth.collectId || current == hearth.repairCollectId
                || tasks.Any(t => t.taskId == hearth.repairCollectId && t.claimed);
            if ((!collect.claimed && !gathering) || slot < 0 || slot >= hearth.points.Length
                || (data.boards & (1 << slot)) == 0)
                return "木板已被拾取或尚未开放。";

            var point = hearth.points[slot];
            float dx = point.x - request.x;
            float dz = point.z - request.z;
            if (!(dx * dx + dz * dz <= hearth.pickupRadius * hearth.pickupRadius))
                return "请靠近木板。";

            data.boards &= ~(1 << slot);
            AddResource(session, hearth.resource, hearth.amount);
            condition = current == hearth.repairCollectId ? "CollectRepairWood" : "CollectResource";
            progress = hearth.amount;
        }
        else
        {
            float dx = hearth.x - request.x;
            float dz = hearth.z - request.z;
            if (!collect.claimed || !(dx * dx + dz * dz <= hearth.radius * hearth.radius))
                return "请先完成木板收集并靠近火堆。";

            bool ignite = request.action == CampfireAction.Ignite;
            if ((ignite && data.lit) || (!ignite && (request.action != CampfireAction.AddFuel || !data.lit)))
                return "火堆状态已变化，请重试。";

            int cost = ignite ? hearth.igniteCost : hearth.refill;
            int gain = cost * hearth.perWood * 60;
            if (data.fuel + gain > hearth.capacity * 60)
            {
                if (!ignite)
                    return "燃料充足，稍后再添柴。";

                cost = 0;
                gain = 0;
            }

            long wood = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
                hearth.resource);
            long reserve = current == hearth.igniteId ? 0 : TaskParameters.GetReserve(tasks, hearth.resource);
            if (cost > 0 && wood - reserve < cost)
                return "木材不足，请去伐木场拾取木板。";

            AddResource(session, hearth.resource, -cost);
            data.fuel += gain;
            data.lit = true;
            condition = ignite ? "IgniteCampfire" : "AddFuel";
            progress = 1;
        }

        if (current != 0 && Config.Excel.taskConfig[current].Condition == condition)
        {
            var config = Config.Excel.taskConfig[current];
            long next = Math.Min(config.Target, tasks.First(t => t.taskId == current).progress + progress);
            session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", next, current);
            if (next == config.Target && config.AutoReceive != 0)
                ReceiveTaskReward(session, current);
        }

        return null;
    }
}
