using System;
using System.Linq;
using System.Collections.Generic;
using Oathx.Sql;

/// <summary>Persist daily wood placement, task progress and campfire fuel atomically.</summary>
public sealed partial class DataBaseService
{

    /// <summary>Session snapshot of the survival objective configuration.</summary>
    private CampfireRules hearth;

    private static List<TreeStock> ReadTrees(ISqlSession session)
    {
        return session.Query("SELECT * FROM timber_tree ORDER BY id").Select(row => new TreeStock
        {
            id = Int(row, "id"),
            cuts = Int(row, "cuts"),
            worker = Int(row, "worker"),
            picked = Int(row, "picked") != 0
        }).ToList();
    }

    /// <summary>Manual and worker harvests share one finite supply.</summary>
    private static bool Harvest(ISqlSession session, CampfireRules.Point site, int worker)
    {
        session.Execute("INSERT OR IGNORE INTO timber_tree VALUES(?,0,0,0)", site.id);
        return session.Execute("UPDATE timber_tree SET cuts=cuts+1,worker=worker+? WHERE id=? AND cuts<?",
            worker, site.id, site.wood) == 1;
    }

    private void SettleTrees(ISqlSession session, HomeWorldCheckpoint checkpoint)
    {
        if (checkpoint.workerCuts == null || checkpoint.workerCuts.Count == 0)
            return;

        foreach (var site in hearth.logging.sites)
        {
            if (!checkpoint.workerCuts.TryGetValue(site.id, out int total))
                continue;

            long previous = (long)session.Scalar("SELECT COALESCE(SUM(worker),0) FROM timber_tree WHERE id=?", site.id);
            for (long i = previous; i < total; i++)
            {
                if (!Harvest(session, site, 1))
                    throw new InvalidOperationException("Worker exceeded tree capacity.");
            }
        }
    }

    private string CollectSeed(ISqlSession session, ReqCampfire request)
    {
        var rule = hearth.logging;
        if (!hearth.manualLogging || request.slot < 0 || request.slot >= rule.sites.Length)
            return "未找到种子。";

        var site = rule.sites[request.slot];
        float dx = site.x - request.x;
        float dz = site.z - request.z;
        if (!(dx * dx + dz * dz <= rule.seedReach * rule.seedReach))
            return "请靠近种子。";

        var bag = ReadBag(session);
        var stack = bag.items.FirstOrDefault(item => item.propId == rule.seedId);
        if (stack == null && bag.items.Count >= BagEntity.baseCapacity + bag.packs.Sum(pack => Config.Excel.itemConfig[pack.propId].Value))
            return "背包已满，种子已留在地上。";

        if (session.Execute("UPDATE timber_tree SET picked=1 WHERE id=? AND cuts>=? AND picked=0", site.id, site.wood) != 1)
            return "种子尚未掉落或已拾取。";

        if (stack != null)
            session.Execute("UPDATE hero_items SET number=number+? WHERE guid=?", rule.seedCount, stack.guid);
        else
        {
            var item = Config.Excel.itemConfig[rule.seedId];
            InsertItem(session, new ItemData
            {
                guid = Guid.NewGuid().ToString("N"),
                propId = item.ID,
                number = rule.seedCount,
                level = item.Level,
                quality = item.Quality
            }, null, 0);
        }

        return null;
    }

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
            if (row == null || (data.boards >> hearth.points.Length) != 0)
                data.boards = (1 << hearth.slots) - 1;
            else if (data.boards == 0 && request.action == CampfireAction.Sync)
            {
                var tasks = ReadTasks(session);
                int demand = BoardDemand(session, CurrentTask(tasks));
                if (demand > 0)
                {
                    int slots = Math.Min(hearth.slots, (demand + hearth.amount - 1) / hearth.amount);
                    data.boards = (1 << slots) - 1;
                    refresh = true;
                }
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
            data.trees = ReadTrees(session);
            if (data.action == CampfireAction.PickSeed)
                response.bag = ReadBag(session);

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
    /// <param name="current">Objective measuring stored wood.</param>
    private void CountStoredWood(ISqlSession session, int current)
    {
        var task = Config.Excel.taskConfig[current];
        long wood = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
            hearth.resource);
        session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", Math.Min(wood, task.Target), task.ID);

        if (wood >= task.Target && task.AutoReceive != 0)
            ReceiveTaskReward(session, task.ID);
    }

