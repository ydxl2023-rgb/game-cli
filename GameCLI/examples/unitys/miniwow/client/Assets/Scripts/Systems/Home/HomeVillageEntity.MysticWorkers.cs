using System.Linq;
using Config;

/// <summary>Exchange a permanent worker for stored experience in the recruitment flow.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Recover actual training costs plus the configured dismissal reward.</summary>
    /// <param name="worker">Current instance before dismissal.</param>
    /// <returns>Amount of stored worker experience to credit.</returns>
    internal static long MysticDismissReward(ManorWorkerState worker)
    {
        var definition = Excel.manorWorkerConfig[worker.defId];
        long total = Excel.manorWorkerQualityConfig[definition.Quality].BreakAmount;
        var previous = new ManorWorkerState { defId = worker.defId };
        for (previous.level = 1; previous.level < worker.level; previous.level++)
            total = checked(total + ManorTrainingCost(previous));

        return total;
    }

    /// <summary>Dismiss the selected worker only while an actual hire is waiting for space.</summary>
    /// <param name="request">Confirmed worker and both displayed revisions.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <returns>Whether the recall, roster change and refund committed together.</returns>
    internal bool DismissMysticWorker(ReqManorExplore request, long now)
    {
        return ChangeMystic(request.revision, now, next =>
        {
            var land = next.manor;
            var run = next.mysticRealm.run;
            int index = request.index;
            if (request.manorRevision != land.revision || run == null || run.pending != null || run.settled
                || index < 0 || index >= run.cells.Count || !run.sweep && run.curPos != index
                || run.cells[index].status != MysticCellStatus.Recruitable)
                return false;

            var roster = Excel.manorWorkerConfig;
            var worker = land.workers.Find(w => w.id == request.workerId);
            if (worker == null || land.workers.Sum(w => roster[w.defId].PersonNum)
                + roster[run.cells[index].workerId].PersonNum <= land.population)
                return false;

            var point = land.points.Find(p => p.workers.Contains(worker.id));
            if (point != null)
            {
                if (point.endTime <= now)
                    return false;

                point.workers.Remove(worker.id);
                if (point.workers.Count > 0)
                {
                    if (!AssignManor(land, point, point.workers, now))
                        return false;
                }
                else
                {
                    point.position = ManorDistance(point, now);
                    point.startTime = point.endTime = 0;
                    point.speed = 0;
                }
            }

            int quality = roster[worker.defId].Quality;
            Add(next, Excel.manorWorkerQualityConfig[quality].BreakItemID, MysticDismissReward(worker));
            land.workers.Remove(worker);
            land.receipts.Add(++land.revision, $"Dismiss/{now}//{worker.id}/{land.level}/{land.auraLevel}");

            return true;
        });
    }
}
