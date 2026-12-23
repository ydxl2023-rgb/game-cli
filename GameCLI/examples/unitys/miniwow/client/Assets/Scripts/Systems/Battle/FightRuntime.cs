using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Signals the end of the local report presentation.</summary>
public sealed class FightClosed : IEvent
{
    /// <summary>Runtime that requested closure.</summary>
    public FightRuntime owner { get; set; }

    /// <summary>Accepted result navigation, defaulting to the existing town return.</summary>
    public BattleResultDestination destination { get; set; }
}

/// <summary>Reports an actual ready assembly owned by the current runtime.</summary>
public sealed class BattleAssemblyReady : IEvent
{
    /// <summary>Runtime whose original world formation reached readiness.</summary>
    public FightRuntime owner
    { get; set; }
}

/// <summary>Owns the battle screen and playback cursor until the player returns to town.</summary>
public sealed class FightRuntime : GameRuntime
{
    /// <summary>Minimum real time between town-return sweeps across separate battles.</summary>
    private const double townSweepInterval = 300d;

    /// <summary>Earliest eligible return in this play session.</summary>
    private static double nextTownSweep = townSweepInterval;

    /// <summary>Loaded battle report widget.</summary>
    private UIFight screen;

    /// <summary>Settled battle data for presentation.</summary>
    private FightReport report;

    /// <summary>Detached completion notice used only to authenticate this runtime's synchronous notification.</summary>
    private FightReport completionNotice;

    /// <summary>Scene containing the instantiated rooms.</summary>
    private Scene battlefield;

    /// <summary>Pending scene unload during shutdown.</summary>
    private AsyncOperation unloading;

    /// <summary>Rooms in configured lane order.</summary>
    private BattleLaneView[] lanes;

    /// <summary>Playback multiplier selected by the player.</summary>
    private int speed = 1;

    /// <summary>All three lanes have finished playback.</summary>
    private bool finished;

    /// <summary>Assembling for this battle presentation.</summary>
    private bool assembling;

    /// <summary>Returning for this battle presentation.</summary>
    private bool returning;

    /// <summary>Source result destination retained through the original return transition.</summary>
    private BattleResultDestination resultDestination;

    /// <summary>Return time for this battle presentation.</summary>
    private float returnTime;

    /// <summary>Borrowed Home presentation context received during the synchronous gathering handoff.</summary>
    private BattleGatheringSceneAvailable gatheringScene;

    /// <summary>Local match response's editable party action budget.</summary>
    private BattleDeploymentEntity deployment;

    /// <summary>Whether this configured delivery stops at gathering before combat is implemented.</summary>
    private bool assemblyOnly;

    /// <summary>Whether this exact runtime has reported its actual original gathering readiness.</summary>
    private bool gathered;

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
            if (!assembling)
            {
                assembling = true;
                XPluginUtility.FireEvent(new BattleGatheringStarted());
                if (gatheringScene == null)
                {
                    Debug.LogError("Battle deployment requires the active Home entry context.");
                    XPluginUtility.FireEvent(new FightClosed { owner = this });

                    return;
                }
                screen.Assemble(report, Cancel, OnGatheringReady, gatheringScene);
                // Retain the stage list until the gathering presentation owns the frame.
                System.Type[] widgets = { typeof(UIBattleEntry), typeof(UIBattleDeployment) };
                UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
                if (assemblyOnly)
                    screen.Passage().LimitToAssembly();
            }
            if (!screen.Passage().TickGather(deltaTime))
                return;
            if (assemblyOnly || !GetCurrentState().state.Equals(RuntimeState.Load))
                return;
            OpenRooms();
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            XPluginUtility.FireEvent(new FightClosed { owner = this });

