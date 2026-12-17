using System;
using Oathx.Entity;
using Oathx.Widget;
using Excel = Config.Excel;

/// <summary>Coordinate the original exploration pages while the village owns every durable change.</summary>
public sealed partial class ManorSystem
{
    /// <summary>Show sweep items only on the initial worker page dismissal.</summary>
    private bool showSweepItems;

    /// <summary>Remember whether the worker page was closed temporarily.</summary>
    private bool leaveSweep;

    /// <summary>Payment selection from the worker quote until deployment is confirmed.</summary>
    private bool payBadge;

    /// <summary>Encounter selected on the sweep list or map.</summary>
    private int selectedCell;

    /// <summary>First visit awaiting the map movement callback.</summary>
    private MysticNode arrivalType;

    /// <summary>Route an action from the currently visible realm screen.</summary>
    /// <param name="request">Original control and observed realm revision.</param>
    private void OnMysticRealm(ReqManorExplore request)
    {
        var ui = UISystem.GetSingleton();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!IsActive() || !home || !home.IsInitialized() || !home.village.mysticUnlocked
            || !ui.TryGetWidget<UIManor>(out var manor))
            return;

        var village = home.village;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var state = village.ReadMysticRealm(now);
        if (request.page == MysticPage.Manor)
        {
            ui.OpenWidget<UIManorDungeonStart>(widget =>
            {
                if (widget)
                    widget.Invalidate(village.ReadMysticRealm(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            });

            return;
        }

        if (request.revision != state.revision)
            return;

        var run = state.run;
        int index = request.index;
        switch (request.page, request.control)
        {
            case (MysticPage.Start, MysticControl.CloseBtn):
            case (MysticPage.Exit, MysticControl.CancelBtn):
                CloseExploration();
                return;
            case (MysticPage.Start, MysticControl.TipsBtn):
                Overlay(state, MysticPage.Info);
                return;
            case (MysticPage.Start, MysticControl.WorkerTipsBtn):
                Overlay(state, MysticPage.WorkerPreview);
                return;
            case (MysticPage.Start, MysticControl.SweepBtn):
                Overlay(state, state.record == null ? MysticPage.SweepEmptyRecord : MysticPage.Sweep);
                return;
            case (MysticPage.Start, MysticControl.EnterBtn):
                ui.OpenWidget<UIManorDungeonSelectStage>(widget =>
                {
                    if (widget)
                        widget.Invalidate(state);
                });

                return;
            case (MysticPage.Start, MysticControl.BackBtn):
                showSweepItems = false;
                if (run != null)
                    ContinueExploration(state);
                return;
            case (MysticPage.SelectStage, MysticControl.CloseBtn):
                CloseSelection();
                return;
            case (MysticPage.SelectStage, MysticControl.EnterBtn):
            case (MysticPage.Sweep, MysticControl.SweepBtn):
                if (request.page == MysticPage.Sweep)
                {
                    if (state.exploreTimes <= 0 && state.tickets < 1)
                    {
                        RejectMystic(Excel.TEXT_MYSTIC_NO_TICKET);

                        return;
                    }

                    if (state.record == null || state.record.expires <= now)
                    {
                        RejectMystic(Excel.TEXT_MYSTIC_NO_RECORD);

                        return;
                    }
                }

                if (village.StartMystic(state.revision, now, index,
                    request.page == MysticPage.Sweep, state.exploreTimes == 0))
                {
                    NotifyManor(village);
                    showSweepItems = request.page == MysticPage.Sweep;
                    ContinueExploration(village.ReadMysticRealm(now));
                }
                else
                    RejectMystic();
                return;
            case (MysticPage.Main, MysticControl.TipsBtn):
                Overlay(state, MysticPage.GameplayTips);
                return;
            case (MysticPage.Main, MysticControl.CheckResBtn):
                Overlay(state, MysticPage.Backpack);
                return;
            case (MysticPage.Main, MysticControl.CloseBtn):
                Overlay(state, MysticPage.Exit);
                return;
            case (MysticPage.Main, MysticControl.Grids):
                if (run.ap < Excel.mysticRealmGlobalConfig[1].CostAp)
                {
                    Overlay(state, MysticPage.Exhausted);

                    return;
                }

                if (village.ActMystic(state.revision, now, MysticAction.Move, index))
                {
                    arrivalType = run.cells[index].status == MysticCellStatus.Unexplored
                        ? run.cells[index].nodeType : MysticNode.Empty;
                    if (ui.TryGetWidget<UIManorDungeonMain>(out var map))
                        map.Invalidate(village.ReadMysticRealm(now));
                }
                return;
            case (MysticPage.Main, MysticControl.Arrived):
                if (run != null && run.curPos == index)
                {
                    var kind = arrivalType;
                    arrivalType = MysticNode.Empty;
                    Arrive(village, state, kind);
                }
                return;
            case (MysticPage.Decision, MysticControl.ChoiceBtn):
                if (village.ActMystic(state.revision, now, MysticAction.Choice, index))
                {
                    state = village.ReadMysticRealm(now);
                    RefreshMap(state);
                    Arrive(village, state, MysticNode.Random);
                }
                return;
            case (MysticPage.TriggerEvent, MysticControl.ContinueBtn):
                DismissOverlay();
                Arrive(village, state, run.cells[run.curPos].nodeType);
                return;
            case (MysticPage.WorkerEvent, MysticControl.SaveBtn):
            case (MysticPage.NextLevel, MysticControl.FightBtn):
                payBadge = request.page == MysticPage.WorkerEvent && index == 1;
                if (!run.sweep)
                    selectedCell = run.curPos;
                var encounter = run.cells[selectedCell];
                int cost = encounter.status == MysticCellStatus.RescueBattle
                    ? Excel.mysticRealmWorkerConfig[encounter.workerId].Ap : encounter.nodeValue;
                if (payBadge ? state.badges < cost || run.sweep && run.badgeUsed : run.ap < cost)
                {
                    RejectMystic(payBadge ? Excel.TEXT_MYSTIC_NO_BADGE : Excel.TEXT_MYSTIC_AP);

                    return;
                }

                village.PrepareMysticHeroes(state);
                Overlay(state, MysticPage.Deploy, selectedCell);
                return;
            case (MysticPage.Deploy, MysticControl.BattleBtn):
                if (village.BeginMysticBattle(state.revision, now, selectedCell, payBadge, request.teams))
                {
                    NotifyManor(village);
                    Overlay(village.ReadMysticRealm(now), MysticPage.Battle);
                }
                else
                    RejectMystic();
                return;
            case (MysticPage.Battle, MysticControl.SpeedBtn):
                if (village.ToggleMysticSpeed(state.revision, now)
                    && ui.TryGetWidget<UIManorDungeonDialogs>(out var battle))
                    battle.ChangeMysticSpeed(village.ReadMysticRealm(now));
                return;
            case (MysticPage.Battle, MysticControl.JumpBtn):
            case (MysticPage.Battle, MysticControl.Finished):
                Overlay(state, MysticPage.BattleEnd);
                return;
            case (MysticPage.BattleEnd, MysticControl.DetailBtn):
                Overlay(state, MysticPage.Detail, index);
                return;
            case (MysticPage.Detail, MysticControl.CloseBtn):
                Overlay(state, MysticPage.BattleEnd);
                return;
            case (MysticPage.BattleEnd, MysticControl.Bg):
                if (run?.pending != null && village.FinishMysticBattle(state.revision, now, run.pending.attemptId))
                {
                    NotifyManor(village);
                    var updated = village.ReadMysticRealm(now);
                    RefreshMap(updated);
                    if (updated.run.settled)
                        Overlay(updated, MysticPage.Overview);
                    else if (updated.run.sweep)
                        ReturnToRun(updated);
                    else if (!run.pending.won)
                    {
                        var retry = updated.run.cells[run.battleIndex].status == MysticCellStatus.EndBattle
                            ? MysticPage.NextLevel : MysticPage.WorkerEvent;
                        Overlay(updated, retry, run.battleIndex);
                    }
                    else if (run.cells[run.battleIndex].status == MysticCellStatus.RescueBattle)
                        Overlay(updated, MysticPage.Recruit, run.battleIndex);
                    else
                        ReturnToRun(updated);
                }
                return;
            case (MysticPage.SweepWorker, MysticControl.RecruitBtn):
            case (MysticPage.SweepWorker, MysticControl.FreeBtn):
                selectedCell = index;
                Overlay(state, request.control == MysticControl.FreeBtn
                    ? MysticPage.WorkerEvent : MysticPage.Recruit, index);
                return;
            case (MysticPage.Fire, MysticControl.FireBtn):
                if (village.DismissMysticWorker(request, now))
                {
                    NotifyManor(village);
                    state = village.ReadMysticRealm(now);
                    state.manor = village.ReadManor(now);
                    manor.Invalidate(state.manor);
                    Overlay(state, MysticPage.FireList, index);
                }
                else
                    RejectMystic();
                return;
            case (MysticPage.Fire, MysticControl.DeployBtn):
            case (MysticPage.Recruit, MysticControl.RecruitBtn):
                if (village.ActMystic(state.revision, now, MysticAction.Recruit, index))
                {
                    NotifyManor(village);
                    manor.Invalidate(village.ReadManor(now));
                    ReturnToRun(village.ReadMysticRealm(now));
                }
                else
                {
                    state.manor = village.ReadManor(now);
                    Overlay(state, MysticPage.Fire, index);
                }
                return;
            case (MysticPage.Exit, MysticControl.ConfirmBtn):
            case (MysticPage.Exhausted, MysticControl.ConfirmBtn):
                if (village.ActMystic(state.revision, now, MysticAction.Settle))
                {
                    NotifyManor(village);
                    Overlay(village.ReadMysticRealm(now), MysticPage.Overview);
                }
                return;
            case (MysticPage.Overview, MysticControl.RecordBtn):
            case (MysticPage.RecordInfo, MysticControl.CloseBtn):
                Overlay(state, MysticPage.SweepRecord);
                return;
            case (MysticPage.SweepRecord, MysticControl.TipsBtn):
                Overlay(state, MysticPage.RecordInfo);
                return;
            case (MysticPage.SweepRecord, MysticControl.CancelBtn):
                Overlay(state, MysticPage.Overview);
                return;
            case (MysticPage.SweepWorker, MysticControl.ExitBtn):
            case (MysticPage.SweepWorker, MysticControl.EndBtn):
            case (MysticPage.SweepResult, MysticControl.CloseBtn):
            case (MysticPage.Overview, MysticControl.EndBtn):
            case (MysticPage.SweepRecord, MysticControl.CoverBtn):
                if (request.page == MysticPage.SweepWorker)
                {
                    leaveSweep = request.control == MysticControl.ExitBtn;
                    if (showSweepItems)
                    {
                        showSweepItems = false;
                        Overlay(state, MysticPage.SweepResult);

                        return;
                    }
                }

                if (run.sweep && leaveSweep)
                {
                    CloseExploration();

                    return;
                }

                var action = request.page == MysticPage.SweepRecord ? MysticAction.SaveRecord : MysticAction.End;
                if (village.ActMystic(state.revision, now, action))
                {
                    CloseExploration();
                    manor.Invalidate(village.ReadManor(now));
                }
                return;
            case (MysticPage.Start, MysticControl.BlockBtn):
                RejectMystic();
                return;
            default:
                ReturnToRun(state);
                return;
        }
    }

    /// <summary>Show the current interaction after arrival or recovery.</summary>
    /// <param name="village">Owner of the accepted map.</param>
    /// <param name="state">Committed map.</param>
    /// <param name="kind">Newly visited type or negative on resume.</param>
    private void Arrive(HomeVillageEntity village, MysticRealmSave state, MysticNode kind)
    {
        var run = state.run;
        var cell = run.cells[run.curPos];
        if (kind == MysticNode.Random && cell.nodeType != MysticNode.Worker && cell.nodeType != MysticNode.Decision)
        {
            Overlay(state, MysticPage.TriggerEvent);

            return;
        }

        if ((kind == MysticNode.Treasure || kind == MysticNode.Trap
            || kind == MysticNode.Spring) && UISystem.GetSingleton().TryGetWidget<UIManorDungeonMain>(out var map))
        {
            int icon = kind == MysticNode.Treasure ? cell.itemId : Excel.mysticRealmGlobalConfig[1].ApItemId;
            map.ShowReward(icon, kind == MysticNode.Trap ? -cell.nodeValue : cell.nodeValue, kind);
        }

        if (cell.nodeType == MysticNode.Exit && run.ap <= 0)
            Overlay(state, MysticPage.Exhausted);
        else if (cell.status == MysticCellStatus.DecisionPending)
            Overlay(state, MysticPage.Decision);
        else if (cell.status == MysticCellStatus.RescueBattle)
            Overlay(state, MysticPage.WorkerEvent);
        else if (cell.status == MysticCellStatus.Recruitable)
            Overlay(state, MysticPage.Recruit);
        else if (cell.status == MysticCellStatus.EndBattle)
            Overlay(state, MysticPage.NextLevel);
        else if (cell.nodeType == MysticNode.Exit)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (village.ActMystic(state.revision, now, MysticAction.NextLevel))
            {
                NotifyManor(village);
                var updated = village.ReadMysticRealm(now);
                if (updated.run.settled)
                    Overlay(updated, MysticPage.Overview);
                else
                    RefreshMap(updated);
            }
        }
    }

