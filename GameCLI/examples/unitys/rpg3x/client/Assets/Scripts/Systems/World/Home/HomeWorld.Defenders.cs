using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Entity;

/// <summary>Deploy healthy recruits from the authoritative roster.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Resolve revival on the simulation thread, including when the leader cannot move.</summary>
    /// <param name="healer">Station selected in the village.</param>
    /// <returns>Whether the input was queued.</returns>
    private bool RequestRevival(Config.Facility healer)
    {
        var site = new F64Vector3D(ToFixed(healer.X), ToFixed(healer.Y), ToFixed(healer.Z));
        var world = inputWorld;
        var runner = battleThread;
        runner.SendInput(() =>
        {
            int count = world.ReviveHeroes(site);
            runner.Dispatch(() =>
            {
                if (count > 0)
                {
                    var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                    foreach (var entry in master.GetUnlockHeros())
                        QueueWornOutfit(entry);
                }

                ShowTaskFeedback(count > 0 ? CommonText.Get(Config.Excel.HOME_TEAM_REVIVED, count)
                    : CommonText.Get(Config.Excel.HOME_TEAM_NO_DEAD));
            });
        });

        return true;
    }

    /// <summary>Apply recruitment or treatment after the committed roster reaches Home.</summary>
    private void RefreshDefenders()
    {
        if (logic == null || logic.state != VirtualWorldState.Running)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var recruit in master.GetHeros())
        {
            if (!recruit.unlocked || recruit.injured || recruit.recruitTaskId <= 0
                || recruit.heroId == master.mainHeroId || logic.WasDeployed(recruit.heroId))
                continue;

            var site = Config.Excel.facilityConfig[TaskParameters.Read(recruit.recruitTaskId).facilityId];
            var point = new F64Vector3D(ToFixed(site.X), ToFixed(site.Y), ToFixed(site.Z));
            var shape = presentation.GetMonsterTemplate(recruit.configurationId);
            var candidate = WorldEventConfiguration.BuildCombatant(recruit, shape);

            if (logic.DeployDefender(recruit.heroId, candidate, point))
            {
                if (logic.TryGetDefender(recruit.heroId, out var ally))
                    logic.InstallTalents(ally, recruit.Capture().talents);

                QueueWornOutfit(recruit);
            }
        }
    }
}
