using System.Linq;
using Config;

/// <summary>Resolve a paid three-team battle before presentation and retire that precise attempt once.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Project living owned heroes with their actual equipment and progression.</summary>
    /// <param name="snapshot">Detached deployment model.</param>
    internal void PrepareMysticHeroes(MysticRealmSave snapshot)
    {
        snapshot.roster = HeroCard.Capture(this).Where(card => card.star > 0
            && heroes.Contains(card.heroId) && heroes.Find(card.heroId).healthPercent > 0
            && HeroResources.BattleReady(card.heroId)).OrderByDescending(card => card.power).ToArray();
        snapshot.heroes = snapshot.roster.Select(card => card.heroId).ToArray();
        snapshot.powers = snapshot.roster.ToDictionary(card => card.heroId, card => card.power);
    }

    /// <summary>Commit a frozen report together with the encounter cost.</summary>
    /// <param name="revision">Expected map revision.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <param name="index">Selected cell.</param>
    /// <param name="badge">Spend badges instead of action points for rescue.</param>
    /// <param name="teams">Ordered nonempty lanes.</param>
    /// <returns>Whether a report was created.</returns>
    internal bool BeginMysticBattle(long revision, long now, int index, bool badge, int[][] teams)
    {
        return ChangeMystic(revision, now, next =>
        {
            var run = next.mysticRealm.run;
            if (run == null || run.pending != null || run.settled || index < 0 || index >= run.cells.Count
                || !run.sweep && run.curPos != index || teams?.Length != 3
                || teams.Any(team => team == null || team.Length < 1 || team.Length > 5))
                return false;

            var ids = teams.SelectMany(team => team).ToArray();
            if (ids.Distinct().Count() != ids.Length || ids.Any(id => !heroes.Contains(id)
                || !HeroResources.BattleReady(id) || heroes.Find(id).healthPercent <= 0))
                return false;

            var cell = run.cells[index];
            bool rescue = cell.status == MysticCellStatus.RescueBattle;
            if (!rescue && (cell.status != MysticCellStatus.EndBattle || badge))
                return false;

            int cost = rescue ? Excel.mysticRealmWorkerConfig[cell.workerId].Ap : cell.nodeValue;
            if (badge)
            {
                if (run.sweep && run.badgeUsed
                    || !SpendManor(next, Excel.mysticRealmGlobalConfig[1].APBadgeId, cost))
                    return false;

                run.badgeUsed = run.sweep;
            }
            else
            {
                if (cost > run.ap)
                    return false;

                run.ap -= cost;
                run.costAp += cost;
                if (rescue)
                    run.pendingRescueAp = cost;
            }

            var owners = teams.Select(team => team.Select(id => heroes.Find(id)).ToArray()).ToArray();
            var gear = ids.Select(id => BlacksmithEntity.CaptureAttributes(state, id)).ToArray();
            var inputs = new FightRuleSnapshot(Excel.mysticRealmBattleConfig[cell.battleId], gear);
            run.pending = FightResolver.Resolve(cell.battleId, owners, inputs);
            run.battleIndex = index;
            next.mysticRealm.teams = teams.Select(team => team.ToArray()).ToArray();

            return run.pending.formation.Count == teams.Length;
        });
    }

    /// <summary>Change speed only for the displayed report.</summary>
    /// <param name="revision">Displayed map revision.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <returns>Whether the speed was changed.</returns>
    internal bool ToggleMysticSpeed(long revision, long now)
    {
        return ChangeMystic(revision, now, next =>
        {
            if (next.mysticRealm.run?.pending == null)
                return false;

            next.mysticRealm.speedup = !next.mysticRealm.speedup;

            return true;
        });
    }

    /// <summary>Retire a paid battle without accepting any result supplied by a widget.</summary>
    /// <param name="revision">Displayed battle revision.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <param name="attempt">Identity of the report presented.</param>
    /// <returns>Whether the authoritative outcome was applied.</returns>
    internal bool FinishMysticBattle(long revision, long now, string attempt)
    {
        return ChangeMystic(revision, now, next =>
        {
            var run = next.mysticRealm.run;
            var report = run?.pending;
            if (report == null || report.attemptId != attempt || report.mode != FightMode.MysticRealm)
                return false;

            var cell = run.cells[run.battleIndex];
            if (cell.battleId != report.stageId || cell.status != MysticCellStatus.RescueBattle
                && cell.status != MysticCellStatus.EndBattle)
                return false;

            if (report.won)
                run.rescueAp += run.pendingRescueAp;

            run.pendingRescueAp = 0;
            run.pending = null;
            if (!report.won)
                return true;

            if (cell.status == MysticCellStatus.EndBattle)
                AdvanceMystic(next);
            else
            {
                cell.status = MysticCellStatus.Recruitable;
                run.rescues.Add(run.sceneId);
            }

            return true;
        });
    }
}
