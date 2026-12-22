using System;

/// <summary>Persists dynamic recruitment through the existing single village transaction.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Commits daily quotas or one candidate-pool transition without changing paid results.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <param name="step">Original call interaction.</param>
    /// <param name="nowMilliseconds">UTC epoch milliseconds.</param>
    /// <returns>Whether recruitment state changed and was persisted.</returns>
    public bool PrepareRecruitPool(RecruitEntity recruit, Config.RecruitStep step, long nowMilliseconds)
    {
        var next = Candidate(VillageWrite.Recruit | VillageWrite.Daily | VillageWrite.Trial);
        if (!recruit.PrepareCallPool(next, step, nowMilliseconds))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits one free, paid, abandoned or automatic pool replacement.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <param name="step">Original call interaction.</param>
    /// <param name="kind">Actual refresh source.</param>
    /// <param name="transactionId">Stable operation identity.</param>
    /// <param name="nowMilliseconds">UTC epoch milliseconds.</param>
    /// <param name="suppressWarningToday">Explicit consent to suppress the original abandon warning for this day.</param>
    /// <returns>Whether this new refresh was persisted.</returns>
    public bool RefreshRecruitPool(RecruitEntity recruit, Config.RecruitStep step, RecruitRefreshKind kind,
        string transactionId, long nowMilliseconds, bool suppressWarningToday = false)
    {
        var next = Candidate(VillageWrite.Recruit | VillageWrite.Daily | VillageWrite.Trial);
        if (!recruit.RefreshCallPool(next, step, kind, transactionId, nowMilliseconds))
            return false;

        if (kind == RecruitRefreshKind.Abandon && suppressWarningToday)
            next.recruit.callAbandonWarningDay = next.recruit.callDay;

        Commit(next);

        return true;
    }

    /// <summary>Persists the selected equal-value multiplier before a pool has been drawn.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <param name="step">Original call interaction.</param>
    /// <param name="multiplier">One or the configured multiple-unit count.</param>
    /// <returns>Whether a new valid selection was persisted.</returns>
    public bool SetRecruitMultiply(RecruitEntity recruit, Config.RecruitStep step, int multiplier)
    {
        var next = Candidate(VillageWrite.Recruit | VillageWrite.Daily | VillageWrite.Trial);
        if (!recruit.SetCallMultiply(next, step, multiplier))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits the call cost, equal-value result, experience, random stream and receipt together.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <param name="step">Original normal-call interaction.</param>
    /// <param name="tasks">Actual prerequisites and active task observations.</param>
    /// <param name="transactionId">Stable operation identity.</param>
    /// <param name="multiplier">Selected unit count.</param>
    /// <param name="useDiamond">Whether this is a premium-currency continuation.</param>
    /// <param name="nowMilliseconds">UTC epoch milliseconds.</param>
    /// <returns>Whether a new call was persisted.</returns>
    public bool ExecuteRecruitCall(RecruitEntity recruit, Config.RecruitStep step, TaskCollectionEntity tasks,
        string transactionId, int multiplier, bool useDiamond, long nowMilliseconds)
    {
        var next = Candidate(VillageWrite.Recruit | VillageWrite.Daily | VillageWrite.Trial);
        if (!recruit.Call(next, step, tasks, transactionId, multiplier, useDiamond, nowMilliseconds))
            return false;

        // Older configuration bundles only supported the guaranteed first call.
        int limit = Config.Excel.recruitCallSettingConfig[1].AutoDeployedHeroes;
        bool autoDeploy = limit > 0 ? heroes.count < limit : state.recruit.regularCount == 0;
        if (next.recruit.pendingCallNewHero && autoDeploy)
        {
            var roster = new HeroCollectionEntity(next);
            try
            {
                BattleDeploymentEntity.Execute(next, roster, next.recruit.pendingCall, true, automatic: true);
            }
            finally
            {
                roster.Destroy();
            }
        }

        Commit(next);

        return true;
    }
}
