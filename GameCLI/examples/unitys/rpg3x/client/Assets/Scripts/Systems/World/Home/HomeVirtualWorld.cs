using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Expression;

/// <summary>
/// Encapsulates the Home battle and navigation without Unity presentation dependencies.
/// </summary>
public sealed class HomeVirtualWorld : PartyVirtualWorld
{
}

/// <summary>Shared fixed-step party combat, including movement, AI, skills and rendering commands.</summary>
public abstract partial class PartyVirtualWorld : VirtualWorld
{
    /// <summary>Installed player weapon form used by skill activation rules.</summary>
    private SkillCastCondition playerWeapon;

    /// <summary>Current combat form after the appearance has loaded.</summary>
    internal SkillCastCondition equippedWeapon => playerWeapon;

    /// <summary>Actors whose terminal presentation has already been published.</summary>
    private readonly HashSet<int> deadActors = new HashSet<int>();

    /// <summary>Building that must remain standing for the worker to produce.</summary>
    private int millId;

    /// <summary>Fixed time per delivery, zero until recruitment.</summary>
    private long lumberPeriodRaw;

    /// <summary>Accumulated active work, including partial deliveries.</summary>
    private long lumberWorkRaw;

    /// <summary>Home kills retained until the server commits the corresponding checkpoint.</summary>
    private readonly List<HomeKill> pendingKills = new List<HomeKill>();

    /// <summary>Persistent sequence independent of reusable actor IDs.</summary>
    private long killCount;

    internal StatisticsSystem statistics { get; private set; }
    internal bool travellingForTask => movementGoal.HasValue && locomotionGrace > f64.Zero;

    /// <summary>Only enemies summoned by this objective can block its completion.</summary>
    private readonly HashSet<int> defenseMembers = new HashSet<int>();

    /// <summary>Active recruitment identities, independent of save-specific hero ids.</summary>
    private readonly Dictionary<int, int> recruitedActors = new Dictionary<int, int>();

    /// <summary>Only a full wave may trigger its opening casualty, including on reload.</summary>
    private int pendingCasualty;

    /// <summary>Resolve the last stand on the same simulation tick as the first kill.</summary>
    private void ResolveLastStand(int enemyId)
    {
        if (pendingCasualty == 0 || !defenseMembers.Contains(enemyId))
            return;

        int recruit = pendingCasualty;
        pendingCasualty = 0;
        if (!recruitedActors.TryGetValue(recruit, out int id) || deadActors.Contains(id))
            return;

        var guard = FindActor(id);
        guard.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
        PublishDeath(guard, source: enemyId);
    }

    /// <summary>Original model scale multiplier awaiting its first rendered pose.</summary>
    internal readonly Dictionary<int, int> defenseScale = new Dictionary<int, int>();

    private void RegisterDefense(IActor monster)
    {
        defenseMembers.Add(monster.actorId);
        var home = (HomeVirtualWorldConfigure)configure;
        if (!home.defenses.TryGetValue(defenseTaskId, out var rule))
            return;

        if (rule.casualty > 0 && defenseMembers.Count == home.spawnGroups.Single(group => group.id == rule.group).count)
            pendingCasualty = rule.casualty;

        if (rule.target > 0)
            siegeOrders[monster.actorId] = rule.target;

        ScaleInvader(monster, rule.health, rule.attack);
        if (rule.size != 100)
            defenseScale.Add(monster.actorId, rule.size);
    }

    private static void ScaleInvader(IActor monster, int healthPercent, int attackPercent)
    {
        var health = monster.GetPropertyValue((int)UnitProperty.MaxHp) * f64.Ratio(healthPercent, 100);
        var attack = monster.GetPropertyValue((int)UnitProperty.Attack) * f64.Ratio(attackPercent, 100);
        monster.SetPropertyBaseValue((int)UnitProperty.MaxHp, health);
        monster.SetPropertyBaseValue((int)UnitProperty.Hp, health);
        monster.SetPropertyBaseValue((int)UnitProperty.Attack, attack);
    }

    /// <summary>Persistent identity prevents spawning another wave on resume.</summary>
    internal int defenseTaskId { get; private set; }

    /// <summary>Whether the mill can accept a worker and produce wood.</summary>
    public bool millOperational => !deadActors.Contains(millId);

    /// <summary>Apply the committed recruitment state.</summary>
    /// <param name="buildingId">Mill actor identity.</param>
    /// <param name="seconds">Seconds per delivery or zero while inactive.</param>
    public void SetLumberWork(int buildingId, int seconds)
    {
        millId = buildingId;
        lumberPeriodRaw = f64.FromInt(seconds).Raw;
    }

    /// <summary>Logical corpse removal ticks, independent of rendered animation callbacks.</summary>
    private readonly Dictionary<int, long> corpseExpiry = new Dictionary<int, long>();

    /// <summary>Independent deterministic random stream used only for spawning.</summary>
    private WorldSpawnRandom spawnRandom;

    /// <summary>Sorted calendar event queue.</summary>
    public WorldEventScheduler scheduler
    { get; private set; }

    /// <summary>Revision of timeline events and building state changes for saving.</summary>
    public int eventRevision
    { get; private set; }

    /// <summary>World-scoped expression method registry.</summary>
    private ExpressionEngine eventEngine;

    /// <summary>Reusable event expression variables.</summary>
    private ExpressionContext eventContext;

    /// <summary>Spawned actor identities mapped to character definitions.</summary>
    private readonly SortedDictionary<int, int> monsters = new SortedDictionary<int, int>();

    /// <summary>World-owned calendar advanced with fixed simulation seconds.</summary>
    public WorldClock clock
    { get; private set; }

    /// <summary>World-owned deterministic effect execution.</summary>
    public BattleEffectRuntime effects
    { get; private set; }

    /// <summary>Execution-to-source ownership used for interruption.</summary>
    private readonly Dictionary<(int actorId, long executionId), long> effectSources =
        new Dictionary<(int, long), long>();

    /// <summary>Whether a configured movement effect owns navigation.</summary>
    private bool effectMoving;

    /// <summary>
    /// Factory key for the player-controlled character.
    /// </summary>
    private const int masterActorType = 1;

    /// <summary>Original stun status bit.</summary>
    private const int stunStatus = 1;

    /// <summary>Original silence status bit.</summary>
    private const int silenceStatus = 128;

    /// <summary>
    /// Navigation authority for this world.
    /// </summary>
    protected PathfinderService navigation;

    /// <summary>Noncombat worker using the same Home navigation layer.</summary>
    public HomeWorker miner { get; private set; }

    /// <summary>Worker returning wood to the mill on the shared navigation grid.</summary>
    public HomeWorker lumberjack { get; private set; }

    /// <summary>
    /// Registered local actor identity.
    /// </summary>
    private int actorId;

    /// <summary>
    /// Current movement speed after equipment and temporary modifiers.
    /// </summary>
    private f64 speed
    {
        get
        {
            var current = actor.GetPropertyValue((int)UnitProperty.Speed);
            if (configure is HomeVirtualWorldConfigure home && !InCombat(actor) && !masterAI.enabled)
                return current * home.travelScale;

            return current;
        }
    }

    /// <summary>
    /// Last accepted navigation position.
    /// </summary>
    public F64Vector3D position
    { get; private set; }

    /// <summary>
    /// Last movement heading retained while idle.
    /// </summary>
    private F64Vector3D facing;

    /// <summary>
    /// Current destination used to avoid duplicate requests.
    /// </summary>
    private GridCell? movementGoal;


