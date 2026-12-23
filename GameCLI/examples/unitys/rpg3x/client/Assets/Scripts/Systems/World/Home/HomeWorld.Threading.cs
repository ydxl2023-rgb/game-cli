using System;
using Oathx.Battle;
using Oathx.Widget;
using Oathx.Battle.Maths;

/// <summary>Host integration at fixed step boundaries.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Only captured for deferred inputs. Access mutable state through completed batches.</summary>
    private HomeVirtualWorld inputWorld;

    /// <summary>Last movement request identity for asynchronous rejection.</summary>
    private int moveRequest;

    /// <summary>Ground plane of the last delivered player sample.</summary>
    private float sampleHeight;

    /// <summary>Last hour captured for local persistence.</summary>
    private long checkpointHour = -1;

    /// <summary>Snapshot ready for RPC without waiting for a later step.</summary>
    public HomeWorldCheckpoint checkpoint { get; private set; }

    /// <summary>Last miner sample available while the next step runs.</summary>
    private HomeWorker.Sample minerSample;

    /// <summary>Completed lumber route sample for the presentation thread.</summary>
    private HomeWorker.Sample lumberSample;

    /// <summary>Cached command without Unity references.</summary>
    private Action stopInput;

    /// <summary>Reject only the facility route that is still active.</summary>
    /// <param name="request">Movement command identity.</param>
    private void RejectMove(int request)
    {
        if (request != moveRequest)
            return;

        CancelTaskRoute();
        leavingPickup = false;
        pendingFacility = 0;
        pendingPlot = 0;
        ShowTaskFeedback("暂时无法到达该位置");
    }

    /// <summary>Capture only committed hour or event transitions before submitting more steps.</summary>
    private void CaptureCheckpoint()
    {
        var world = logic;
        long hour = world.clock.time.totalMinutes / 60;
        if (hour == checkpointHour && presentedRevision == world.eventRevision)
            return;

        checkpointHour = hour;
        presentedRevision = world.eventRevision;
        checkpoint = world.CaptureWorld();
    }

    /// <summary>Pass a value copy of the current steering input to the simulation.</summary>
    /// <param name="direction">World-space direction sampled on the main thread.</param>
    private void QueueDirection(F64Vector3D direction)
    {
        var world = inputWorld;
        battleThread.SendInput(() => world.SetMoveDirection(direction));
    }

    /// <summary>Refresh presentation snapshots after all frame commands have been delivered.</summary>
    /// <param name="steps">Number of fixed steps completed in this batch.</param>
    private void OnSimulationCompleted(int steps)
    {
        var world = logic;
        sampleHeight = world.position.Y.Float;
        minerSample = world.miner.Capture();
        lumberSample = world.lumberjack.Capture();
        sampleTime = Math.Max(0, sampleTime - steps * setting.deltaTime.Double);
        if (guideRequested)
            world.CopyMovePath(pathPoints);
        else
            pathPoints.Clear();

        if (isClosing || isClosed)
            return;

        if (loadedWeapon != null)
            OnWeaponFrame();

        RefreshCombatWeapon();

        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            int enemyId = 0;
            var target = departure == null ? null : world.GetOpponent(presentation.recentOpponent, out enemyId);

            hud.ShowCombat(world.actor, target, hero.configurationId, enemyId);
            hud.ShowChallenge(world.actor, world.chiefInRange && weaponIndex != 0 && !menuVisible);
        }

        foreach (var pair in world.defenseScale)
        {
            if (presentation.TryGetView(pair.Key, out var model))
                model.localScale *= pair.Value * 0.01f;
        }

        world.defenseScale.Clear();
        var repairs = world.buildingRepairs;
        for (int i = 0; i < repairs.Count; i++)
        {
            var repair = repairs[i];
            float remaining = (repair.end - world.currentTick) * setting.deltaTime.Float;
            presentation.ShowBuildingRepair(repair.id, remaining, (float)(repair.end - world.currentTick) / repair.ticks);
        }

        AdvanceStory(steps);
        if (actions.Count == 0 && pendingLetter == null)
            AdvanceActivity(steps);

        CaptureCheckpoint();
    }

    /// <summary>Resolve dynamic skill ranks before the worker can execute an effect.</summary>
    /// <param name="configuration">Simulation-owned configuration.</param>
    private void PrepareSkills(PartyVirtualWorldConfigure configuration)
    {
        configuration.priest = Newtonsoft.Json.JsonConvert.DeserializeObject<PriestPolicy>(
            Config.Excel.propConstById(Config.Excel.CONST_PRIEST_AI).Value);

        var rules = Config.Excel.propConstById(Config.Excel.CONST_ROGUE_INTERRUPT);
        foreach (var row in Newtonsoft.Json.JsonConvert.DeserializeObject<int[][]>(rules.Value))
            configuration.interrupts.Add(row[0], (row[1], row[2]));

        foreach (var entry in Config.Excel.skillConfig.Values)
        {
            var environment = HomeEnvironmentSkill.Read(entry.ID);
            if (environment != null)
                configuration.environmentSkills.Add(entry.ID, environment);

            for (int level = 1; Config.Excel.skillAttrConfig.ContainsKey(entry.Attr * 100 + level); level++)
            {
                var rank = WorldEventConfiguration.BuildSkill(entry.ID, level, null, presentation.battlePresentation);
                configuration.ranks.Add((entry.ID, level), rank);
            }
        }
    }
}
