using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Coordinate a field encounter and report the returning party.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Quest and departure point retained until the party returns.</summary>
    private TaskInteractRequested departure;

    /// <summary>Offer living recruits at the configured departure point.</summary>
    /// <param name="master">Current roster.</param>
    /// <param name="facilityId">Visited facility.</param>
    /// <returns>Whether formation was opened.</returns>
    private bool OpenFormation(MasterEntity master, int facilityId)
    {
        if (departure != null || activity.facilityId != facilityId
            || !IsNearFacility(Config.Excel.facilityConfig[facilityId]))
            return false;

        if (master.tasks.GetStatus(activity.supplyTaskId) != TaskStatus.Claimed)
            return ShowTaskFeedback("请先在旅店完成补给");

        var roster = master.GetHeros().Where(value => logic.TryGetDefender(value.heroId, out _))
            .OrderBy(value => value.heroId).ToArray();
        if (roster.Length < activity.partySize)
            return ShowTaskFeedback("可出战的英雄不足");

        StopMove();
        pendingFacility = 0;
        ShowTaskFeedback(CommonText.Get(Config.Excel.HOME_CHIEF_FORMATION));
        presentation.ShowFormation(roster, activity.partySize, Depart);

        return true;
    }

    /// <summary>Start only after a complete party has been selected.</summary>
    /// <param name="party">Selected hero instances.</param>
    /// <returns>Whether deployment succeeded.</returns>
    private bool Depart(int[] party)
    {
        if (departure != null || activity == null || party.Length != activity.partySize
            || !IsNearFacility(Config.Excel.facilityConfig[activity.facilityId]))
            return false;

        if (logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || logic.actor.currentSkillExecution != null || weaponLoading != null)
            return ShowTaskFeedback("当前无法出征");

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var point = logic.position;
        if (!logic.BeginExpedition(activity.groupId, party))
            return ShowTaskFeedback("队伍未能出发，请重新编队");

        departure = new TaskInteractRequested
        {
            taskId = master.tasks.GetCurrentTask().taskId,
            facilityId = activity.facilityId,
            xRaw = point.X.Raw,
            zRaw = point.Z.Raw,
            heroIds = party
        };

        presentation.ShowRetreat(logic.expeditionRemaining, Retreat);
        ShowTaskFeedback("消灭村外的入侵者");

        return true;
    }

    /// <summary>Resolve combat after the fixed step has finished dispatching damage.</summary>
    private void AdvanceExpedition()
    {
        if (departure == null)
            return;

        if (logic.expeditionDefeated)
        {
            ReturnToVillage();
            ShowTaskFeedback("出征失败，已返村，可重新编队");
        }
        else if (logic.expeditionRemaining == 0)
        {
            var result = departure;
            result.defeatedCount = Config.Excel.worldSpawnConfig[activity.groupId].Count;
            requestedRepair = result.facilityId;
            ReturnToVillage();
            XPluginUtility.FireEvent(result);
        }
        else
        {
            presentation.UpdateRemaining(logic.expeditionRemaining);
        }
    }

    /// <summary>Abandon the encounter without reporting victory.</summary>
    private void Retreat()
    {
        ReturnToVillage();
        ShowTaskFeedback("已撤退，可重新编队");
    }

    /// <summary>Restore Home controls and discard the temporary roster.</summary>
    private void ReturnToVillage()
    {
        logic.EndExpedition();
        presentation.CloseFormation();
        departure = null;
    }
}