    /// <summary>
    /// Input owner observed during the previous update.
    /// </summary>
    private IInput previousInput;

    /// <summary>
    /// Short fixed-time locomotion grace across route reservations.
    /// </summary>
    private f64 locomotionGrace;

    /// <summary>
    /// Deferred immutable navigation configuration.
    /// </summary>
    private GridMap map;

    /// <summary>
    /// Configured team identity.
    /// </summary>
    private int campId;

    /// <summary>
    /// Requested initial position.
    /// </summary>
    private F64Vector3D spawn;

    /// <summary>
    /// Current player actor, or null before startup and after removal.
    /// </summary>
    public IActor actor
    {
        get
        {
            TryFindActor(actorId, out var value);

            return value;
        }
    }

    /// <summary>Authoritative hit timing for the future damage resolver.</summary>
    public event Action<int, long, int> skillHit;

    /// <summary>Reports a consumed skill request to the application bridge.</summary>
    public event Action<int, SkillCastResult> skillRequested;

    /// <summary>Discard only the acknowledged prefix while newer kills may still be in flight.</summary>
    /// <param name="count">Committed sequence number.</param>
    public void ConfirmKills(long count)
    {
        long received = count - (killCount - pendingKills.Count);
        if (received > 0 && count <= killCount)
            pendingKills.RemoveRange(0, (int)received);
    }

    /// <summary>Remove expired monster corpses at a completed simulation boundary.</summary>
    /// <param name="step">Configured fixed duration.</param>
    public override void Update(f64 step)
    {
        base.Update(step);
        if (state != VirtualWorldState.Running)
            return;

        statistics?.Update(step, !HasStandingDefender());
        UpdateNightSiege();

        foreach (var entry in corpseExpiry.Where(value => value.Value <= currentTick).ToArray())
            DestroyActor(entry.Key);
    }

    /// <summary>
    /// Install Home navigation and create the player through the registered factory.
    /// </summary>
    protected override void OnStartup()
    {
        var setting = (PartyVirtualWorldConfigure)configure;
        if (setting is HomeVirtualWorldConfigure homeSettings && homeSettings.statistics != null)
            statistics = new StatisticsSystem(homeSettings.statistics, setting.checkpoint?.statistics);

        siegeOrders.Clear();
        killCount = setting.checkpoint?.killCount ?? 0;
        defenseMembers.Clear();
        requestedRevival = null;
        deaths.Clear();
        if (setting.checkpoint != null)
            deaths.AddRange(setting.checkpoint.deaths.ConvertAll(item => item.Copy()));

        InstallNutrition(setting);
        InstallNightSiege(setting);
        recruitedActors.Clear();
        pendingCasualty = 0;
        defenseTaskId = setting.checkpoint?.defenseTaskId ?? 0;
        pendingKills.Clear();
        lumberWorkRaw = setting.checkpoint?.lumberWorkRaw ?? 0;
        f64? elapsed = setting.checkpoint == null ? null : f64.FromRaw(setting.checkpoint.elapsedRaw);
        clock = new WorldClock(setting.time, elapsed);
        clock.minuteChanged += PublishTime;
        EmitCommand(RenderCommand.CreateWorldTime(clock.time));
        map = setting.map;
        campId = setting.campId;
        spawn = setting.spawn;
        actorId = setting.actorId;

        navigation = new PathfinderService(map, new PathfinderOptions
        {
            algorithm = PathfinderAlgorithm.Partitioned,
            clusterSize = 32,
            wallPenalty = f64.Zero,
            smoothPaths = true,
            // Bound shared-crowd swept reservations while several invasion routes converge.
            shortcutLookAhead = 8
        });

        npcCells.Clear();
        foreach (var pair in setting.repairObstacles)
            navigation.TrySetObstacle(pair.Key, pair.Value);

        if (!navigation.TryAddAgent(actorId, spawn, setting.speed, setting.bodyRadius))
            throw new InvalidOperationException("Configured Home spawn is not walkable.");

        navigation.SetCrowdWeight(actorId, int.MaxValue);
        navigation.SetPassingGroup(actorId, campId);
        navigation.TryGetAgentState(actorId, out var initial);
        position = initial.position;

        RegisterActorFactory(masterActorType, new MasterActorFactory());
        AddActor(masterActorType, actorId, campId);
        InstallBattleEffects(setting);
        InstallPower(actor);
        damageRandom = new BattleDamageRandom(setting.checkpoint?.damageRandomState ?? (uint)fightId);
        actor.skillStarted += OnSkillStarted;
        actor.skillEvent += OnSkillEvent;
        actor.skillEnded += OnSkillEnded;
        previousInput = actor.input;

        SetActorPosition(actorId, position);
        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        EmitCommand(RenderCommand.CreateLocomotion(actorId, f64.Zero));
        if (setting is HomeVirtualWorldConfigure)
        {
            InstallBuildings(setting);
            InstallSpring(setting);
            miner = new HomeWorker(navigation, -61007, new[] { setting.minePoint }, setting.forgePoint, false);
            lumberjack = new HomeWorker(navigation, -61008, setting.timberPoints, setting.millPoint, true);
        }

        InstallWorldEvents(setting);
        RestoreCasualty(setting.chiefHeroId, actor);
        if (setting is HomeVirtualWorldConfigure village)
            RestoreNutrition(setting.chiefHeroId, actor, village.chiefSatietyMax);

        var control = new MonsterControl(this, actor, null);
        masterAI = MonsterBehavior.Create(actor, control.CanAct,
            () => actor.currentSkillExecution != null, control.Select, control.InRange,
            control.Chase, control.Cast, control.Stop, control.Approach);
    }

    /// <summary>
    /// Remove navigation owned by the primary character when that actor leaves the world.
    /// </summary>
    /// <param name="removed">Actor removed from the world roster.</param>
    protected override void OnActorDestroyed(IActor removed)
    {
        if (removed.actorId == actorId)
        {
            removed.skillStarted -= OnSkillStarted;
            removed.skillEvent -= OnSkillEvent;
            removed.skillEnded -= OnSkillEnded;
        }

        if (monsterUnbind.TryGetValue(removed.actorId, out var unbind))
        {
            unbind();
            monsterUnbind.Remove(removed.actorId);
        }

        var execution = removed.currentSkillExecution;
        if (removed.InterruptSkill())
        {
            EndSkillEffects(removed, execution.executionId, true);
            if (removed.actorId == actorId)
                EndEnvironmentSkill(execution.executionId, true);
        }

        ClearTalents(removed.actorId);
        effects?.RemoveActor(removed);
        defenseMembers.Remove(removed.actorId);
        nightRaiders.Remove(removed.actorId);
        defenseScale.Remove(removed.actorId);
        siegeOrders.Remove(removed.actorId);
        monsters.Remove(removed.actorId);
        corpseExpiry.Remove(removed.actorId);
        deadActors.Remove(removed.actorId);
        gauges.Remove(removed.actorId);
        monsterControls.Remove(removed.actorId);
        monsterTargets.Remove(removed.actorId);
        combatUntil.Remove(removed.actorId);
        navigation?.RemoveAgent(removed.actorId);
        if (removed.actorId != actorId)
            return;

        previousInput = null;
        movementGoal = null;
        locomotionGrace = f64.Zero;
    }