    /// <summary>Recover the pending report, overview, worker list or current map.</summary>
    /// <param name="state">Authoritative session snapshot.</param>
    private void ContinueExploration(MysticRealmSave state)
    {
        if (!IsActive())
            return;

        CloseExploration();
        if (state.run.sweep)
        {
            Overlay(state, state.run.pending == null ? MysticPage.SweepWorker : MysticPage.Battle);

            return;
        }

        UISystem.GetSingleton().OpenWidget<UIManorDungeonMain>(widget =>
        {
            if (widget)
            {
                widget.Invalidate(state);
                if (state.run.pending != null)
                    Overlay(state, MysticPage.Battle);
                else if (state.run.settled)
                    Overlay(state, MysticPage.Overview);
                else
                {
                    var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                    if (home && home.IsInitialized())
                        Arrive(home.village, state, MysticNode.Empty);
                }
            }
        });
    }

    /// <summary>Refresh an already mounted map after a local operation.</summary>
    /// <param name="state">Current profile projection.</param>
    private static void RefreshMap(MysticRealmSave state)
    {
        if (!state.run.sweep && UISystem.GetSingleton().TryGetWidget<UIManorDungeonMain>(out var map))
            map.Invalidate(state);
    }

    /// <summary>Return from a worker or encounter to the correct mode.</summary>
    /// <param name="state">Current profile projection.</param>
    private void ReturnToRun(MysticRealmSave state)
    {
        if (state.run == null)
            DismissOverlay();
        else if (state.run.sweep)
            Overlay(state, MysticPage.SweepWorker);
        else
        {
            DismissOverlay();
            RefreshMap(state);
        }
    }