    /// <summary>Allow only the current collection or its configured wood shortage.</summary>
    private int BoardDemand(ISqlSession session, int current)
    {
        if (current == 0)
            return 0;

        var task = Config.Excel.taskConfig[current];
        var rule = TaskParameters.Definition(current);
        if (rule.guide == "Board" && !rule.countStock)
        {
            long progress = (long)session.Scalar("SELECT progress FROM master_tasks WHERE task_id=?", current);

            return (int)(task.Target - progress);
        }

        if (rule.guide != "Board" && rule.shortageGuide != "Board")
            return 0;

        int required = hearth.RequiredWood(task.Condition, rule);
        if (rule.guide == "Board")
            required = (int)task.Target;
        else if (rule.guide == "Field")
        {
            if (ReadCrops(session).Values.Any(value => value <= FarmRules.Wet))
                return 0;

            required = FarmRules.Read().repairWood;
        }

        long stock = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
            hearth.resource);

        return (int)Math.Max(0, required - stock);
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

        if (request.action == CampfireAction.PickSeed)
            return CollectSeed(session, request);

        var tasks = ReadTasks(session);
        int current = CurrentTask(tasks);
        var active = current == 0 ? null : TaskParameters.Definition(current);
        string condition;
        int progress;
        if (request.action == CampfireAction.ChopWood)
        {
            var rule = hearth.logging;
            if (!hearth.manualLogging || request.slot < 0 || request.slot >= rule.sites.Length
                || active?.allowLogging != true
                    && !tasks.Any(task => (task.taskId == hearth.collectId || task.taskId == hearth.chopId) && task.claimed)
                    && (long)session.Scalar(
                    "SELECT count(*) FROM master_facilities WHERE facility_id=?", rule.facilityId) == 0)
                return "请先修复伐木场。";

            var point = rule.sites[request.slot];
            float dx = point.x - request.x;
            float dz = point.z - request.z;
            if (!(dx * dx + dz * dz <= rule.reach * rule.reach))
                return "请靠近可砍伐的树木。";

            if (!Harvest(session, point, 0))
                return "这棵树已经采完了。";

            int logs = 1;
            if (request.helperId > 0 && current != 0)
            {
                int recruit = TaskParameters.Read(current).helperRecruitId;
                if (recruit > 0 && (long)session.Scalar("SELECT count(*) FROM server_hero h WHERE h.id=?"
                    + " AND h.recruit_task_id=? AND h.unlocked=1 AND h.injured=0"
                    + " AND NOT EXISTS(SELECT 1 FROM world_fallen WHERE hero_id=h.id)", request.helperId, recruit) > 0
                    && request.helperSlot >= 0 && request.helperSlot < rule.sites.Length
                    && request.helperSlot != request.slot && Harvest(session, rule.sites[request.helperSlot], 0))
                {
                    data.helperSlot = request.helperSlot;
                    logs++;
                }
            }

            AddResource(session, hearth.resource, logs);
            condition = "ChopWood";
            progress = logs;
        }
        else if (request.action == CampfireAction.Pickup)
        {
            int slot = request.slot;
            if (BoardDemand(session, current) <= 0 || slot < 0 || slot >= hearth.points.Length
                || (data.boards & (1 << slot)) == 0)
                return "木板已被拾取或尚未开放。";

            var point = hearth.points[slot];
            float dx = point.x - request.x;
            float dz = point.z - request.z;
            if (!(dx * dx + dz * dz <= hearth.pickupRadius * hearth.pickupRadius))
                return "请靠近木板。";

            data.boards &= ~(1 << slot);
            AddResource(session, hearth.resource, hearth.amount);
            condition = active.guide == "Board" ? Config.Excel.taskConfig[current].Condition : null;
            progress = hearth.amount;
        }
        else
        {
            float dx = hearth.x - request.x;
            float dz = hearth.z - request.z;
            if (!tasks.Any(task => task.taskId == hearth.collectId && task.claimed) || !(dx * dx + dz * dz <= hearth.radius * hearth.radius))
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
                return "木材不足，请到大门旁拾取。";

            AddResource(session, hearth.resource, -cost);
            data.fuel += gain;
            data.lit = true;
            condition = ignite ? "IgniteCampfire" : "AddFuel";
            progress = 1;
        }

        if (active?.countStock == true
            && (request.action == CampfireAction.ChopWood || request.action == CampfireAction.Pickup))
            CountStoredWood(session, current);
        else if (current != 0 && Config.Excel.taskConfig[current].Condition == condition)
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
