using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Battle.Maths;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Owns the lifetime and simulation clock of a chapter fight.</summary>
public sealed class LevelWorld : PlayWorld
{
    private readonly LevelDisplayWorld display;
    private readonly LevelVirtualWorld simulation = new LevelVirtualWorld();
    private readonly MasterEntity master;
    private LevelWorldConfigure data;
    private double elapsed;
    private bool steering;

    /// <summary>Update party controls only at a completed logic step.</summary>
    public event Action<IActor> partyUpdated;

    public int enemyCount => data.level.EnemyCount();
    public int remaining { get; private set; }
    public bool defeated { get; private set; }
    public Vector2 axis { get; set; }

    public LevelWorld(HomeDisplayWorld source, HomeCamera camera, MasterEntity roster)
    {
        display = new LevelDisplayWorld(source, camera);
        master = roster;
    }

    protected override void PrepareActors()
    {
        data = (LevelWorldConfigure)configure;
        remaining = data.level.EnemyCount();
        virtualWorld = simulation;
        displayWorld = display;
    }

    protected override void BeginLoad()
    {
        display.failed += Fail;
        display.Startup(data);
    }

    protected override bool OnLoadUpdate(float deltaTime)
    {
        if (display.state == DisplayWorldState.Ready && battleThread == null)
        {
            battleThread = new BattleThread(simulation, data.threadMode, display.Apply);
            simulation.Startup(data);
        }

        return base.OnLoadUpdate(deltaTime);
    }

    protected override bool OnReadyEnter()
    {
        Run();
        return base.OnReadyEnter();
    }

    protected override bool OnFightEnter()
    {
        var sizes = new Dictionary<int, int>();
        simulation.Deploy(data, sizes);
        display.SetScales(sizes);
        simulation.InstallTalents(simulation.actor, master.GetHero(data.chiefHeroId).Capture().talents);
        foreach (var member in data.team)
        {
            if (simulation.TryGetDefender(member.hero, out var ally))
                simulation.InstallTalents(ally, master.GetHero(member.hero).Capture().talents);
        }

        return true;
    }

    protected override void Advance(float deltaTime)
    {
        double step = data.deltaTime.Double;
        elapsed = Math.Min(elapsed + deltaTime, 4 * step);
        if (axis != Vector2.zero || steering)
        {
            steering = axis != Vector2.zero;
            var direction = F64Vector3D.FromFloat(axis.x, 0, axis.y);
            battleThread.SendInput(() => simulation.SetMoveDirection(direction));
        }
        else if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()
            && display.Project(Input.mousePosition, out var point))
        {
            var goal = F64Vector3D.FromFloat(point.x, 0, point.z);
            battleThread.SendInput(() => simulation.RequestMove(goal));
        }

        if (battleThread.ready)
        {
            battleThread.Complete();
            partyUpdated?.Invoke(simulation.actor);
            remaining = simulation.remaining;
            defeated = simulation.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero;
            int count = (int)(elapsed / step);
            if (count > 0 && !defeated && remaining > 0)
            {
                elapsed -= count * step;
                battleThread.Submit(count);
            }
        }

        display.Update(deltaTime, Mathf.Clamp01((float)(elapsed / step)));
    }

    /// <summary>Send a learned chief skill to this encounter's own input queue.</summary>
    public bool RequestSkill(int skillId, int rank)
    {
        if (state != PlayWorldState.Fight)
            return false;

        battleThread.SendInput(() => simulation.RequestManualSkill(skillId, rank));

        return true;
    }

    public void March()
    {
        if (state != PlayWorldState.Fight)
            return;

        battleThread.SendInput(simulation.March);
    }

    protected override void BeginClose()
    {
        try
        {
            battleThread?.Pause();
            if (battleThread != null)
                simulation.Shutdown();
        }
        finally
        {
            battleThread?.Dispose();
            battleThread = null;
            display.Shutdown();
            CompleteClose();
        }
    }
}