    /// <summary>Open or reuse the modal host.</summary>
    /// <param name="state">Detached view data.</param>
    /// <param name="page">Source component.</param>
    /// <param name="index">Optional selected worker or team.</param>
    private void Overlay(MysticRealmSave state, MysticPage page, int index = -1)
    {
        if (!IsActive())
            return;

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIManorDungeonDialogs>(out var current))
        {
            current.Invalidate(state, page, index);

            return;
        }

        ui.OpenWidget<UIManorDungeonDialogs>(widget =>
        {
            if (widget)
                widget.Invalidate(state, page, index);
        });
    }

    /// <summary>Give feedback without altering any committed value.</summary>
    /// <param name="message">Reason for rejecting this particular request.</param>
    private static void RejectMystic(int message = Excel.TEXT_MYSTIC_REJECT)
    {
        var ui = UISystem.GetSingleton();
        string text = CommonText.Get(message);
        if (ui.TryGetWidget<UIManorDungeonDialogs>(out var dialogs))
            dialogs.ShowTip(text);
        else if (ui.TryGetWidget<UIManorDungeonSelectStage>(out var select))
            select.ShowTip(text);
        else if (ui.TryGetWidget<UIManorDungeonStart>(out var start))
            start.ShowTip(CommonText.Get(Excel.TEXT_MYSTIC_BLOCKED));
    }

    /// <summary>Release the modal page and pending load.</summary>
    private static void DismissOverlay()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIManorDungeonDialogs)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Return from difficulty selection to the entry page.</summary>
    private static void CloseSelection()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIManorDungeonSelectStage)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Release all realm pages without closing the underlying manor.</summary>
    private static void CloseExploration()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIManorDungeonDialogs),
            typeof(UIManorDungeonSelectStage),
            typeof(UIManorDungeonStart),
            typeof(UIManorDungeonMain)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
