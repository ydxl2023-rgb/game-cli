using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Oathx.Core;
using Oathx.Widget;

/// <summary>Signals the end of the local report presentation.</summary>
public sealed class FightClosed : IEvent { }

/// <summary>Owns the battle screen and playback cursor until the player returns to town.</summary>
public sealed class FightRuntime : GameRuntime
{
    /// <summary>Loaded battle report widget.</summary>
    private UIFight screen;

    /// <summary>Settled battle data for presentation.</summary>
    private FightReport report;

    /// <summary>Scene containing the instantiated rooms.</summary>
    private Scene battlefield;

    /// <summary>Pending scene unload during shutdown.</summary>
    private AsyncOperation unloading;

    /// <summary>Rooms in configured lane order.</summary>
    private BattleLaneView[] lanes;

    /// <summary>Playback multiplier selected by the player.</summary>
    private int speed = 1;

    /// <summary>Unscaled-by-playback hold after the final lane action.</summary>
    private float settleDelay;

    /// <summary>All three lanes have finished playback.</summary>
    private bool finished;

    /// <summary>Attaches the proposed report before the first loading tick.</summary>
    /// <param name="battle">Calculated attempt.</param>
    public void Prepare(FightReport battle)
    {
        report = battle;
    }

    /// <summary>Changes playback speed or dismisses the finished report.</summary>
    public void Continue()
    {
        if (!IsReady())
            return;

        if (finished)
        {
            XPluginUtility.FireEvent(new FightClosed());

            return;
        }

        speed = speed == 1 ? 2 : 1;
        screen.ShowSpeed(speed);
    }

    /// <summary>Loads a fresh battle screen for this runtime.</summary>
    protected override void OnLoadEnter()
    {
        UISystem.GetSingleton().OpenWidget<UIFight>(OnOpened);
    }

    /// <summary>Accepts the fight when both inputs are ready.</summary>
    /// <param name="deltaTime">Elapsed frame time.</param>
    protected override void OnLoadUpdate(float deltaTime)
    {
        if (!screen || report == null)
            return;

        try
        {
            OpenRooms();
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            XPluginUtility.FireEvent(new FightClosed());

            return;
        }

        SetState(RuntimeState.Ready);
        XPluginUtility.FireEvent(new FightStarted { report = report });
    }

    /// <summary>Advances the recorded actions at playback speed.</summary>
    /// <param name="deltaTime">Elapsed frame time.</param>
    protected override void OnReadyUpdate(float deltaTime)
    {
        if (finished)
            return;

        bool allFinished = true;
        for (int i = 0; i < lanes.Length; i++)
        {
            var lane = lanes[i];
            lane.Tick(deltaTime * speed);
            bool ended = lane.IsFinished();
            allFinished &= ended;
            screen.UpdateLane(i, lane.Progress(), ended, lane.Survived());
        }
        if (allFinished)
            settleDelay += deltaTime;
        if (settleDelay >= 1.5f)
        {
            finished = true;
            screen.ShowResult(report);
        }
    }

    /// <summary>Closes the report and releases its state.</summary>
    protected override void OnUnloadEnter()
    {
        UISystem.GetSingleton().CloseWidget(new[] { typeof(UIFight) }, immediate: true);
        screen = null;
        report = null;
        lanes = null;
        if (battlefield.IsValid() && battlefield.isLoaded)
            unloading = SceneManager.UnloadSceneAsync(battlefield);
        else
            SetState(RuntimeState.Stopped);
    }

    /// <summary>Completes shutdown after Unity releases all scene objects.</summary>
    /// <param name="deltaTime">Elapsed frame time.</param>
    protected override void OnUnloadUpdate(float deltaTime)
    {
        if (unloading == null || unloading.isDone)
            SetState(RuntimeState.Stopped);
    }

    /// <summary>Creates one room per configured lane and attaches its camera to the HUD.</summary>
    private void OpenRooms()
    {
        screen.GetRoomAssets(out var room, out var heroes);
        var definitions = Config.Excel.fightLaneConfig.Values.Where(row => row.StageID == report.stageId)
            .OrderBy(row => row.Lane).ToArray();
        if (definitions.Length == 0 || definitions.Length != report.lanes || heroes.Length != definitions.Length)
            throw new System.InvalidOperationException("Battle report and room configuration disagree on lane count.");

        battlefield = SceneManager.CreateScene("GroupBattle_" + report.attemptId);
        lanes = new BattleLaneView[definitions.Length];
        for (int i = 0; i < lanes.Length; i++)
        {
            var definition = definitions[i];
            var actions = report.actions.Where(action => action.laneId == definition.ID).ToArray();
            var lane = Instantiate(room, new Vector3(1000 + i * 120, 1000, 0), Quaternion.identity);
            SceneManager.MoveGameObjectToScene(lane.gameObject, battlefield);
            lanes[i] = lane;
            screen.ShowLane(i, definition.Lane, lane.Open(heroes[i], actions, i));
        }
        screen.Begin();
        screen.ShowSpeed(speed);
    }

    /// <summary>Receives the report widget or exits on load failure.</summary>
    /// <param name="widget">Loaded fight screen.</param>
    private void OnOpened(UIFight widget)
    {
        if (!widget)
        {
            XPluginUtility.FireEvent(new FightClosed());

            return;
        }

        screen = widget;
    }
}

/// <summary>Publishes a calculated result once its presentation has loaded.</summary>
public sealed class FightStarted : IEvent
{
    /// <summary>Settled battle data for presentation.</summary>
    public FightReport report { get; set; }
}
