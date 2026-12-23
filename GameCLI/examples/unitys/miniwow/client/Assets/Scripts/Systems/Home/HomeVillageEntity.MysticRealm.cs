using System;
using System.Collections.Generic;
using System.Linq;
using Config;

/// <summary>Owns entry costs, map progression and inventory settlement in the village transaction.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Check both the persisted unlock receipt and the active task collection.</summary>
    internal bool mysticUnlocked
    {
        get
        {
            return manorUnlocked && state.manor.level > 0
                && HasTaskReceipt(Excel.mysticRealmGlobalConfig[1].UnlockTaskID);
        }
    }

    /// <summary>Read current exploration without sharing a mutable profile with the page.</summary>
    /// <param name="now">Unix time in milliseconds.</param>
    /// <returns>Detached realm snapshot including current wallet balances.</returns>
    internal MysticRealmSave ReadMysticRealm(long now)
    {
        var snapshot = VillageCopy.Copy(state.mysticRealm);
        var config = Excel.mysticRealmGlobalConfig[1];
        RefreshMysticDay(snapshot, now);
        snapshot.tickets = Count(config.TicketId);
        snapshot.badges = Count(config.APBadgeId);
        snapshot.manorLevel = state.manor.level;

        return snapshot;
    }

    /// <summary>Start normal exploration or pay for one replay of a valid record.</summary>
    /// <param name="revision">Expected realm version.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <param name="mainId">Chosen unlocked difficulty.</param>
    /// <param name="sweep">Use the retained settlement.</param>
    /// <param name="ticket">Allow exactly one ticket when the free allowance is gone.</param>
    /// <returns>Whether the new session committed.</returns>
    internal bool StartMystic(long revision, long now, int mainId, bool sweep, bool ticket)
    {
        return ChangeMystic(revision, now, next =>
        {
            var global = Excel.mysticRealmGlobalConfig[1];
            var realm = next.mysticRealm;
            var record = realm.record;
            if (realm.run != null || ticket != (realm.exploreTimes == 0)
                || sweep && (record == null || record.expires <= now)
                || !sweep && (mainId < 1 || mainId > realm.maxMainId))
                return false;

            if (ticket)
            {
                if (!SpendManor(next, global.TicketId, 1))
                    return false;
            }
            else
                realm.exploreTimes--;

            float growth = Excel.manorLevelConfig[next.manor.level].TalentLimit;
            var run = new MysticRun { sweep = sweep, ap = global.InitAp };
            realm.run = run;
            if (!sweep)
            {
                var scene = Excel.mysticRealmSceneConfig.Values.Single(s => s.MainId == mainId && s.Level == 1);
                GenerateMysticFloor(run, scene, growth);

                return true;
            }

            run.ap = record.ap;
            var random = new Random(Guid.NewGuid().GetHashCode());
            foreach (int source in record.rescues)
            {
                var cell = MysticTile((int)MysticNode.Worker, Excel.mysticRealmSceneConfig[source], random, growth);
                cell.status = MysticCellStatus.RescueBattle;
                run.cells.Add(cell);
            }

            run.items = MysticRealmSave.ReplayItems(record.items);
            next.ObserveDaily(ETaskConditionType.MysticRealmSweepTimes);
            foreach (var item in run.items)
                Add(next, item.Key, item.Value);

            return true;
        });
    }

    /// <summary>Apply one map action and reject late page callbacks.</summary>
    /// <param name="revision">Observed realm version.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <param name="action">Operation on the current session.</param>
    /// <param name="index">Tile or zero based choice.</param>
    /// <returns>Whether a new version committed.</returns>
    internal bool ActMystic(long revision, long now, MysticAction action, int index = 0)
    {
        return ChangeMystic(revision, now, next =>
        {
            var realm = next.mysticRealm;
            var run = realm.run;
            if (run == null || run.pending != null)
                return false;

            if (action == MysticAction.End && (run.sweep || run.settled))
            {
                realm.run = null;

                return true;
            }

            if (action == MysticAction.SaveRecord && run.settled && !run.sweep)
            {
                var global = Excel.mysticRealmGlobalConfig[1];

                realm.record = new MysticRecord
                {
                    expires = checked(now + global.SweepRecordValidTime * 1000L),
                    ap = run.rescueAp,
                    rescues = run.rescues,
                    items = MysticRealmSave.ReplayItems(run.items)
                };

                realm.run = null;

                return true;
            }

            if (run.settled)
                return false;

            if (action == MysticAction.Recruit)
                return RecruitMystic(next, index);

            if (run.sweep)
                return false;

            var cell = run.cells[run.curPos];
            switch (action)
            {
                case MysticAction.Move:
                    return MoveMystic(run, index);
                case MysticAction.Choice:
                    if (cell.status != MysticCellStatus.DecisionPending || index < 0 || index >= cell.outcomes.Length)
                        return false;

                    RevealMysticTile(run, cell.outcomes[index]);

                    return true;
                case MysticAction.NextLevel:
                    if (cell.status != MysticCellStatus.Explored || cell.nodeType != MysticNode.Exit || run.ap <= 0)
                        return false;

                    AdvanceMystic(next);

                    return true;
                case MysticAction.Settle:
                    SettleMystic(next);

                    return true;
                default:
                    return false;
            }
        });
    }

    /// <summary>New daily allowances leave active sessions and record deadlines intact.</summary>
    /// <param name="realm">Detached or candidate state.</param>
    /// <param name="now">Unix milliseconds.</param>
    private static void RefreshMysticDay(MysticRealmSave realm, long now)
    {
        int day = ManorDay(now);
        if (day <= realm.day)
            return;

        realm.day = day;
        realm.exploreTimes = Excel.mysticRealmGlobalConfig[1].DailyExploreLimit;
    }

    /// <summary>Commit only a command issued against the currently displayed revision.</summary>
    /// <param name="revision">Expected persistent revision.</param>
    /// <param name="now">Observed Unix milliseconds.</param>
    /// <param name="apply">Operation on a private candidate.</param>
    /// <returns>Whether the operation and all side effects committed.</returns>
    private bool ChangeMystic(long revision, long now, Func<HomeVillageSave, bool> apply)
    {
        if (!mysticUnlocked || state.mysticRealm.revision != revision || now < state.manor.now
            || ManorDay(now) < state.mysticRealm.day)
            return false;

        var next = Candidate(VillageWrite.Realm | VillageWrite.Manor | VillageWrite.Daily | VillageWrite.Trial);
        RefreshMysticDay(next.mysticRealm, now);
        if (!apply(next))
            return false;

        next.mysticRealm.revision = checked(revision + 1);
        Commit(next);

        return true;
    }

    /// <summary>Publish the temporary backpack once, retaining the overview until acknowledged.</summary>
    /// <param name="next">Uncommitted session.</param>
    private static void SettleMystic(HomeVillageSave next)
    {
        var run = next.mysticRealm.run;
        foreach (var item in run.items)
            Add(next, item.Key, item.Value);

        run.settled = true;
    }

    /// <summary>Record the actual completed difficulty and floor before replacing the map.</summary>
    /// <param name="next">Candidate after exit or exit battle success.</param>
    private static void AdvanceMystic(HomeVillageSave next)
    {
        var realm = next.mysticRealm;
        var run = realm.run;
        realm.completed.TryGetValue(run.mainId, out int highest);
        realm.completed[run.mainId] = Math.Max(highest, run.level);
        var scenes = Excel.mysticRealmSceneConfig.Values;
        var scene = scenes.SingleOrDefault(s => s.MainId == run.mainId && s.Level == run.level + 1)
            ?? scenes.SingleOrDefault(s => s.MainId == run.mainId + 1 && s.Level == 1);
        if (scene == null)
        {
            SettleMystic(next);

            return;
        }

        realm.maxMainId = Math.Max(realm.maxMainId, scene.MainId);
        GenerateMysticFloor(run, scene, Excel.manorLevelConfig[next.manor.level].TalentLimit);
    }

    /// <summary>Transfer a rescued worker without disturbing existing gathering assignments.</summary>
    /// <param name="next">Village candidate owning the worker roster.</param>
    /// <param name="index">Current map position or selected sweep row.</param>
    /// <returns>Whether the existing population can support this hire.</returns>
    private static bool RecruitMystic(HomeVillageSave next, int index)
    {
        var run = next.mysticRealm.run;
        if (index < 0 || index >= run.cells.Count || !run.sweep && index != run.curPos)
            return false;

        var cell = run.cells[index];
        if (cell.status != MysticCellStatus.Recruitable)
            return false;

        var land = next.manor;
        var roster = Excel.manorWorkerConfig;
        if (land.workers.Sum(w => roster[w.defId].PersonNum) + roster[cell.workerId].PersonNum > land.population)
            return false;

        var worker = new ManorWorkerState
        {
            id = ++land.serial,
            defId = cell.workerId,
            level = 1,
            talent = cell.talent
        };

        worker.power = ManorPower(worker);
        land.workers.Add(worker);
        land.revision++;
        cell.status = MysticCellStatus.Recruited;
        run.recruitIds.Add(worker.defId);

        return true;
    }
}

/// <summary>Actions available outside paid combat.</summary>
internal enum MysticAction
{

    /// <summary>Enter an adjacent tile.</summary>
    Move,

    /// <summary>Apply a pending decision.</summary>
    Choice,

    /// <summary>Cross the exit.</summary>
    NextLevel,

    /// <summary>Hire a rescued worker.</summary>
    Recruit,

    /// <summary>Credit the backpack.</summary>
    Settle,

    /// <summary>Keep this record for sweeping.</summary>
    SaveRecord,

    /// <summary>Release the current run.</summary>
    End
}