    /// <summary>
    /// Release scene-specific navigation after world simulation stops.
    /// </summary>
    protected override void OnShutdown()
    {
        if (masterAI != null)
            masterAI.enabled = false;
        navigationSource = 0;
        effects?.Shutdown();
        effectSources.Clear();
        charges.Clear();
        deadActors.Clear();
        combatUntil.Clear();
        repairs.Clear();
        corpseExpiry.Clear();
        foreach (var unbind in monsterUnbind.Values)
            unbind();

        monsterUnbind.Clear();
        beastOwners.Clear();
        training.Clear();
        talentBuffs.Clear();
        talentSpeeds.Clear();
        zones.Clear();
        gauges.Clear();
        monsterControls.Clear();
        defenders.Clear();
        patrolTrail.Clear();
        patrolLeader = 0;
        patrolIndex = 0;
        monsterTargets.Clear();
        navigation = null;
        previousInput = null;
        movementGoal = null;
    }

    /// <summary>
    /// Advance navigation and battle, then publish the complete render command batch.
    /// </summary>
    /// <param name="step">Configured fixed duration.</param>
    protected override void OnUpdate(f64 step)
    {
        UpdateBuildingRepairs();
        clock.Update(step);

        eventRevision += scheduler.Update(clock.time.totalMinutes, ExecuteWorldEvent);

        if (actor == null)
            return;

        if (!ReferenceEquals(previousInput, actor.input))
        {
            masterAI.enabled = false;
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            previousInput = actor.input;
        }

        var heading = F64Vector3D.Zero;
        bool directional = false;
        if (actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
            && !effects.HasStatus(actor, stunStatus) && actor.input is AIMaster manual)
        {
            if (manual.TryTakeStop() && !charges.ContainsKey(actorId))
            {
                masterAI.enabled = false;
                navigation.StopAgentImmediately(actorId);
                movementGoal = null;
            }

            if (!actor.isReacting && manual.TryTakeDestination(out var target))
            {
                masterAI.enabled = false;
                actor.InterruptSkill();
                effectMoving = false;
                navigation.SetAgentSpeed(actorId, speed);
                ApplyDestination(target);
            }

            if (manual.TryGetMoveDirection(out heading))
            {
                EndTaskNavigation();
                masterAI.enabled = false;
                monsterTargets.Remove(actorId);
                actor.InterruptSkill();
                effectMoving = false;
                navigation.SetAgentSpeed(actorId, speed);
                directional = true;
                movementGoal = null;

                if (!actor.isReacting)
                    navigation.MoveAgent(actorId, heading, step);
            }
        }

        if (actor.isReacting)
        {
            locomotionGrace = f64.Zero;
            if (navigation.HasDestination(actorId))
            {
                if (movementGoal.HasValue && actor.input is AIMaster player && !player.hasPendingDestination)
                    player.SetDestination(navigation.GetCellCenter(movementGoal.Value));

                navigation.StopAgentImmediately(actorId);
            }
        }

        UpdateApproach();
        if (movementGoal.HasValue && !navigation.HasDestination(actorId))
            movementGoal = null;

        int skillId = 0;
        bool requested = actor.currentSkillExecution == null && actor.input is AIMaster skillInput
            && skillInput.TryTakeSkill(out skillId);
        if (requested)
        {
            masterAI.enabled = false;
            monsterTargets.Remove(actorId);
            var result = directional || movementGoal.HasValue ? SkillCastResult.Unavailable : TryCastSkill(skillId);
            if (result != SkillCastResult.Accepted)
                ReleaseItemSkill(skillId);

            skillRequested?.Invoke(skillId, result);
        }

        bool home = this is HomeVirtualWorld;
        chiefInRange = home && HasNearbyEnemy();
        masterAI.enabled = actor.input is AIMaster && !actor.isReacting && !directional && !movementGoal.HasValue
            && (!home || chiefInRange && playerWeapon != SkillCastCondition.Any)
            && !requested && !effectMoving && !IsChanneling() && !PreparingFireCast();
        if (masterAI.enabled && TryRescue())
            masterAI.Reset();
        else
            masterAI.Update(step);

        effects.Update(step);
        UpdateTraining(step);
        HealAtSpring();
        PublishDeath(actor);
        PublishVitals(actor, chiefInRange || IsStarving(villageChief));
        foreach (var control in monsterControls.Values)
        {
            PublishDeath(control.owner);
            bool show = control.isDefender && (control.armed || IsStarving(control.rosterId));
            PublishVitals(control.owner, show, control.boss);
        }

        if (effects.HasStatus(actor, stunStatus) || actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            locomotionGrace = f64.Zero;
        }

        if (IsChanneling())
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            effectMoving = false;
        }

        UpdateMonsters(false);
        navigation.Update(step, 4);
        UpdateCharges();
        UpdateMonsters(true);
        if (miner != null)
        {
            UpdateLumber(step);
            miner.Update(step, miner.recruited && !deadActors.Contains(miner.destinationId));
        }
        UpdateEffectMovement();
        if (navigationSource != 0 && (!movementGoal.HasValue || !navigation.HasDestination(actorId) || InCombat(actor)))
            EndTaskNavigation();

        navigation.TryGetAgentState(actorId, out var navigationState);
        var displacement = F64Vector3D.FromRaw(navigationState.position.RawX - position.RawX, 0,
            navigationState.position.RawZ - position.RawZ);
        bool moved = displacement.RawX != 0 || displacement.RawZ != 0;
        if (moved)
            facing = directional ? heading : displacement;
        locomotionGrace = moved ? f64.Ratio(15, 100) : f64.Max(f64.Zero, locomotionGrace - step);
        bool walking = !actor.isReacting && (moved || locomotionGrace > f64.Zero && navigation.HasDestination(actorId));

