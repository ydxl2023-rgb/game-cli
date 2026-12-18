using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Entity;

/// <summary>Deploy healthy recruits from the authoritative roster.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Resolve revival on the simulation thread, including when the leader cannot move.</summary>
    /// <param name="healer">Station selected in the village.</param>
    /// <param name="opening">First introduction during the cemetery quest.</param>
    /// <returns>Whether the input was queued.</returns>
    private bool RequestRevival(Config.Facility healer, bool opening = false)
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
                    : opening ? CommonText.GetConfigured(healer.Name) + "已解锁"
                    : CommonText.Get(Config.Excel.HOME_TEAM_NO_DEAD));
            });
        });

        return true;
    }

    /// <summary>Apply recruitment or treatment after the committed roster reaches Home.</summary>
    /// <param name="joinedTask">Recruitment just accepted for a visible guest.</param>
    private void RefreshDefenders(int joinedTask = 0)
    {
        if (logic == null || logic.state != VirtualWorldState.Running)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var recruit in master.GetHeros())
        {
            if (!recruit.unlocked || recruit.injured || recruit.recruitTaskId <= 0
                || recruit.heroId == master.mainHeroId || logic.WasDeployed(recruit.heroId))
                continue;

            var task = TaskParameters.Read(recruit.recruitTaskId);
            var site = Config.Excel.facilityConfig[task.facilityId];
            var point = new F64Vector3D(ToFixed(site.X), ToFixed(site.Y), ToFixed(site.Z));
            int guestId = task.visitorTaskId != 0 ? task.visitorTaskId : task.rescueTaskId;
            bool joining = joinedTask == recruit.recruitTaskId && guestId != 0;
            if (joining)
            {
                var guestPoint = presentation.PatientPosition(guestId);
                point = new F64Vector3D(ToFixed(guestPoint.x), ToFixed(guestPoint.y), ToFixed(guestPoint.z));
            }

            var shape = presentation.GetMonsterTemplate(recruit.configurationId);
            var candidate = WorldEventConfiguration.BuildCombatant(recruit, shape);

            F64Vector3D? firstPost = null;
            if (joinedTask == recruit.recruitTaskId && task.patrolX.HasValue && task.patrolZ.HasValue)
                firstPost = new F64Vector3D(ToFixed(task.patrolX.Value), f64.Zero, ToFixed(task.patrolZ.Value));

            if (logic.DeployDefender(recruit.heroId, candidate, point, joining, firstPost))
            {
                if (logic.TryGetDefender(recruit.heroId, out var ally))
                {
                    if (joining || firstPost.HasValue)
                    {
                        presentation.joiningActor = ally.actorId;
                        presentation.joiningSpeech = task.speech;
                    }

                    logic.InstallTalents(ally, recruit.Capture().talents);
                }

                QueueWornOutfit(recruit);
            }
        }
    }
}