            return;
        }

        SetState(RuntimeState.Ready);

    }

    /// <summary>Advances the recorded actions at playback speed.</summary>
    /// <param name="deltaTime">Elapsed frame time.</param>
    protected override void OnReadyUpdate(float deltaTime)
    {
        foreach (var lane in lanes)
            lane.Tick(deltaTime, speed);

        if (returning)
        {
            // Let the black cover render first and skip the sweep if the loading art is already due.
            if (resultDestination == BattleResultDestination.ReturnTown && returnTime > 0f
                && returnTime + deltaTime < 0.3f && Time.realtimeSinceStartupAsDouble >= nextTownSweep)
            {
                nextTownSweep = Time.realtimeSinceStartupAsDouble + townSweepInterval;
                Resources.UnloadUnusedAssets();
            }

            returnTime += deltaTime;
            screen.Passage().TickReturn(deltaTime);
            if (returnTime >= 1.25f)
                Cancel();

            return;
        }
        if (finished)
        {
            screen.Passage().TickOutcome(deltaTime);

            return;
        }

        bool allFinished = true;
        for (int i = 0; i < lanes.Length; i++)
        {
            var lane = lanes[i];
            bool ended = lane.IsFinished();
            allFinished &= ended;
            screen.Passage().UpdateRoom(i, lane, deltaTime);
        }
        if (allFinished)
        {
            finished = true;
            completionNotice = report.Capture();
            XPluginUtility.FireEvent(new FightFinished { report = completionNotice });
        }
    }

    /// <summary>Closes the report and releases its state.</summary>
    protected override void OnUnloadEnter()
    {
        if (lanes != null)
            foreach (var lane in lanes)
                if (lane)
                    lane.Close();
        if (screen)
            screen.Passage().Close();

        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleBuffDetails),
            typeof(UIFight)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        screen = null;
        report = null;
        completionNotice = null;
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

    /// <summary>Attaches the proposed report before the first loading tick.</summary>
    /// <param name="battle">Calculated attempt.</param>
    public void Prepare(FightReport battle)
    {
        PreparePlayback(battle, battle.inputs?.Capture());
    }

    /// <summary>Receives the current Home scene's camera and detached gathering points.</summary>
    /// <param name="scene">Current camp presentation context.</param>
    public void BindGatheringScene(BattleGatheringSceneAvailable scene)
    {
        gatheringScene = scene;
    }

    /// <summary>Provides a detached assembly only after this runtime has reached its original ready callback.</summary>
    /// <returns>The actual gathered party, or null before readiness.</returns>
    public FightReport CaptureGatheredReport()
    {
        return gathered ? report.Capture() : null;
    }

    /// <summary>Retains the aggregate's accepted tax snapshot after the actual assembly commit.</summary>
    /// <param name="accepted">Same-attempt formation returned by the aggregate commit.</param>
    public void ApplyAssembly(FightReport accepted)
    {
        if (!gathered || accepted.attemptId != report.attemptId || accepted.eventId != report.eventId)
            throw new System.InvalidOperationException("Assembly does not belong to the current runtime.");

        report.taxRate = accepted.taxRate;
    }

    /// <summary>Accepts an exchange only while the current deployment still owns the controls.</summary>
    /// <param name="modelId">Participant selected in the source-style detail popup.</param>
    /// <returns>Whether the frozen formation and displayed party were changed.</returns>
    public bool SwapDeployment(int modelId)
    {
        if (IsReady() || !screen || !assembling || !screen.Passage().CanEditDeployment())
            return false;

        var next = deployment.Swap(modelId);
        if (next == null)
            return false;

        try
        {
            screen.Passage().ChangeDeployment(report, next, deployment.remainingActions);
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            XPluginUtility.FireEvent(new FightClosed { owner = this });

            return false;
        }
        report = next;

        return true;
    }

    /// <summary>Changes playback speed or dismisses the finished report.</summary>
    public void Continue()
    {
        if (!IsReady())
            return;

        if (finished)
        {
            if (!returning)
            {
                returning = true;
                screen.Passage().ReturnToTown();
            }

            return;
        }

        speed = speed == 1 ? 2 : 1;
        foreach (var lane in lanes)
            lane.SetPlaybackSpeed(speed);
        screen.ShowSpeed(speed);
    }

    /// <summary>Accepts result navigation only once the current report has completed playback.</summary>
    /// <param name="destination">Original town or boss-list destination.</param>
    public void NavigateResult(BattleResultDestination destination)
    {
        if (!IsReady() || !finished || returning
            || destination != BattleResultDestination.ReturnTown && destination != BattleResultDestination.BossList)
            return;

        resultDestination = destination;
        Continue();
    }

    /// <summary>Checks the source and completion of a proposed commit.</summary>
    /// <param name="candidate">Report proposed for settlement.</param>
    /// <returns>Whether the current runtime has completed this report.</returns>
    public bool HasFinished(FightReport candidate)
    {
        return finished && completionNotice != null && ReferenceEquals(completionNotice, candidate);
    }

    /// <summary>Provides authoritative completed data without trusting mutable notification payloads.</summary>
    /// <param name="candidate">Notice delivered by this runtime's completion event.</param>
    /// <returns>A detached completed report, or null when the notice does not belong to this runtime.</returns>
    public FightReport CaptureFinishedReport(FightReport candidate)
    {
        return HasFinished(candidate) ? report.Capture() : null;
    }

    /// <summary>Displays the accepted settlement after its owning entity has committed it.</summary>
    /// <param name="settled">Detached report returned from the settlement transaction.</param>
    public void PresentSettlement(FightReport settled)
    {
        if (!finished || settled.attemptId != report.attemptId)
            throw new System.InvalidOperationException("Settlement does not belong to the completed battle.");

        report.rewardCount = settled.rewardCount;
        report.grantedRewards = settled.grantedRewards?.Select(reward => new FightReward {
            itemId = reward.itemId,
            amount = reward.amount
        }).ToList();
        report.settlement = VillageCopy.Copy(settled.settlement);
        screen.ShowResult(settled.Capture());
    }

    /// <summary>Transfer the freshly resolved rules before any other consumer sees the attempt.</summary>
    /// <param name="battle">Unpublished result owned solely by the gathering request.</param>
    internal void PrepareLocal(FightReport battle)
    {
        var inputs = battle.inputs;
        battle.inputs = null;
        PreparePlayback(battle, inputs);
    }

    /// <summary>Skip early returns and reset the cooldown even when domain reload is disabled.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTownSweep()
    {
        nextTownSweep = Time.realtimeSinceStartupAsDouble + townSweepInterval;
    }

    /// <summary>Bind the detached playback and the private rules for deployment changes.</summary>
    /// <param name="battle">Original report including legacy choreography if applicable.</param>
    /// <param name="inputs">Rules owned by this runtime, absent on persisted replays.</param>
    private void PreparePlayback(FightReport battle, FightRuleSnapshot inputs)
    {
        report = battle.CapturePlayback();
        report.inputs = inputs;
        deployment = new BattleDeploymentEntity(report);
        var definition = Config.Excel.battleEntryConfig[report.stageId];
        assemblyOnly = report.formation.All(lane => lane.encounters.Count == 0);
    }

    /// <summary>Notifies the town camera after the active deployment reaches its ready state.</summary>
    private void OnGatheringReady()
    {
        gathered = true;
        XPluginUtility.FireEvent(new BattleGatheringReady());
        XPluginUtility.FireEvent(new BattleAssemblyReady { owner = this });
    }

    /// <summary>Creates one room per configured lane and attaches its camera to the HUD.</summary>
    private void OpenRooms()
    {
        var room = screen.GetRoom(report);
        battlefield = SceneManager.CreateScene("GroupBattle_" + report.attemptId);
        lanes = new BattleLaneView[report.formation.Count];
        var ordered = report.formation.OrderBy(path => path.displayOrder).ToArray();
        for (int i = 0; i < lanes.Length; i++)
        {
            var path = ordered[i];
            var members = path.GetMembers();
            var models = members.Select(member => screen.FindModel(member.modelId)).ToArray();
            var lane = Instantiate(room, new Vector3(1000 + i * 120, 1000, 0), Quaternion.identity);
            SceneManager.MoveGameObjectToScene(lane.gameObject, battlefield);
            lanes[i] = lane;
            screen.ShowLane(report.stageId, i, i + 1, members.Sum(member => member.power), lane.Open(models, path, i));
            screen.AttachIndicators(i, lane);
        }
        screen.Begin();
        screen.ShowSpeed(speed);
    }

    /// <summary>Closes the active deployment.</summary>
    private void Cancel()
    {
        XPluginUtility.FireEvent(new FightClosed { owner = this, destination = resultDestination });
    }

    /// <summary>Receives the report widget or exits on load failure.</summary>
    /// <param name="widget">Loaded fight screen.</param>
    private void OnOpened(UIFight widget)
    {
        if (!ReferenceEquals(this, RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()))
            return;
        if (!widget)
        {
            XPluginUtility.FireEvent(new FightClosed { owner = this });

            return;
        }

        screen = widget;
    }
}

/// <summary>Publishes a calculated result once its presentation has loaded.</summary>
public sealed class FightFinished : IEvent
{
    /// <summary>Settled battle data for presentation.</summary>
    public FightReport report { get; set; }
}
