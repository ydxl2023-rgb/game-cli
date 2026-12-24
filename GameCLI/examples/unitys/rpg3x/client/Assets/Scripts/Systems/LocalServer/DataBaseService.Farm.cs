using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Sql;

/// <summary>Commit one field action and its resource changes together.</summary>
public sealed partial class DataBaseService
{
    private static Dictionary<int, long> ReadCrops(ISqlSession session)
    {
        return session.Query("SELECT * FROM town_crop").ToDictionary(row => Int(row, "plot_id"),
            row => row.GetInt64("ready_minute"));
    }

    /// <summary>Use the configured number of occupied beds or count new planting actions.</summary>
    private static void CompleteSowing(ISqlSession session, int current, bool planted = false)
    {
        if (current == 0)
            return;

        var task = Config.Excel.taskConfig[current];
        if (task.Condition != "SowCrop")
            return;

        bool growing = TaskParameters.Read(current).countGrowing;
        if (!growing && !planted)
            return;

        long count = growing
            ? (long)session.Scalar("SELECT count(*) FROM town_crop WHERE ready_minute>0")
            : (long)session.Scalar("SELECT progress FROM master_tasks WHERE task_id=?", current) + 1;

        long progress = System.Math.Min(task.Target, count);
        session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", progress, current);
        if (progress == task.Target && task.AutoReceive != 0)
            ReceiveTaskReward(session, current);
    }

    private TaskResponse TendPlot(ReqTaskInteract request)
    {
        var rules = FarmRules.Read();
        int id = request.plotId;
        bool drawing = request.operation == TaskOperation.DrawWater;
        if (!drawing && (id < 1 || id > rules.plots.Length))
            return null;

        var x = f64.FromRaw(request.xRaw) - f64.FromFloat(drawing ? rules.wellX : rules.plots[id - 1].x);
        var z = f64.FromRaw(request.zRaw) - f64.FromFloat(drawing ? rules.wellZ : rules.plots[id - 1].z);
        if (x * x + z * z > f64.FromInt(4))
            return null;

        return database.Transaction(session =>
        {
            if (!drawing)
            {
                int farming = TaskParameters.Bindings()["Farming"];
                var tasks = ReadTasks(session);
                if (CurrentTask(tasks) != farming && !tasks.Any(task => task.taskId == farming && task.claimed))
                    return null;
            }

            // Check this plot in the transaction, independent of other shops' revisions.
            var crops = ReadCrops(session);
            bool intact = crops.TryGetValue(id, out long ready);
            switch (request.operation)
            {
                case TaskOperation.DrawWater:
                    if (request.durationRaw < f64.FromFloat(rules.drawSeconds).Raw)
                        return null;

                    if (session.Execute("INSERT INTO master_resources VALUES(?,1) ON CONFLICT(prop_id) "
                        + "DO UPDATE SET number=1 WHERE number=0", rules.waterId) == 0)
                        return null;

                    break;
                case TaskOperation.WaterPlot:
                    if (request.durationRaw < f64.FromFloat(rules.pourSeconds).Raw || intact && ready != FarmRules.Dry)
                        return null;

                    if (!intact)
                    {
                        long wood = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
                            Config.Excel.RESOURCE_WOOD);
                        var tasks = ReadTasks(session);
                        int objective = CurrentTask(tasks);
                        long reserve = objective != 0 && crops.Count < TaskParameters.Read(objective).reservePlots
                            ? 0 : TaskParameters.GetReserve(tasks, Config.Excel.RESOURCE_WOOD);
                        if (wood - reserve < rules.repairWood)
                            return null;
                    }

                    if (session.Execute("UPDATE master_resources SET number=0 WHERE prop_id=? AND number=1",
                        rules.waterId) == 0)
                        return null;

                    if (!intact)
                        AddResource(session, Config.Excel.RESOURCE_WOOD, -rules.repairWood);

                    session.Execute("INSERT OR REPLACE INTO town_crop VALUES(?,?)", id, FarmRules.Wet);
                    break;
                case TaskOperation.Sow:
                    if (!intact || ready != FarmRules.Wet)
                        return null;

                    session.Execute("UPDATE town_crop SET ready_minute=? WHERE plot_id=?",
                        request.villageMinute + rules.growMinutes, id);
                    CompleteSowing(session, CurrentTask(ReadTasks(session)), true);

                    break;
                case TaskOperation.Harvest:
                    if (!intact || ready <= FarmRules.Wet || ready > request.villageMinute)
                        return null;

                    session.Execute("UPDATE town_crop SET ready_minute=? WHERE plot_id=?", FarmRules.Dry, id);
                    AddResource(session, rules.resource, rules.yieldCount);
                    break;
            }

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
            var result = ReadOrderResponse(session, request);
            result.crops = ReadCrops(session);

            return result;
        });
    }
}