        AdvanceEating(moved || directional || navigation.HasDestination(actorId)
            || actor.input is AIMaster input && input.hasPendingDestination);
        Publish(navigationState.position, walking ? speed : f64.Zero);
    }

    /// <summary>Persist an invasion triggered outside the calendar scheduler.</summary>
    /// <param name="groupId">Configured village invasion group.</param>
    /// <returns>Whether a complete wave entered the world.</returns>
    internal bool SpawnInvasion(int groupId, int taskId = 0)
    {
        if (taskId != 0 && defenseTaskId == taskId)
            return false;

        if (!SpawnGroup(groupId, taskId))
            return false;

        eventRevision++;

        return true;
    }

    /// <summary>Spawn every group member at validated navigation cells.</summary>
    /// <param name="groupId">Configured group identity.</param>
    /// <returns>Whether the entire group was created.</returns>
    public bool SpawnGroup(int groupId, int taskId = 0)
    {
        if (state != VirtualWorldState.Running)
            return false;

        var setting = (PartyVirtualWorldConfigure)configure;
        var group = setting.spawnGroups.Single(value => value.id == groupId);
        var random = new WorldSpawnRandom(spawnRandom.state);
        if (!TryPrepareWave(group, random, out var points, DefenseSize(taskId)))
            return false;

        if (taskId != 0)
        {
            defenseTaskId = taskId;
            defenseMembers.Clear();
            pendingCasualty = 0;
        }

        SpawnWave(group, points, taskId != 0);
        spawnRandom = random;

        return true;
    }

    /// <summary>Update tree footprints between simulation steps.</summary>
    public void SyncTrees(HomeGrove grove)
    {
        grove.SyncObstacles(navigation);
    }

    /// <summary>Record harvesting at pickup and credit timber only at the depot.</summary>
    private void UpdateLumber(f64 step)
    {
        if (lumberPeriodRaw == 0 || !millOperational || lumberjack.grove == null)
        {
            lumberjack.Update(step, false);

            return;
        }

        long left = lumberPeriodRaw - lumberWorkRaw % lumberPeriodRaw;
        int revision = lumberjack.grove.revision;
        int delivered = lumberjack.deliveries;
        lumberjack.Update(step, true, left <= step.Raw);
        if (revision != lumberjack.grove.revision)
            eventRevision++;

        if (lumberjack.deliveries != delivered)
        {
            lumberWorkRaw += left;
            eventRevision++;
        }
        else if (lumberjack.phase != HomeWorker.Phase.Hidden && lumberjack.phase != HomeWorker.Phase.Arriving
            && lumberjack.phase != HomeWorker.Phase.Reporting)
            lumberWorkRaw += Math.Min(step.Raw, left - 1);
    }

    /// <summary>Capture time, consumed events and living monsters as one checkpoint.</summary>
    /// <returns>Detached data for the application persistence boundary.</returns>
    public HomeWorldCheckpoint CaptureWorld()
    {
        var checkpoint = new HomeWorldCheckpoint
        {
            statistics = statistics?.Capture(),
            revive = requestedRevival,
            deaths = deaths.ConvertAll(item => item.Copy()),
            harvestMinutes = (long[])harvestMinutes.Clone(),
            nutrition = nutrition.ToDictionary(pair => pair.Key, pair => pair.Value.Copy()),
            worldId = fightId,
            elapsedRaw = clock.elapsedSeconds.Raw,
            lumberWorkRaw = lumberWorkRaw,
            workerCuts = lumberjack?.grove?.Capture(),
            defenseTaskId = defenseTaskId,
            nextSiegeMinute = nextSiegeMinute,
            killCount = killCount,
            kills = pendingKills.ToList(),
            fallenHeroes = defenders.Where(pair => deadActors.Contains(pair.Value)).Select(pair => pair.Key).OrderBy(id => id).ToList(),
            spawnRandomState = spawnRandom.state,
            damageRandomState = damageRandom.state,
            events = scheduler.Capture().Select(value => new WorldEventCheckpoint
            {
                eventId = value.eventId,
                lastMinute = value.lastMinute,
                completed = value.completed
            }).ToList()
        };

        foreach (var pair in defenders)
        {
            var control = monsterControls[pair.Value];
            if (control.lastMeal >= 0)
                checkpoint.meals.Add(pair.Key, control.lastMeal);

            if (control.aftercare && control.onDuty && !deadActors.Contains(pair.Value))
            {
                var point = GetActorPosition(pair.Value);
                checkpoint.recoveries.Add(new HeroRecovery
                {
                    heroId = pair.Key,
                    surgery = control.surgery,
                    ticks = control.treatmentTicks,
                    xRaw = point.X.Raw,
                    zRaw = point.Z.Raw,
                    hpRaw = Stat(FindActor(pair.Value), UnitProperty.Hp).Raw
                });
            }
        }

        if (deadActors.Contains(actorId))
            checkpoint.fallenHeroes.Add(((PartyVirtualWorldConfigure)configure).chiefHeroId);

        foreach (var pair in monsters)
        {
            var monster = FindActor(pair.Key);
            var hp = monster.GetPropertyValue((int)UnitProperty.Hp);
            if (hp <= f64.Zero)
                continue;

            var point = GetActorPosition(pair.Key);
            checkpoint.monsters.Add(new WorldMonsterCheckpoint
            {
                actorId = pair.Key,
                defenseMember = defenseMembers.Contains(pair.Key),
                nightRaider = nightRaiders.Contains(pair.Key),
                targetBuildingId = siegeOrders.TryGetValue(pair.Key, out int targetId) ? targetId : 0,
                characterId = pair.Value,
                campId = monster.campId,
                xRaw = point.RawX,
                yRaw = point.RawY,
                zRaw = point.RawZ,
                hpRaw = hp.Raw,
                hasEnteredVillage = monsterControls[pair.Key].hasEnteredVillage
            });
        }

        foreach (var item in ((PartyVirtualWorldConfigure)configure).buildings)
        {
            if (item.pendingFacilityId != 0)
                continue;

            checkpoint.buildings.Add(new WorldBuildingCheckpoint
            {
                buildingId = item.buildingId,
                repairing = repairs.Any(repair => repair.id == item.buildingId),
                hpRaw = FindActor(item.buildingId).GetPropertyValue((int)UnitProperty.Hp).Raw
            });
        }

        return checkpoint;
    }

    /// <summary>Bind a prepared rank to the actor's current timeline without reading client tables.</summary>
    /// <param name="id">Skill identity.</param>
    /// <param name="level">Rank requested by equipment or effects.</param>
    /// <returns>New runtime skill or null for an unavailable rank.</returns>
    public ActorSkill CreateSkill(int id, int level)
    {
        var setting = (PartyVirtualWorldConfigure)configure;
        if (!setting.ranks.TryGetValue((id, level), out var template))
            return null;

        var timing = EnvironmentSkill(id) == null ? GetSkillTimeline(template.skill.animation) : template.skill.timeline;
        var definition = template.CreateInstance(timing);
        definition.skill.ownerActorId = actorId;

        ConfigureSkill(definition);

        return definition.skill;
    }

    /// <summary>Validate an input against the frame that actually consumes it.</summary>
    /// <param name="id">Skill identity.</param>
    /// <param name="level">Learned rank or zero for an unlearned shortcut.</param>
    /// <param name="point">Optional ground target.</param>
    public void RequestManualSkill(int id, int level, F64Vector3D? point = null)
    {
        if (actor.input is not AIMaster manual)
            return;

        if (level <= 0)
        {
            skillRequested?.Invoke(id, SkillCastResult.NotLearned);

            return;
        }

        if (id == challengeShout || id == shieldWall)
        {
            skillRequested?.Invoke(id, CastGuard(id));

            return;
        }

        // Preserve the active timeline and consume the last learned shortcut before the next AI decision.
        if (actor.currentSkillExecution != null && !point.HasValue && !IsChanneling()
            && actor.TryGetSkill(id, out var queued) && queued.isEnabled && !queued.isPassive
            && queued.remainingCooldown <= f64.Zero)
        {
            manual.RequestSkill(id);

            return;
        }

        if (castingItem != 0 || actor.currentSkillExecution != null
            || (point.HasValue && !SetEnvironmentTarget(id, point.Value)))
        {
            skillRequested?.Invoke(id, SkillCastResult.Unavailable);

            return;
        }

        var skill = CreateSkill(id, level);
        if (skill?.timeline == null)
        {
            skillRequested?.Invoke(id, SkillCastResult.Unavailable);

            return;
        }

        if (actor.TryGetSkill(id, out var existing))
            skill.remainingCooldown = existing.remainingCooldown;

        actor.RemoveSkill(id);
        actor.AddSkill(skill);
        if (point.HasValue)
            StopMove();

        manual.RequestSkill(id);
    }

    /// <summary>Refresh one shared skill definition when a rank or weapon changes.</summary>
    /// <param name="definition">Detached skill metadata.</param>
    public void ConfigureSkill(WorldSkillConfigure definition)
    {
        ((PartyVirtualWorldConfigure)configure).skills[definition.skill.skillId] = definition;
    }

    /// <summary>Apply the shield capability of the resolved player equipment.</summary>
    /// <param name="enabled">Whether an equipped shield permits block rolls.</param>
    public void SetPlayerBlock(bool enabled)
    {
        ((PartyVirtualWorldConfigure)configure).canBlock = enabled;
    }

    /// <summary>Install the weapon form after equipment and animation preparation.</summary>
    /// <param name="weapon">Resolved animation controller weapon form.</param>
    public void SetPlayerWeapon(SkillCastCondition weapon)
    {
        playerWeapon = weapon;
    }

    /// <summary>Activate a learned skill in the current facing without requiring a target.</summary>
    /// <param name="skillId">Configured skill identity.</param>
    /// <param name="force">Bypass optional cooldown and passive checks for effect-triggered skills.</param>
    /// <returns>The activation result without consuming cooldown on rejection.</returns>
    public SkillCastResult TryCastSkill(int skillId, bool force = false)
    {
        if (!actor.attackWindowOpen)
            return SkillCastResult.Unavailable;

        if (!PrepareEnvironmentCast(skillId))
            return SkillCastResult.Unavailable;

        if (actor.currentSkillExecution != null && (!force || IsChanneling()))
            return SkillCastResult.Unavailable;

        if (actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return SkillCastResult.Unavailable;

        if (!force && (effects.HasStatus(actor, stunStatus) || effects.HasStatus(actor, silenceStatus)))
            return SkillCastResult.Unavailable;
        if (!actor.TryGetSkill(skillId, out var owned))
            return SkillCastResult.NotLearned;

        var skill = (ActorSkill)owned;
        if (!MeetsSkillCondition(skill, playerWeapon))
            return SkillCastResult.ConditionNotMet;

        var definition = GetCombatSkill(actor, skillId);
        if (definition.openerOnly && InCombat(actor))
            return SkillCastResult.Unavailable;

        if (!force && !CanPay(actor, definition))
            return SkillCastResult.Unavailable;

        if (!skill.isEnabled || (!force && skill.isPassive))
            return SkillCastResult.Unavailable;
        if (!force && skill.remainingCooldown > f64.Zero)
            return SkillCastResult.CoolingDown;

        navigation.StopAgentImmediately(actorId);
        movementGoal = null;
        locomotionGrace = f64.Zero;
        if (force)
            actor.InterruptSkill();

        if (skill.timeline != null)
        {
            var passive = skill.isPassive;
            var cooldown = skill.remainingCooldown;
            if (force)
            {
                skill.isPassive = false;
                skill.remainingCooldown = f64.Zero;
            }

            var accepted = StartCombatSkill(actor, skill);
            skill.isPassive = passive;
            if (!accepted)
                skill.remainingCooldown = cooldown;

            return accepted ? SkillCastResult.Accepted : SkillCastResult.Unavailable;
        }

        actor.InterruptSkill();
        skill.remainingCooldown = skill.cooldown;

        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        EmitCommand(RenderCommand.CreateLocomotion(actorId, f64.Zero));
        EmitCommand(RenderCommand.CreateAnimation(actorId, skill.animation));

        return SkillCastResult.Accepted;
    }

    /// <summary>Replace weapon timing at a completed frame boundary.</summary>
    /// <param name="hit">Reaction events on the new controller.</param>
    /// <param name="timelines">Timing exported from the newly selected weapon controller.</param>
    public void SetSkillTimelines(SkillTimeline hit, IReadOnlyDictionary<string, SkillTimeline> timelines)
    {
        var party = (PartyVirtualWorldConfigure)configure;
        party.hitTimeline = hit;
        party.skillTimelines = timelines;
        foreach (var skill in actor.GetSkills().Cast<ActorSkill>())
        {
            if (EnvironmentSkill(skill.skillId) == null)
                skill.timeline = GetSkillTimeline(skill.animation);
        }
    }

    /// <summary>Resolve an exported logical timeline for the active equipment animation.</summary>
    /// <param name="animation">Original animation state.</param>
    /// <returns>The exported sequence, or null for an unmigrated skill.</returns>
    public SkillTimeline GetSkillTimeline(string animation)
    {
        if (string.IsNullOrEmpty(animation))
            return null;

        ((PartyVirtualWorldConfigure)configure).skillTimelines.TryGetValue(animation, out var timeline);

        return timeline;
    }

    /// <summary>
    /// Validate a local destination and queue it on the active manual input.
    /// </summary>
    /// <param name="target">World destination.</param>
    /// <returns>Whether the destination was accepted.</returns>
    public bool RequestMove(F64Vector3D target)
    {
        return RequestMove(target, null);
    }

    internal bool RequestMove(F64Vector3D target, IReadOnlyList<BattleEffectDefinition> commands,
        f64 radius = default, F64Vector3D side = default, int request = 0)
    {
        RequireRunning();
        EndTaskNavigation();
        var destination = radius > f64.Zero ? TaskApproach(target, radius, side != F64Vector3D.Zero, side: side) : target;
        if (actor?.input is not AIMaster manual || radius > f64.Zero && destination == position
            || !navigation.TryFindPath(position, destination, out _))
            return false;

        approachRequest = request;
        approachAnchor = target;
        approachRadius = radius;
        approachSide = side;
        BeginTaskNavigation(commands);
        manual.SetDestination(destination);

        return true;
    }

    /// <summary>
    /// Queue a held movement direction without searching a path.
    /// </summary>
    /// <param name="direction">World XZ input direction.</param>
    public void SetMoveDirection(F64Vector3D direction)
    {
        RequireRunning();
        if (actor?.input is AIMaster manual)
            manual.SetMoveDirection(direction);
    }

    /// <summary>
    /// Copy the active navigation route for presentation.
    /// </summary>
    /// <param name="points">Reusable output buffer.</param>
    /// <returns>Whether the actor has a route to display.</returns>
    public bool CopyMovePath(System.Collections.Generic.List<F64Vector3D> points)
    {
        return navigation.CopyAgentPath(actorId, points);
    }

    /// <summary>
    /// Cancel movement on the next fixed step.
    /// </summary>
    public void StopMove()
    {
        if (state != VirtualWorldState.Stopped && actor?.input is AIMaster manual)
            manual.StopMove();
    }

    /// <summary>Read the active execution policy without maintaining a second channel state.</summary>
    /// <returns>Whether the player is executing a stationary channel.</returns>
    private bool IsChanneling()
    {
        return actor.currentSkillExecution != null
            && actor.TryGetSkill(actor.currentSkillExecution.skillId, out var skill)
            && ((ActorSkill)skill).castMode == SkillCastMode.Channel;
    }

    /// <summary>Check the configured weapon requirement without consuming a skill.</summary>
    /// <param name="skill">Owned skill.</param>
    /// <param name="weapon">Equipped weapon form.</param>
    /// <returns>Whether the weapon satisfies the requirement.</returns>
    private static bool MeetsSkillCondition(ActorSkill skill, SkillCastCondition weapon)
    {
        return skill.castCondition == SkillCastCondition.Any
            || skill.castCondition == weapon;
    }

    /// <summary>Publish animation before zero-time presentation events.</summary>
    /// <param name="execution">Accepted logic execution.</param>
    private void OnSkillStarted(SkillExecution execution)
    {
        if (EnvironmentSkill(execution.skillId)?.kind != HomeEnvironmentEffect.FirstAid)
            EmitCommand(RenderCommand.CreateSkillAnimation(
                actorId, execution.executionId, execution.animation, execution.speed));


        BeginSkillEffects(actor, execution);
        BeginEnvironmentSkill(execution);
    }

    /// <summary>Keep hit timing in simulation and forward only presentation events.</summary>
    /// <param name="executionId">Current execution identity.</param>
    /// <param name="entry">Due timeline event.</param>
    private void OnSkillEvent(long executionId, SkillFrameEvent entry)
    {
        if (entry.kind == SkillEventKind.Hit)
        {
            if (EnvironmentSkill(actor.currentSkillExecution.skillId) == null)
                ApplySkillFrameEffects(actor, executionId, entry);
            else
                ApplyEnvironmentSkillFrame(executionId, entry);
            skillHit?.Invoke(actorId, executionId, entry.dataId);
        }
        else
            EmitCommand(RenderCommand.CreateSkillEvent(actorId, executionId, entry));
    }

    /// <summary>Release presentation resources belonging to the ended execution.</summary>
    /// <param name="executionId">Completed or interrupted execution.</param>
    /// <param name="interrupted">Whether remaining events were canceled.</param>
    private void OnSkillEnded(long executionId, bool interrupted)
    {
        EndSkillEffects(actor, executionId, interrupted);
        bool treatment = environmentExecution?.executionId == executionId
            && EnvironmentSkill(environmentExecution.skillId).kind == HomeEnvironmentEffect.FirstAid;
        EndEnvironmentSkill(executionId, interrupted);
        if (!treatment && state != VirtualWorldState.Stopped)
            EmitCommand(RenderCommand.CreateSkillEnd(actorId, executionId, interrupted));
    }

    /// <summary>
    /// Queue a new destination only when its navigation cell changed.
    /// </summary>
    /// <param name="target">Requested destination.</param>
    private void ApplyDestination(F64Vector3D target)
    {
        if (!navigation.TryWorldToCell(target, out var cell))
            return;

        bool changed = !movementGoal.HasValue || movementGoal.Value.x != cell.x || movementGoal.Value.z != cell.z;
        if (!changed && navigation.HasDestination(actorId))
            return;

        if (navigation.TrySetDestination(actorId, cell))
            movementGoal = cell;
    }

    /// <summary>
    /// Submit accepted displacement and append explicit pose and animation commands.
    /// </summary>
    /// <param name="next">Accepted navigation position.</param>
    /// <param name="animationSpeed">Locomotion parameter for this tick.</param>
    private void Publish(F64Vector3D next, f64 animationSpeed)
    {
        var previous = position;
        monsterMoves.Add(new FightInput(actorId, next.X - previous.X, next.Z - previous.Z));
        SubmitInputs(checked((int)currentTick + 1), monsterMoves.ToArray());
        position = next;

        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        PublishLocomotion(actorId, animationSpeed);
    }


    /// <summary>Register factories and restore the atomic event checkpoint before play.</summary>
    /// <param name="setting">Resolved logical configuration.</param>
    private void InstallWorldEvents(PartyVirtualWorldConfigure setting)
    {
        uint seed = setting.checkpoint?.spawnRandomState ?? 0;
        spawnRandom = new WorldSpawnRandom(seed == 0 ? (uint)fightId : seed);
        foreach (var candidate in setting.spawnGroups.SelectMany(value => value.candidates))
        {
            if (!HasActorFactory(candidate.characterId))
                RegisterActorFactory(candidate.characterId, new WorldMonsterFactory(candidate.properties));
        }

        if (setting.checkpoint != null)
        {
            foreach (var saved in setting.checkpoint.monsters.OrderBy(value => value.actorId))
            {
                // Older checkpoints can exceed the current cap. Never trim story enemies.
                if (saved.nightRaider && !saved.defenseMember && nightGroup != null
                    && nightRaiders.Count >= ((HomeVirtualWorldConfigure)setting).fireRules.nightSiege.maxAlive)
                {
                    eventRevision++;

                    continue;
                }

                var monster = AddActor(saved.characterId, saved.actorId, saved.campId);
                if (saved.targetBuildingId > 0)
                    siegeOrders[saved.actorId] = saved.targetBuildingId;

                // A configured defense target takes precedence over the original spawn order.
                if (saved.defenseMember)
                    RegisterDefense(monster);
                else if (saved.nightRaider && nightGroup != null)
                    RegisterNightRaider(monster);

                monster.SetPropertyBaseValue((int)UnitProperty.Hp,
                    f64.Min(f64.FromRaw(saved.hpRaw), monster.GetPropertyValue((int)UnitProperty.MaxHp)));
                var requested = F64Vector3D.FromRaw(saved.xRaw, saved.yRaw, saved.zRaw);
                int size = saved.defenseMember ? DefenseSize(defenseTaskId) : 100;
                if (!TryReserveMonsterSpawn(int.MinValue, requested, out var point,
                    bodyRadius: MonsterTemplate(saved.characterId).bodyRadius * f64.Ratio(size, 100)))
                    throw new InvalidOperationException("No free navigation cell near the saved monster position.");

                navigation.RemoveAgent(int.MinValue);
                SetActorPosition(saved.actorId, point);
                EmitCommand(RenderCommand.CreatePose(saved.actorId, point, F64Vector3D.Zero));
                monsters.Add(saved.actorId, saved.characterId);

                InstallMonsterAI(monster, saved.characterId, size);
                monsterControls[saved.actorId].hasEnteredVillage = saved.hasEnteredVillage;
            }
        }

        var savedEvents = setting.checkpoint?.events.Select(value => new WorldEventState
        {
            eventId = value.eventId,
            lastMinute = value.lastMinute,
            completed = value.completed
        }).ToArray();
        scheduler = new WorldEventScheduler(setting.events, setting.time, clock.time.totalMinutes, savedEvents);
        eventEngine = WorldEventUtility.CreateEngine(this);
        eventContext = eventEngine.CreateContext();
        foreach (var item in setting.events)
        {
            if (!string.IsNullOrWhiteSpace(item.condition))
                eventEngine.Compile(item.condition);

            eventEngine.Compile(item.action + "(" + item.args + ")", ExpressionMode.Execute);
        }
    }

    /// <summary>Run one due condition and action through the explicit expression catalog.</summary>
    /// <param name="item">Timeline configuration.</param>
    /// <param name="time">Due calendar time.</param>
    /// <returns>Whether the configured action succeeded.</returns>
    private bool ExecuteWorldEvent(WorldEventConfigure item, WorldTime time)
    {
        return WorldEventUtility.Execute(eventEngine, eventContext, item, time);
    }

    /// <summary>Install detached attributes and effect services.</summary>
    /// <param name="setting">Prepared product data.</param>
    private void InstallBattleEffects(PartyVirtualWorldConfigure setting)
    {
        foreach (var property in setting.properties)
            actor.AddProperty(property.Key, property.Value);

        if (!actor.TryGetProperty((int)UnitProperty.Speed, out _))
            actor.AddProperty((int)UnitProperty.Speed, setting.speed);

        effects = new BattleEffectRuntime(new HomeEffectHost(this), (int)UnitProperty.Hp,
            (int)UnitProperty.MaxHp, (int)UnitProperty.Mp, (int)UnitProperty.MaxMp, (uint)fightId);
        effects.hit += OnEffectHit;
        effects.areaHit += AreaTalent;
        effects.chainEnded += FinishHealing;
    }

    /// <summary>Publish calendar state through the existing frame channel.</summary>
    /// <param name="value">Immutable minute sample.</param>
    private void PublishTime(WorldTime value)
    {
        AdvanceNutrition(value.totalMinutes);
        EmitCommand(RenderCommand.CreateWorldTime(value));
    }

    /// <summary>Run immediate effects before zero-time frame events.</summary>
    /// <param name="execution">Accepted skill instance.</param>
    /// <param name="caster">Owner of this skill execution.</param>
    private void BeginSkillEffects(IActor caster, SkillExecution execution)
    {
        if (caster == actor)
            statistics?.Cast(execution.skillId);

        CastTalents(caster, execution);
        long source = effects.AllocateSourceId();
        effectSources.Add((caster.actorId, execution.executionId), source);
        if (charges.TryGetValue(caster.actorId, out var charge))
        {
            Engage(caster);
            effects.SetTarget(caster, charge.target);

            return;
        }

        var target = GetSkillTarget(caster);
        effects.SetTarget(caster, target);
        var definition = GetCombatSkill(caster, execution.skillId);
        if (target != null && target.campId != caster.campId && definition.skillType != 2)
            Engage(caster);

        BattleEffect.Execute(effects, target, caster, source, execution.skillId, definition.effects.momentarys);
    }

    /// <summary>Evaluate configured frame commands at the authoritative hit time.</summary>
    /// <param name="executionId">Current logical execution.</param>
    /// <param name="caster">Owner of this skill execution.</param>
    /// <param name="entry">Authored frame retained for confirmed reaction effects.</param>
    private void ApplySkillFrameEffects(IActor caster, long executionId, SkillFrameEvent entry)
    {
        var execution = caster.currentSkillExecution;
        var definition = GetCombatSkill(caster, execution.skillId);
        var target = GetSkillTarget(caster);
        if (HolySpell(execution.skillId))
        {
            CastHoly(caster, target, definition, executionId);

            return;
        }

        BattleEffect.Execute(effects, target, caster, effectSources[(caster.actorId, executionId)],
            execution.skillId, definition.effects.frameEffects);
        ApplyDirectHit(caster, definition, executionId, entry);
    }

    /// <summary>Revoke interrupted jobs while allowing completed effects their own lifetime.</summary>
    /// <param name="executionId">Ended logical execution.</param>
    /// <param name="interrupted">Whether pending effects were cancelled.</param>
    /// <param name="caster">Owner of this skill execution.</param>
    private void EndSkillEffects(IActor caster, long executionId, bool interrupted)
    {
        StopCharge(caster);
        if (effectSources.TryGetValue((caster.actorId, executionId), out long source))
        {
            if (interrupted)
            {
                BattleEffect.Execute(effects, null, caster, source, 0, Array.Empty<BattleEffectDefinition>(), false);
                if (caster == actor && effectMoving)
                    navigation.StopAgentImmediately(actorId);
            }
            effectSources.Remove((caster.actorId, executionId));
        }
    }

    /// <summary>Resolve an impact emitted by a simulated projectile or area.</summary>
    /// <param name="caster">Damage source.</param>
    /// <param name="target">Impact recipient.</param>
    /// <param name="skillId">Original skill identity.</param>
    /// <param name="rate">Legacy metadata; the original damage function did not apply this fraction.</param>
    private void OnEffectHit(IActor caster, IActor target, int skillId, f64 rate)
    {
        var objective = GetInvasionTarget(caster);
        if (objective == null || target == objective || target is MasterActor && target.campId != caster.campId)
            ApplyDamage(caster, target, GetCombatSkill(caster, skillId));
    }

    /// <summary>Restart a protected fight without recording a death or replacing its enemies.</summary>
    /// <returns>Whether a surviving member of this wave still guards the objective.</returns>
    private bool TryRetryDefense()
    {
        if (!(configure is HomeVirtualWorldConfigure home) || defenseMembers.Count == 0
            || !home.defenses.TryGetValue(defenseTaskId, out var wave) || !wave.retry)
            return false;

        bool retry = false;
        foreach (int id in defenseMembers.OrderBy(value => value))
        {
            var enemy = FindActor(id);
            if (deadActors.Contains(id) || Stat(enemy, UnitProperty.Hp) <= f64.Zero)
                continue;

            var health = Stat(enemy, UnitProperty.MaxHp);
            enemy.SetPropertyBaseValue((int)UnitProperty.Hp, health);
            EmitCommand(RenderCommand.CreateHealth(id, health, health));
            retry = true;
        }

        if (!retry)
            return false;

        actor.InterruptSkill();
        actor.ReturnToLocomotion();
        actor.input?.Reset();
        navigation.StopAgentImmediately(actorId);
        movementGoal = null;
        locomotionGrace = f64.Zero;
        effectMoving = false;
        masterAI.Reset();

        var hp = Stat(actor, UnitProperty.MaxHp);
        actor.SetPropertyBaseValue((int)UnitProperty.Hp, hp);
        deadActors.Remove(actorId);
        actor.PlayRebirth(home.retryDuration);

        EmitCommand(RenderCommand.CreateRevive(actorId));
        EmitCommand(RenderCommand.CreateHealth(actorId, hp, hp));
        eventRevision++;

        return true;
    }

    /// <summary>Release dead combatant navigation and publish death after interrupted skill cleanup.</summary>
    /// <param name="value">Actor whose health changed or was sampled.</param>
    private void PublishDeath(IActor value, bool restoring = false, int source = 0, int skill = 0,
        int damage = 0, bool starvation = false)
    {
        if (value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero || !deadActors.Add(value.actorId))
            return;

        if (!restoring && value == actor && TryRetryDefense())
            return;

        if (!restoring && (value == actor || value is BuildingActor || defenders.ContainsValue(value.actorId)
            || monsters.ContainsKey(value.actorId)))
            statistics?.Death(monsters.ContainsKey(value.actorId), value is BuildingActor);

        if (monsters.TryGetValue(value.actorId, out int monsterId))
        {
            OnRaiderKilled(value.actorId);
            RecordKill(monsterId, GetActorPosition(value.actorId));
            ResolveLastStand(value.actorId);
        }

        value.ReturnToLocomotion();
        OnTalentDeath(value);
        combatUntil.Remove(value.actorId);
        if (navigation.TryGetAgentState(value.actorId, out _))
            navigation.StopAgentImmediately(value.actorId);

        if (value is BuildingActor)
            eventRevision++;

        if (value == invasionTarget)
            RefreshInvasionTarget((PartyVirtualWorldConfigure)configure);

        value.InterruptSkill();
        foreach (var buff in value.GetBuffs().OfType<EffectBuff>().ToArray())
            effects.RemoveBuff(buff);

        EmitCommand(RenderCommand.CreateLocomotion(value.actorId, f64.Zero));
        if (value == actor || defenders.ContainsValue(value.actorId))
        {
            if (!restoring && kitchen != null)
                RecordDeath(value, source, skill, damage, starvation);

            if (value != actor)
                monsterControls[value.actorId].EndAftercare();

            eventRevision++;
        }

        EmitCommand(RenderCommand.CreateDeath(value.actorId));
        if (monsterControls.ContainsKey(value.actorId))
        {
            navigation.RemoveAgent(value.actorId);
            if (monsters.ContainsKey(value.actorId))
                corpseExpiry.Add(value.actorId, currentTick + f64.CeilToInt(f64.FromInt(6) / deltaTime));
        }
    }

    /// <summary>Freeze the party before another frame can revive or deploy a hero.</summary>
    /// <param name="monsterId">Defeated invasion template.</param>
    /// <param name="origin">Final position of the defeated actor.</param>
    private void RecordKill(int monsterId, F64Vector3D origin)
    {
        var members = new List<int>();
        if (Stat(actor, UnitProperty.Hp) > f64.Zero)
            members.Add(((PartyVirtualWorldConfigure)configure).chiefHeroId);

        foreach (var pair in defenders)
        {
            if (TryGetDefender(pair.Key, out var guard)
                && Stat(guard, UnitProperty.Hp) > f64.Zero)
                members.Add(pair.Key);
        }

        members.Sort();
        pendingKills.Add(new HomeKill
        {
            characterId = monsterId,
            heroIds = members.ToArray(),
            xRaw = origin.X.Raw,
            zRaw = origin.Z.Raw
        });
        killCount++;
        eventRevision++;
    }

    /// <summary>Restore ordinary movement after an effect route ends.</summary>
    private void UpdateEffectMovement()
    {
        if (effectMoving && !navigation.HasDestination(actorId))
        {
            navigation.SetAgentSpeed(actorId, speed);
            effectMoving = false;
        }
    }

    /// <summary>Connect deterministic commands to Home navigation and frame publication.</summary>
    private sealed class HomeEffectHost : BattleEffectHost
    {
        /// <summary>World owning this adapter.</summary>
        private readonly PartyVirtualWorld world;

        /// <summary>Bind an existing world.</summary>
        /// <param name="owner">Owning simulation.</param>
        public HomeEffectHost(PartyVirtualWorld owner)
        {
            world = owner;
        }

        /// <summary>Read the world-owned pose.</summary>
        /// <param name="value">value supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override F64Vector3D GetPosition(IActor value)
        {
            return world.GetActorPosition(value.actorId);
        }

        /// <summary>Use the building footprint for projectile destinations and area distance.</summary>
        /// <param name="origin">Query origin.</param>
        /// <param name="target">Combat target.</param>
        /// <returns>Nearest planar contact or ordinary actor position.</returns>
        public override F64Vector3D GetTargetPosition(F64Vector3D origin, IActor target)
        {
            return world.GetTargetPoint(origin, target);
        }

        /// <summary>Keep siege shots on the target chosen when the projectile was fired.</summary>
        /// <param name="caster">Projectile owner.</param>
        /// <returns>Whether an intervening actor may take the hit.</returns>
        public override bool AllowInterception(IActor caster)
        {
            return world.GetInvasionTarget(caster) == null;
        }

        /// <summary>Read logical facing without consulting a rendered bone or transform.</summary>
        /// <param name="value">Firing actor.</param>
        /// <returns>Current direction, or forward before the first movement.</returns>
        public override F64Vector3D GetFacing(IActor value)
        {
            if (world.monsterControls.TryGetValue(value.actorId, out var monster))
                return monster.facing;

            return value == world.actor && world.facing != F64Vector3D.Zero
                ? world.facing : F64Vector3D.FromRaw(0, 0, f64.One.Raw);
        }

        /// <summary>Route the supported Home actor through the grid pathfinder.</summary>
        /// <param name="value">value supplied by the effect runtime.</param>
        /// <param name="point">point supplied by the effect runtime.</param>
        /// <param name="velocity">velocity supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override bool TryMove(IActor value, F64Vector3D point, f64 velocity)
        {
            if (value != world.actor || !world.navigation.TryFindPath(GetPosition(value), point, out var path))
                return false;

            world.navigation.StopAgentImmediately(value.actorId);
            world.navigation.SetAgentSpeed(value.actorId, velocity);
            world.effectMoving = world.navigation.TrySetDestination(value.actorId, point);
            if (!world.effectMoving)
                world.navigation.SetAgentSpeed(value.actorId, world.speed);

            return world.effectMoving;
        }

        /// <summary>Sample and apply a walkable destination.</summary>
        /// <param name="value">value supplied by the effect runtime.</param>
        /// <param name="radius">radius supplied by the effect runtime.</param>
        /// <param name="random">random supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override bool TryTeleport(IActor value, f64 radius, uint random)
        {
            if (value != world.actor)
                return false;

            var origin = GetPosition(value);
            for (int index = 0; index < 16; index++)
            {
                random = unchecked(random * 1664525u + 1013904223u);
                var x = f64.Ratio((int)(random & 65535) - 32768, 32768) * radius;
                random = unchecked(random * 1664525u + 1013904223u);
                var z = f64.Ratio((int)(random & 65535) - 32768, 32768) * radius;
                if (x * x + z * z > radius * radius)
                    continue;

                var point = F64Vector3D.FromRaw(origin.RawX + x.Raw, origin.RawY, origin.RawZ + z.Raw);
                if (!world.navigation.TryWorldToCell(point, out var cell)
                    || !world.navigation.IsFree(cell, value.actorId))
                    continue;

                point = world.navigation.GetCellCenter(cell);
                world.navigation.RemoveAgent(value.actorId);
                world.navigation.AddAgent(value.actorId, point, world.speed, world.MemberRadius(value));
                world.navigation.SetCrowdWeight(value.actorId, int.MaxValue);
                world.navigation.SetPassingGroup(value.actorId, value.campId);
                world.effectMoving = false;
                world.Publish(point, f64.Zero);

                return true;
            }

            return false;
        }

        /// <summary>Create summons through a previously registered configuration factory.</summary>
        /// <param name="caster">caster supplied by the effect runtime.</param>
        /// <param name="configurationId">configurationId supplied by the effect runtime.</param>
        /// <param name="point">point supplied by the effect runtime.</param>
        /// <param name="value">value supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override bool TrySummon(IActor caster, int configurationId, F64Vector3D point, out IActor value)
        {
            if (world.navigation.IsBlocked(point))
            {
                value = null;

                return false;
            }

            return world.TrySummonActor(configurationId, caster.campId, point, out value);
        }

        /// <summary>Cast an owned or configured skill with the requested force policy.</summary>
        /// <param name="value">value supplied by the effect runtime.</param>
        /// <param name="skillId">skillId supplied by the effect runtime.</param>
        /// <param name="force">force supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override bool TryUseSkill(IActor value, int skillId, bool force)
        {
            if (value != world.actor)
                return false;

            if (!value.TryGetSkill(skillId, out _) && !TryAddSkill(value, skillId))
                return false;

            return world.TryCastSkill(skillId, force) == SkillCastResult.Accepted;
        }

        /// <summary>Install the next configured skill rank.</summary>
        /// <param name="value">value supplied by the effect runtime.</param>
        /// <param name="skillId">skillId supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override bool TryAddSkill(IActor value, int skillId)
        {
            var level = value.TryGetSkill(skillId, out var existing) ? existing.level + 1 : 1;
            var skill = world.CreateSkill(skillId, level);
            if (skill == null)
                return false;

            skill.ownerActorId = value.actorId;
            value.RemoveSkill(skillId);

            return value.AddSkill(skill);
        }

        /// <summary>Publish one presentation command in the simulation frame.</summary>
        /// <param name="command">command supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override bool Present(BattleVisualCommand command)
        {
            if (world.state == VirtualWorldState.Stopped)
                return false;

            world.EmitCommand(RenderCommand.CreateBattleVisual(command));

            return true;
        }

        /// <summary>Read prepared buff configuration.</summary>
        /// <param name="id">id supplied by the effect runtime.</param>
        /// <returns>Result of the world operation.</returns>
        public override BattleBuffDefinition CreateBuff(int id)
        {
            return ((PartyVirtualWorldConfigure)world.configure).buffs[id];
        }
    }
}
