using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Battle.Maths;
using UnityEngine;

/// <summary>Owns the lifetime and simulation clock of a chapter fight.</summary>
public sealed class LevelWorld : PlayWorld
{
    private readonly LevelDisplayWorld display;
    private readonly LevelVirtualWorld simulation = new LevelVirtualWorld();
    private readonly MasterEntity master;
    private readonly HomeDisplayWorld home;
    private List<HomeLoot> loot;
    internal string visit;
    internal LevelReport summary { get; private set; }
    internal readonly Dictionary<int, int> gathered = new Dictionary<int, int>();
    private LevelWorldConfigure data;
    private double elapsed;
    private bool steering;

    /// <summary>Eligible plant from the last completed worker batch.</summary>
    internal LevelPlant nearbyPlant { get; private set; }

    /// <summary>Snapshot for the harvest distance check.</summary>
    internal F64Vector3D chiefPosition { get; private set; }

    /// <summary>Avatar for the gathering animation.</summary>
    internal Transform chiefView
    {
        get
        {
            return display.chiefView;
        }
    }

    /// <summary>Update party controls only at a completed logic step.</summary>
    public event Action<IActor> partyUpdated;

    public int enemyCount => data.level.EnemyCount();

    /// <summary>Optional checkpoint consumed when the room is deployed.</summary>
    internal Vector3? savedCargo { private get; set; }

    /// <summary>Use the active contract's boss position for this room only.</summary>
    internal bool cargoFromBoss { private get; set; }

    internal Vector3 cargoOrigin { get; private set; }
    internal Vector3 cargoLanding { get; private set; }
    internal float cellSize => simulation.lootCellSize;

    public int remaining { get; private set; }
    public bool defeated { get; private set; }
    public Vector2 axis { get; set; }

