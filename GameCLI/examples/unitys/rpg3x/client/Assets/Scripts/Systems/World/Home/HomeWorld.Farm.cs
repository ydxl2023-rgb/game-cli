using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Resolve a field click after the chief reaches the bed or the well.</summary>
public sealed partial class HomeWorld
{
    private readonly int farmingTask = TaskParameters.Bindings()["Farming"];
    private readonly FarmRules farmRules = FarmRules.Read();
    private const int wellStop = -1;
    private const int fireStop = -2;
    private int pouringTask;
    private int pendingPlot;
    private long farmMinute = -1;
    private int watering;
    private f64 waterStarted;
    private Vector3 waterOrigin;

    /// <summary>Prefer a prepared bed, then a dry one, then a ruined bed near the well.</summary>
    private Vector3 FieldDestination(out float radius)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        int index = 0;
        bool prepared = false;
        float best = float.MaxValue;
        var well = new Vector3(farmRules.wellX, 0f, farmRules.wellZ);
        for (int i = 0; i < farmRules.plots.Length; i++)
        {
            var plot = farmRules.plots[i];
            bool repaired = master.crops.TryGetValue(i + 1, out long state);
            if (repaired && state == FarmRules.Wet)
            {
                radius = 1.6f;
                return new Vector3(plot.x, 0f, plot.z);
            }

            float distance = (new Vector3(plot.x, 0f, plot.z) - well).sqrMagnitude;
            if (state > 0 || prepared && !repaired)
                continue;

            if (repaired != prepared || distance < best)
            {
                prepared = repaired;
                best = distance;
                index = i;
            }
        }

        if (NeedsWater())
        {
            radius = 0.5f;
            return well;
        }

