using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>
/// Encapsulates the Home battle and navigation without Unity presentation dependencies.
/// </summary>
public sealed class HomeVirtualWorld : VirtualWorld
{
    /// <summary>World-owned calendar advanced with fixed simulation seconds.</summary>
    public WorldClock clock
    { get; private set; }

    /// <summary>World-owned deterministic effect execution.</summary>
    public BattleEffectRuntime effects
    { get; private set; }

    /// <summary>Execution-to-source ownership used for interruption.</summary>
    private readonly Dictionary<long, long> effectSources = new Dictionary<long, long>();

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
    private PathfinderService navigation;

    /// <summary>
    /// Registered local actor identity.
    /// </summary>
    private int actorId;

    /// <summary>
    /// Configured locomotion animation speed.
    /// </summary>
    private f64 speed;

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

    /// <summary>
    /// Install Home navigation and create the player through the registered factory.
    /// </summary>
    protected override void OnStartup()
    {
        var setting = (HomeVirtualWorldConfigure)configure;
        clock = new WorldClock(setting.time);
        clock.minuteChanged += PublishTime;
        EmitCommand(RenderCommand.CreateWorldTime(clock.time));
        map = setting.map;
        campId = setting.campId;
        spawn = setting.spawn;
        actorId = setting.actorId;
        speed = setting.speed;


        navigation = new PathfinderService(map, new PathfinderOptions
        {
            algorithm = PathfinderAlgorithm.Partitioned,
            clusterSize = 32,
            wallPenalty = f64.Zero,
            smoothPaths = true,
            shortcutLookAhead = 0
        });
        if (!navigation.TryAddAgent(actorId, spawn, speed))
            throw new InvalidOperationException("Configured Home spawn is not walkable.");

        navigation.TryGetAgentState(actorId, out var initial);
        position = initial.position;

        RegisterActorFactory(masterActorType, new MasterActorFactory());
        AddActor(masterActorType, actorId, campId);
        InstallBattleEffects(setting);
        actor.skillStarted += OnSkillStarted;
        actor.skillEvent += OnSkillEvent;
        actor.skillEnded += OnSkillEnded;
        previousInput = actor.input;

        SetActorPosition(actorId, position);
        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        EmitCommand(RenderCommand.CreateLocomotion(actorId, f64.Zero));
    }

    /// <summary>
    /// Remove navigation owned by the primary character when that actor leaves the world.
    /// </summary>
    /// <param name="removed">Actor removed from the world roster.</param>
    protected override void OnActorDestroyed(IActor removed)
    {
        effects?.RemoveActor(removed);
        if (removed.actorId != actorId)
            return;

        removed.skillStarted -= OnSkillStarted;
        removed.skillEvent -= OnSkillEvent;
        removed.skillEnded -= OnSkillEnded;
        navigation?.RemoveAgent(actorId);
        previousInput = null;
        movementGoal = null;
        locomotionGrace = f64.Zero;
    }

    /// <summary>
    /// Release scene-specific navigation after world simulation stops.
    /// </summary>
    protected override void OnShutdown()
    {
        effects?.Shutdown();
        effectSources.Clear();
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
        clock.Update(step);

        if (actor == null)
            return;

        if (!ReferenceEquals(previousInput, actor.input))
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            previousInput = actor.input;
        }

        var heading = F64Vector3D.Zero;
        bool directional = false;
        if (!effectMoving && !effects.HasStatus(actor, stunStatus) && actor.input is AIMaster manual)
        {
            if (manual.TryTakeStop())
            {
                navigation.StopAgentImmediately(actorId);
                movementGoal = null;
            }
            if (manual.TryTakeDestination(out var target))
                ApplyDestination(target);
            if (manual.TryGetMoveDirection(out heading))
            {
                directional = true;
                movementGoal = null;
                navigation.MoveAgent(actorId, heading, step);
            }
        }

        if (actor.input is AIMaster skillInput && skillInput.TryTakeSkill(out var skillId))
        {
            var result = TryCastSkill(skillId);
            skillRequested?.Invoke(skillId, result);
        }