    public LevelWorld(HomeDisplayWorld source, HomeCamera camera, MasterEntity roster)
    {
        display = new LevelDisplayWorld(source, camera);
        master = roster;
        home = source;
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

    /// <summary>Deploy enemies only when the saved room still needs to be cleared.</summary>
    private void PrepareLoot()
    {
        gathered.Clear();
        summary = null;
        if (savedCargo.HasValue)
        {
            data.groups.Clear();
            loot = null;
        }
        else
            loot = visit == null ? null : data.level.encounter?.RollLoot(visit, data.level.number);
    }

    protected override bool OnFightEnter()
    {
        var roster = new Dictionary<int, LevelMonster>();
        data.PreparePosts();
        PrepareLoot();
        simulation.Deploy(data, roster);
        ActivateRoom(roster);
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
        // The last submitted batch becomes visible only after Complete delivers its poses.
        double renderTime = elapsed;
        elapsed = Math.Min(elapsed + deltaTime, 4 * step);
        if (axis != Vector2.zero)
        {
            steering = true;
            var direction = F64Vector3D.FromFloat(axis.x, 0, axis.y);
            battleThread.SendInput(() =>
            {
                simulation.CancelAdvance();
                simulation.SetMoveDirection(direction);
            });
        }
        else if (steering)
        {
            // A held zero direction still owns AIMaster and suppresses automatic combat.
            steering = false;
            battleThread.SendInput(simulation.StopMove);
        }

        if (battleThread.ready)
        {
            battleThread.Complete();
            partyUpdated?.Invoke(simulation.actor);
            if (loot != null)
            {
                foreach (var death in simulation.deaths)
                    home.ScatterFieldLoot(simulation, display.fieldRoot, death.point, death.ordinal, loot);
            }

            simulation.deaths.Clear();
            if (remaining > 0 && simulation.remaining == 0)
            {
                summary = simulation.report;
                simulation.report = null;
                var boss = cargoFromBoss ? simulation.bossDefeat : null;
                var origin = boss ?? simulation.lastDefeat;
                var point = simulation.LootPoint(origin, new HashSet<(int, int)>(), 0, 0f, boss.HasValue ? 0f : 0.85f);
                cargoOrigin = new Vector3(origin.X.Float, origin.Y.Float, origin.Z.Float);
                cargoLanding = new Vector3(point.X.Float, point.Y.Float, point.Z.Float);
            }

            remaining = simulation.remaining;
            defeated = simulation.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero;
            if (remaining == 0)
                display.combatHud.SetVisible(false);

            int count = (int)(elapsed / step);
            chiefPosition = simulation.position;
            nearbyPlant = simulation.canGuideChief && simulation.actor.currentSkillExecution == null
                && axis == Vector2.zero ? FindPlant() : null;
            if (count > 0 && !defeated)
            {
                elapsed -= count * step;
                battleThread.Submit(count);
                if (data.threadMode == BattleThreadMode.SingleThread)
                    battleThread.Complete();
            }
        }

        if (data.threadMode == BattleThreadMode.SingleThread)
            renderTime = elapsed;

        display.Update(deltaTime, Mathf.Clamp01((float)(renderTime / step)));
        home.UpdateFieldLoot(this, deltaTime);
    }

    /// <summary>Send a learned chief skill to this encounter's own input queue.</summary>
    public bool RequestSkill(int skillId, int rank)
    {
        if (state != PlayWorldState.Fight)
            return false;

        battleThread.SendInput(() => simulation.RequestManualSkill(skillId, rank));

        return true;
    }

    /// <summary>Enter the next area without recreating the grid, the party or the scene.</summary>
    /// <param name="next">Destination within the current terrain.</param>
    /// <param name="rule">Difficulty of the contract active in that room.</param>
    internal void AdvanceRoom(LevelMap next, TaskParameters rule)
    {
        battleThread.Complete();
        data.level = next;
        data.enemyHealthPercent = rule.enemyHealthPercent;
        data.enemyAttackPercent = rule.enemyAttackPercent;
        data.PreparePosts();
        DeployRoom();
        elapsed = 0;
    }

    /// <summary>Send the travel request through the same queue as joystick input.</summary>
    internal void ApproachRoom()
    {
        if (remaining > 0)
            battleThread.SendInput(simulation.ApproachRoom);
        else
        {
            var goal = F64Vector3D.FromFloat(cargoLanding.x, 0, cargoLanding.z);
            battleThread.SendInput(() => simulation.RequestMove(goal));
        }
    }

    /// <summary>Install the next area only between completed simulation batches.</summary>
    private void DeployRoom()
    {
        var roster = new Dictionary<int, LevelMonster>();
        PrepareLoot();
        simulation.DeployRoom(data, roster);
        ActivateRoom(roster);
    }

    /// <summary>Use the saved landing for a return visit without spawning or rolling the encounter again.</summary>
    /// <param name="roster">Live enemy placements for this visit.</param>
    private void ActivateRoom(Dictionary<int, LevelMonster> roster)
    {
        display.Activate(roster);
        remaining = simulation.remaining;
        display.combatHud.SetVisible(remaining > 0);
        if (savedCargo.HasValue)
        {
            summary = simulation.report;
            simulation.report = null;
            cargoOrigin = savedCargo.Value;
            cargoLanding = savedCargo.Value;
            savedCargo = null;
            chiefPosition = simulation.position;
        }
    }

    /// <summary>A short release on the ground is a destination, a drag is steering.</summary>
    internal void MoveTo(Vector2 screen)
    {
        if (state == PlayWorldState.Fight && display.Project(screen, out var point))
        {
            var goal = F64Vector3D.FromFloat(point.x, 0, point.z);
            battleThread.SendInput(() =>
            {
                simulation.CancelAdvance();
                simulation.RequestMove(goal);
            });
        }
    }

    /// <summary>Cancel the destination before the gathering pose starts.</summary>
    internal void Halt()
    {
        battleThread.SendInput(simulation.StopMove);
    }

    /// <summary>Choose the closest resource without selecting a blocked destination.</summary>
    /// <returns>Plant within interaction reach or null.</returns>
    private LevelPlant FindPlant()
    {
        var point = new Vector3(chiefPosition.X.Float, 0, chiefPosition.Z.Float);
        float radius = TownProducts.current.forage.radius;
        float distance = radius * radius;
        LevelPlant result = null;
        foreach (var plant in display.plants)
        {
            if (!plant.isActiveAndEnabled)
                continue;

            int cell = plant.cell;
            var delta = new Vector3(cell % 256 * .5f + .25f, 0, cell / 256 * .5f + .25f) - point;
            if (delta.sqrMagnitude > distance)
                continue;

            distance = delta.sqrMagnitude;
            result = plant;
        }

        return result;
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
