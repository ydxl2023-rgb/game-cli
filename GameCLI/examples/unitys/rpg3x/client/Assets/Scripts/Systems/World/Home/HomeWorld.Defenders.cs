using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Entity;

/// <summary>Deploy healthy recruits from the authoritative roster.</summary>
public sealed partial class HomeWorld
{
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

            logic.DeployDefender(recruit.heroId, candidate, point);
        }
    }
}