        effects.Update(step);
        if (effects.HasStatus(actor, stunStatus))
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            locomotionGrace = f64.Zero;
        }

        navigation.Update(step, 1);
        UpdateEffectMovement();
        navigation.TryGetAgentState(actorId, out var navigationState);
        var displacement = F64Vector3D.FromRaw(navigationState.position.RawX - position.RawX, 0,
            navigationState.position.RawZ - position.RawZ);
        bool moved = displacement.RawX != 0 || displacement.RawZ != 0;
        if (moved)
            facing = directional ? heading : displacement;
        locomotionGrace = moved ? f64.Ratio(15, 100) : f64.Max(f64.Zero, locomotionGrace - step);
        bool walking = moved || (locomotionGrace > f64.Zero && navigation.HasDestination(actorId));

        Publish(navigationState.position, walking ? speed : f64.Zero);
    }

    /// <summary>Refresh skill stages when learned ranks change.</summary>
    /// <param name="id">Skill identifier.</param>
    /// <param name="definition">Parsed effect stages.</param>
    /// <param name="rate">Configured damage percentage.</param>
    /// <param name="value">Flat-value expression.</param>
    /// <param name="type">Original skill category; two denotes healing.</param>
    public void ConfigureSkillEffects(int id, BattleSkillEffects definition, f64 rate, string value, int type = 1)
    {
        var setting = (HomeVirtualWorldConfigure)configure;
        setting.skillEffects[id] = definition;
        setting.damageRates[id] = rate;
        setting.skillValues[id] = value;
        setting.skillTypes[id] = type;
    }

    /// <summary>Activate a learned skill in the current facing without requiring a target.</summary>
    /// <param name="skillId">Configured skill identity.</param>
    /// <param name="force">Bypass optional cooldown and passive checks for effect-triggered skills.</param>
    /// <returns>The activation result without consuming cooldown on rejection.</returns>
    public SkillCastResult TryCastSkill(int skillId, bool force = false)
    {
        if (!force && (effects.HasStatus(actor, stunStatus) || effects.HasStatus(actor, silenceStatus)))
            return SkillCastResult.Unavailable;
        if (!actor.TryGetSkill(skillId, out var owned))
            return SkillCastResult.NotLearned;

        var skill = (ActorSkill)owned;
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

            var accepted = actor.TryStartSkill(skillId, f64.One, out _);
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
    /// <param name="timelines">Timing exported from the newly selected weapon controller.</param>
    public void SetSkillTimelines(IReadOnlyDictionary<string, SkillTimeline> timelines)
    {
        ((HomeVirtualWorldConfigure)configure).skillTimelines = timelines;
        foreach (var skill in actor.GetSkills().Cast<ActorSkill>())
            skill.timeline = GetSkillTimeline(skill.animation);
    }

    /// <summary>Resolve an exported logical timeline for the active equipment animation.</summary>
    /// <param name="animation">Original animation state.</param>
    /// <returns>The exported sequence, or null for an unmigrated skill.</returns>
    public SkillTimeline GetSkillTimeline(string animation)
    {
        ((HomeVirtualWorldConfigure)configure).skillTimelines.TryGetValue(animation, out var timeline);

        return timeline;
    }

    /// <summary>
    /// Validate a local destination and queue it on the active manual input.
    /// </summary>
    /// <param name="target">World destination.</param>
    /// <returns>Whether the destination was accepted.</returns>
    public bool RequestMove(F64Vector3D target)
    {
        RequireRunning();
        if (actor?.input is not AIMaster manual || !navigation.TryFindPath(position, target, out var path))
            return false;

        manual.SetDestination(target);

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

    /// <summary>Publish animation before zero-time presentation events.</summary>
    /// <param name="execution">Accepted logic execution.</param>
    private void OnSkillStarted(SkillExecution execution)
    {
        EmitCommand(RenderCommand.CreateSkillAnimation(
            actorId, execution.executionId, execution.animation, execution.speed));
        BeginSkillEffects(execution);
    }

    /// <summary>Keep hit timing in simulation and forward only presentation events.</summary>
    /// <param name="executionId">Current execution identity.</param>
    /// <param name="entry">Due timeline event.</param>
    private void OnSkillEvent(long executionId, SkillFrameEvent entry)
    {
        if (entry.kind == SkillEventKind.Hit)
        {
            ApplySkillFrameEffects(executionId);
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
        EndSkillEffects(executionId, interrupted);
        if (state != VirtualWorldState.Stopped)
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
        SubmitInputs(checked((int)currentTick + 1), new[]
        {
            new FightInput(actorId, next.X - previous.X, next.Z - previous.Z)
        });
        position = next;

        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        EmitCommand(RenderCommand.CreateLocomotion(actorId, animationSpeed));
    }


    /// <summary>Install detached attributes and effect services.</summary>
    /// <param name="setting">Prepared product data.</param>
    private void InstallBattleEffects(HomeVirtualWorldConfigure setting)
    {
        foreach (var property in setting.properties)
            actor.AddProperty(property.Key, property.Value);
        effects = new BattleEffectRuntime(new HomeEffectHost(this), (int)UnitProperty.Hp,
            (int)UnitProperty.MaxHp, (int)UnitProperty.Mp, (int)UnitProperty.MaxMp, (uint)fightId);
        effects.hit += OnEffectHit;
    }

    /// <summary>Publish calendar state through the existing frame channel.</summary>
    /// <param name="value">Immutable minute sample.</param>
    private void PublishTime(WorldTime value)
    {
        EmitCommand(RenderCommand.CreateWorldTime(value));
    }

    /// <summary>Run immediate effects before zero-time frame events.</summary>
    /// <param name="execution">Accepted skill instance.</param>
    private void BeginSkillEffects(SkillExecution execution)
    {
        long source = effects.AllocateSourceId();
        effectSources.Add(execution.executionId, source);
        var target = actor.enemies.FirstOrDefault(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero);
        effects.SetTarget(actor, target);
        var setting = (HomeVirtualWorldConfigure)configure;
        if (setting.skillEffects.TryGetValue(execution.skillId, out var definition))
            BattleEffect.Execute(effects, target, actor, source, execution.skillId, definition.momentarys);
    }

    /// <summary>Evaluate configured frame commands at the authoritative hit time.</summary>
    /// <param name="executionId">Current logical execution.</param>
    private void ApplySkillFrameEffects(long executionId)
    {
        var execution = actor.currentSkillExecution;
        var setting = (HomeVirtualWorldConfigure)configure;
        if (setting.skillEffects.TryGetValue(execution.skillId, out var definition))
        {
            var target = actor.enemies.FirstOrDefault(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero);
            BattleEffect.Execute(effects, target, actor, effectSources[executionId],
                execution.skillId, definition.frameEffects);
        }
    }

    /// <summary>Revoke interrupted jobs while allowing completed effects their own lifetime.</summary>
    /// <param name="executionId">Ended logical execution.</param>
    /// <param name="interrupted">Whether pending effects were cancelled.</param>
    private void EndSkillEffects(long executionId, bool interrupted)
    {
        if (effectSources.TryGetValue(executionId, out long source))
        {
            if (interrupted)
            {
                BattleEffect.Execute(effects, null, actor, source, 0, Array.Empty<BattleEffectDefinition>(), false);
                if (effectMoving)
                    navigation.StopAgentImmediately(actorId);
            }
            effectSources.Remove(executionId);
        }
    }

    /// <summary>
    /// Apply basic fixed-point hits and healing from effect-controlled areas and projectiles.
    /// Critical, evasion, block, elemental and random external damage are not implemented here.
    /// </summary>
    /// <param name="caster">Damage source.</param>
    /// <param name="target">Validated target.</param>
    /// <param name="skillId">Damage configuration.</param>
    /// <param name="rate">Fraction assigned to this hit.</param>
    private void OnEffectHit(IActor caster, IActor target, int skillId, f64 rate)
    {
        var setting = (HomeVirtualWorldConfigure)configure;
        if (!setting.skillEffects.TryGetValue(skillId, out var definition))
            throw new InvalidOperationException("Missing effect skill configuration: " + skillId);

        var attack = caster.GetPropertyValue((int)UnitProperty.Attack);
        var defense = target.GetPropertyValue((int)UnitProperty.Defense);
        var damage = f64.Max(attack - defense, attack * f64.Ratio(5, 100));
        damage *= (f64.One + setting.damageRates[skillId] / f64.Ratio(100, 1)) * rate;
        damage += effects.Evaluate(target, caster, setting.skillValues[skillId]) * rate;
        target.TryGetProperty((int)UnitProperty.Hp, out var health);
        var delta = setting.skillTypes[skillId] == 2 ? damage : -damage;
        var next = f64.Clamp(health.finalValue + delta, f64.Zero,
            target.GetPropertyValue((int)UnitProperty.MaxHp));
        target.SetPropertyBaseValue((int)UnitProperty.Hp,
            health.baseValue + (next - health.finalValue) / health.multiplyValue);

        BattleEffect.Execute(effects, target, caster, effects.AllocateSourceId(), skillId, definition.effects);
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
        private readonly HomeVirtualWorld world;

        /// <summary>Bind an existing world.</summary>
        /// <param name="owner">Owning simulation.</param>
        public HomeEffectHost(HomeVirtualWorld owner)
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

        /// <summary>Read logical facing without consulting a rendered bone or transform.</summary>
        /// <param name="value">Firing actor.</param>
        /// <returns>Current direction, or forward before the first movement.</returns>
        public override F64Vector3D GetFacing(IActor value)
        {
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
                if (world.navigation.IsBlocked(point))
                    continue;

                world.navigation.RemoveAgent(value.actorId);
                world.navigation.AddAgent(value.actorId, point, world.speed);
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
            var setting = (HomeVirtualWorldConfigure)world.configure;
            if (setting.skillFactory == null)
                return false;

            var level = value.TryGetSkill(skillId, out var existing) ? existing.level + 1 : 1;
            var skill = setting.skillFactory(skillId, level);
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
            return ((HomeVirtualWorldConfigure)world.configure).buffs[id];
        }
    }
}