        radius = 1.6f;
        return new Vector3(farmRules.plots[index].x, 0f, farmRules.plots[index].z);
    }

    private bool NeedFarmWood()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        return !master.crops.Values.Any(state => state <= FarmRules.Wet) && master.GetResourceValue(Config.Excel.RESOURCE_WOOD) < farmRules.repairWood;
    }

    private bool NeedsWater()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        return master.GetResourceValue(farmRules.waterId) == 0;
    }

    private bool VisitWell(MasterEntity master, bool fromTaskBar = false)
    {
        if (watering == wellStop || master.tasks.awaitingWater)
            return false;

        if (master.GetResourceValue(farmRules.waterId) > 0)
            return ShowTaskFeedback(objective?.useBucket == true ? "水桶已满，前往着火建筑灭火" : "水桶已满，点击田地浇水");

        var well = new Vector3(farmRules.wellX, 0f, farmRules.wellZ);
        if ((chiefGround - well).sqrMagnitude <= 4f)
            return ShowTaskFeedback("点击水井上方的打水按钮");

        if (!RequestMove(well, fromTaskBar, 0.5f))
            return false;

        guideRequested = fromTaskBar;
        return ShowTaskFeedback("到达水井后，点击打水按钮");
    }

    private bool VisitPlot(Vector3 point, bool fromTaskBar = false)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (!CanUseFields(master))
            return false;

        for (int i = 0; i < farmRules.plots.Length; i++)
        {
            var plot = farmRules.plots[i];
            if (Mathf.Abs(point.x - plot.x) > 2.2f || Mathf.Abs(point.z - plot.z) > 2f)
                continue;

            if (RequestMove(new Vector3(plot.x, 0f, plot.z), fromTaskBar, 1.6f))
                pendingPlot = i + 1;

            return true;
        }

        return false;
    }

    /// <summary>Match the field interaction and harvest prompt to the farming unlock.</summary>
    private bool CanUseFields(MasterEntity master)
    {
        return master.tasks.GetStatus(farmingTask) is TaskStatus.Active or TaskStatus.Ready or TaskStatus.Claimed;
    }

    /// <summary>Offer water and ripe field actions beside the same locations used by navigation.</summary>
    private void UpdateFarmHarvest()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        bool available = canHarvest && pendingPlot == 0;
        var well = new Vector3(farmRules.wellX, 0f, farmRules.wellZ);
        bool draw = available && !master.tasks.awaitingWater && master.GetResourceValue(farmRules.waterId) == 0
            && (chiefGround - well).sqrMagnitude <= 4f;
        if (presentation.ShowHarvest("DrawWater", draw ? presentation.WellTop(farmRules.wellId) : null))
        {
            CancelTaskRoute();
            StopMove();
            BeginWater(wellStop, chiefGround, presentation.FacilityCenter(farmRules.wellId));

            return;
        }

        Vector3? target = null;
        if (available && master.crops.Count > 0 && CanUseFields(master))
        {
            for (int i = 0; i < farmRules.plots.Length; i++)
            {
                if (!master.crops.TryGetValue(i + 1, out long ready) || ready <= FarmRules.Wet || ready > farmMinute)
                    continue;

                var plot = farmRules.plots[i];
                var point = new Vector3(plot.x, 0f, plot.z);
                if ((chiefGround - point).sqrMagnitude <= 2.56f)
                {
                    target = point;
                    break;
                }
            }
        }

        if (presentation.ShowHarvest("Harvest", target, 70f))
            VisitPlot(target.Value);
    }

    private void UpdateFarm()
    {
        long minute = logic.clock.time.totalMinutes;
        if (minute == farmMinute && pendingPlot == 0 && watering == 0)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (minute != farmMinute)
        {
            farmMinute = minute;
            presentation.CarryWater(master.GetResourceValue(farmRules.waterId) > 0);
            for (int i = 0; i < farmRules.plots.Length; i++)
            {
                bool intact = master.crops.TryGetValue(i + 1, out long soil);
                presentation.ShowCrop(i, intact, soil, minute, farmRules.growMinutes);
            }
        }

        if (pendingPlot == 0 && watering == 0)
            return;

        if (logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero || logic.actor.currentSkillExecution != null)
        {
            CancelFarm();
            return;
        }

        var position = logic.position;
        var here = new Vector3(position.X.Float, 0, position.Z.Float);
        if (watering != 0)
        {
            AdvanceWater(here);
            return;
        }

        int id = pendingPlot;
        var plot = farmRules.plots[id - 1];
        var target = new Vector3(plot.x, 0f, plot.z);
        if ((here - target).sqrMagnitude > 2.56f)
            return;

        StopMove();
        bool repaired = master.crops.TryGetValue(id, out long ready);
        if (!repaired || ready == FarmRules.Dry)
        {
            if (master.GetResourceValue(farmRules.waterId) == 0)
            {
                ShowTaskFeedback(repaired ? "田地干了，点击水井打水"
                    : $"修复需要木材 ×{farmRules.repairWood} 和一桶水，点击水井打水");
                return;
            }

            long spare = master.GetResourceValue(Config.Excel.RESOURCE_WOOD);
            if (master.crops.Count >= (objective?.reservePlots ?? 0))
                spare -= TaskParameters.GetReserve(master.tasks.Capture(), Config.Excel.RESOURCE_WOOD);

            if (!repaired && spare < farmRules.repairWood)
            {
                ShowTaskFeedback($"修复还需要可用木材 ×{farmRules.repairWood}");
                return;
            }

            BeginWater(id, here, target);
            return;
        }

        if (ready > minute)
        {
            long left = ready - minute;
            ShowTaskFeedback($"{farmRules.crop}还需 {left / 60} 小时 {left % 60} 分钟成熟");
            return;
        }

        SubmitFarm(id, ready == FarmRules.Wet ? TaskOperation.Sow : TaskOperation.Harvest, f64.Zero);
    }

    private void BeginWater(int id, Vector3 here, Vector3 target)
    {
        watering = id;
        waterStarted = logic.clock.elapsedSeconds;
        waterOrigin = here;
        presentation.BeginWater(id == wellStop, target, id == fireStop);
    }

    private void AdvanceWater(Vector3 here)
    {
        if ((here - waterOrigin).sqrMagnitude > 0.16f)
        {
            CancelFarm();
            return;
        }

        if (watering == fireStop && pouringTask != storyId)
        {
            CancelFarm();
            return;
        }

        int id = watering;
        float duration = id == wellStop ? farmRules.drawSeconds : farmRules.pourSeconds;
        var elapsed = logic.clock.elapsedSeconds - waterStarted;
        if (elapsed < f64.FromFloat(duration))
        {
            presentation.SampleWater(elapsed.Float, duration);
            if (id == fireStop)
                presentation.DouseFire(objective.facilityId, elapsed.Float / duration);
            return;
        }

        CancelFarm();
        if (id == fireStop)
        {
            OnFireExtinguished(objective.facilityId, 0, elapsed);
            return;
        }

        SubmitFarm(id, id == wellStop ? TaskOperation.DrawWater : TaskOperation.WaterPlot, elapsed);
    }

    private void CancelFarm()
    {
        pendingPlot = 0;
        if (watering != 0)
        {
            if (watering == fireStop)
                presentation.DouseFire(TaskParameters.Read(pouringTask).facilityId, 0f);

            watering = 0;
            presentation.EndWater();
        }
    }

    private void SubmitFarm(int id, TaskOperation operation, f64 elapsed)
    {
        if (operation == TaskOperation.DrawWater)
            XEntityManager.GetSingleton().QueryEntity<MasterEntity>().tasks.awaitingWater = true;

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            operation = operation,
            plotId = id,
            villageMinute = logic.clock.time.totalMinutes,
            durationRaw = elapsed.Raw,
            xRaw = logic.position.X.Raw,
            zRaw = logic.position.Z.Raw
        });
    }

    internal bool ShowFarmReceipt(TaskOperation operation, MasterEntity master)
    {
        farmMinute = -1;
        if (operation == TaskOperation.DrawWater)
        {
            CancelTaskRoute();
            return ShowTaskFeedback(objective?.useBucket == true
                ? "水已装满，前往着火建筑灭火" : "已装满一桶水，点击田地浇水");
        }

        if (operation == TaskOperation.WaterPlot)
            return ShowTaskFeedback($"田地已浇好，点击播种{farmRules.crop}");

        if (operation == TaskOperation.Sow)
            return ShowTaskFeedback($"已播种{farmRules.crop}，{farmRules.growMinutes / 60f:0.##} 游戏小时后成熟");

        long stock = master.GetResourceValue(farmRules.resource);
        return ShowTaskFeedback($"{farmRules.crop} +{farmRules.yieldCount}，库存 {stock}");
    }
}
