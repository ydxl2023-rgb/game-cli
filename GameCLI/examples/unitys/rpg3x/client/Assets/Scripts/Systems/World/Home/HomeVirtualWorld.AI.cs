using System;
using Oathx.Behavior;
using Oathx.Pathfinder;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Actor-specific AI targets and logical skill presentation.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Targets selected by autonomous inputs.</summary>
    private readonly Dictionary<int, IActor> monsterTargets = new Dictionary<int, IActor>();

    /// <summary>Live autonomous movement and skill selection.</summary>
    private readonly List<FightInput> monsterMoves = new List<FightInput>();

    /// <summary>Active control bindings indexed by actor identity.</summary>
    private readonly Dictionary<int, MonsterControl> monsterControls = new Dictionary<int, MonsterControl>();

    /// <summary>Retain deployment IDs after death so task changes cannot resurrect defenders.</summary>
    private readonly Dictionary<int, int> defenders = new Dictionary<int, int>();

    /// <summary>Automatic combat resumed whenever manual movement releases control.</summary>
    private BehaviorAIAgent masterAI;

    /// <summary>Paired skill event cleanup owned by each installed actor.</summary>
    private readonly Dictionary<int, Action> monsterUnbind = new Dictionary<int, Action>();

    /// <summary>Whether this recruit already entered this Home session.</summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <returns>True for living and fallen defenders.</returns>
    public bool WasDeployed(int heroId)
    {
        return defenders.ContainsKey(heroId);
    }

    /// <summary>Resolve a healthy roster member to its living combat actor.</summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <param name="defender">Living actor or null.</param>
    /// <returns>Whether the defender is active.</returns>
    public bool TryGetDefender(int heroId, out IActor defender)
    {
        defender = null;

        return defenders.TryGetValue(heroId, out var id) && !deadActors.Contains(id)
            && TryFindActor(id, out defender);
    }

    /// <summary>Deploy an ally near its recruitment site without adding it to the invasion checkpoint.</summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <param name="candidate">Character template with the recruit's own attributes and skills.</param>
    /// <param name="site">Preferred walkable spawn location.</param>
    /// <returns>Whether a new ally joined the battle.</returns>
    public bool DeployDefender(int heroId, WorldSpawnCandidate candidate, F64Vector3D site)
    {
        if (WasDeployed(heroId))
            return false;

        var occupied = new List<F64Vector3D> { site, position };
        foreach (int id in defenders.Values)
        {
            if (TryFindActor(id, out _))
                occupied.Add(GetActorPosition(id));
        }

        // Leave the approach from the village center open for returning players.
        var outward = site - position;
        var length = f64.Sqrt(outward.X * outward.X + outward.Z * outward.Z);
        var offset = length > f64.Zero ? f64.FromInt(4) / length : f64.Zero;
        var post = new F64Vector3D(site.X + outward.X * offset, site.Y, site.Z + outward.Z * offset);
        if (!TryReserveMonsterSpawn(int.MinValue, post, out var point, occupied))
            return false;

        navigation.RemoveAgent(int.MinValue);

        // Reserve negative character keys for allies sharing an appearance with enemy templates.
        int type = -candidate.characterId;
        if (!HasActorFactory(type))
            RegisterActorFactory(type, new MasterActorFactory());

        if (!TrySummonActor(type, campId, point, out var defender))
            return false;

        foreach (var property in candidate.properties)
            defender.AddProperty(property.Key, property.Value);

        InstallCombatAI(defender, candidate);
        monsterControls[defender.actorId].hasEnteredVillage = true;
        monsterControls[defender.actorId].patrolIndex = defenders.Count * 3;
        defenders.Add(heroId, defender.actorId);
        RebuildExpeditionRelations();

        return true;
    }

    /// <summary>Reserve a deterministic nearby cell before mutating actors or spawn randomness.</summary>
    /// <param name="reservationId">Temporary navigation identity.</param>
    /// <param name="requested">Authored or saved position.</param>
    /// <param name="point">Reserved walkable cell center.</param>
    /// <param name="occupied">Keep recruits clear of the NPC, player and other defenders.</param>
    /// <returns>Whether a free cell was reserved within thirty-two cells.</returns>
    private bool TryReserveMonsterSpawn(int reservationId, F64Vector3D requested, out F64Vector3D point,
        List<F64Vector3D> occupied = null)
    {
        point = F64Vector3D.Zero;
        if (!navigation.TryWorldToCell(requested, out var origin))
            return false;

        for (int radius = 0; radius <= 32; radius++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(z)) != radius)
                        continue;
                    if (!navigation.TryAddAgent(reservationId, origin.x + x, origin.z + z, f64.One))
                        continue;

                    navigation.TryGetAgentState(reservationId, out var state);
                    if (occupied != null && occupied.Any(other =>
                        F64Vector3D.Distance(state.position, other) < f64.Ratio(3, 2)))
                    {
                        navigation.RemoveAgent(reservationId);

                        continue;
                    }

                    point = state.position;

                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Apply the configured planar detection radius before selecting a target.</summary>
    /// <param name="source">Searching actor.</param>
    /// <param name="target">Candidate actor or building.</param>
    /// <returns>Whether the candidate is inside this actor's detection area.</returns>
    private bool IsWithinDetection(IActor source, IActor target)
    {
        if (expeditionParty.Count > 0 && IsExpeditionActor(source) != IsExpeditionActor(target))
            return false;

        var radius = source == actor ? ((HomeVirtualWorldConfigure)configure).detectionRadius
            : monsterControls[source.actorId].candidate.detectionRadius;
        var origin = GetActorPosition(source.actorId);
        var offset = GetTargetPoint(origin, target) - origin;

        return offset.X * offset.X + offset.Z * offset.Z <= radius * radius;
    }

    /// <summary>Read the target selected by AI, retaining manual untargeted casting.</summary>
    /// <param name="caster">Skill owner.</param>
    /// <returns>Selected live target.</returns>
    private IActor GetSkillTarget(IActor caster)
    {
        var definition = caster.currentSkillExecution == null ? null
            : GetCombatSkill(caster, caster.currentSkillExecution.skillId);
        if (definition?.targetType == 0)
            return caster;

        if (monsterTargets.TryGetValue(caster.actorId, out var target))
            return TryFindActor(target.actorId, out var current) && ReferenceEquals(current, target)
                && target.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && IsWithinDetection(caster, target) ? target : null;

        IEnumerable<IActor> candidates = caster.enemies;
        if (definition?.skillType == 2)
            candidates = caster.friends.Concat(new[] { caster }).Where(value => !(value is BuildingActor));

        return candidates.Where(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && IsWithinDetection(caster, value))
            .OrderBy(value => definition?.skillType == 2 ? value.GetPropertyValue((int)UnitProperty.Hp)
                : F64Vector3D.Distance(GetActorPosition(caster.actorId),
                    GetTargetPoint(GetActorPosition(caster.actorId), value)))
            .ThenBy(value => value.actorId).FirstOrDefault();
    }

    /// <summary>Forward autonomous skill events with the owning actor identity.</summary>
    /// <param name="monster">Autonomous actor.</param>
    private void BindMonsterSkillEvents(IActor monster)
    {
        Action<SkillExecution> started = execution =>
        {
            EmitCommand(RenderCommand.CreateSkillAnimation(monster.actorId,
                execution.executionId, execution.animation, execution.speed));

            BeginSkillEffects(monster, execution);
        };

        Action<long, SkillFrameEvent> frame = (executionId, entry) =>
        {
            if (monster.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero || effects.HasStatus(monster, stunStatus))
                return;

            if (entry.kind == SkillEventKind.Hit)
            {
                ApplySkillFrameEffects(monster, executionId, entry);

                skillHit?.Invoke(monster.actorId, executionId, entry.dataId);
            }
            else
                EmitCommand(RenderCommand.CreateSkillEvent(monster.actorId, executionId, entry));
        };

        Action<long, bool> ended = (executionId, interrupted) =>
        {
            EndSkillEffects(monster, executionId, interrupted);

            if (state != VirtualWorldState.Stopped)
                EmitCommand(RenderCommand.CreateSkillEnd(monster.actorId, executionId, interrupted));
        };

        monster.skillStarted += started;
        monster.skillEvent += frame;
        monster.skillEnded += ended;

        monsterUnbind.Add(monster.actorId, () =>
        {
            monster.skillStarted -= started;
            monster.skillEvent -= frame;
            monster.skillEnded -= ended;
        });
    }

    /// <summary>Install a uniquely owned tree and skill collection.</summary>
    /// <param name="value">Actor receiving a unique skill collection and input.</param>
    /// <param name="characterId">Original character configuration identity.</param>
    private void InstallMonsterAI(IActor value, int characterId)
    {
        var setting = (HomeVirtualWorldConfigure)configure;
        var candidate = setting.spawnGroups.SelectMany(group => group.candidates)
            .First(item => item.characterId == characterId);

        InstallCombatAI(value, candidate);
    }

    /// <summary>Share skill frames, navigation and behavior between invaders and defenders.</summary>
    /// <param name="value">Controlled actor.</param>
    /// <param name="candidate">Detached combat setup.</param>
    private void InstallCombatAI(IActor value, WorldSpawnCandidate candidate)
    {
        foreach (var entry in candidate.skills)
        {
            var source = entry.skill;
            value.AddSkill(new ActorSkill
            {
                ownerActorId = value.actorId,
                skillId = source.skillId,
                level = source.level,
                isEnabled = source.isEnabled,
                isPassive = source.isPassive,
                cooldown = source.cooldown,
                minDistance = source.minDistance,
                maxDistance = source.maxDistance,
                animation = source.animation,
                castCondition = source.castCondition,
                autoCast = source.autoCast,
                castMode = source.castMode,
                targetMode = source.targetMode,
                timeline = source.timeline
            });
        }

        navigation.AddAgent(value.actorId, GetActorPosition(value.actorId),
            value.GetPropertyValue((int)UnitProperty.Speed));
        BindMonsterSkillEvents(value);

        var control = new MonsterControl(this, value, candidate);
        monsterControls.Add(value.actorId, control);
        value.SetInput(new AIInput(MonsterBehavior.Create(value, control.CanAct,
            () => value.currentSkillExecution != null, control.SelectForCombat, control.InRange,
            control.Chase, control.Cast, control.Stop, control.Approach)));
    }

    /// <summary>Resolve actor-specific skill effects without player rank overrides.</summary>
    /// <param name="caster">Skill owner.</param>
    /// <param name="skillId">Original skill identity.</param>
    /// <returns>Monster-specific skill definition, or null for the player.</returns>
    private WorldSkillConfigure GetMonsterSkill(IActor caster, int skillId)
    {
        if (monsterControls.TryGetValue(caster.actorId, out var control))
            return control.candidate.skills.FirstOrDefault(value => value.skill.skillId == skillId);

        return null;
    }

    /// <summary>Publish autonomous poses after navigation advances.</summary>
    /// <param name="publish">Whether to publish poses after navigation advances.</param>
    private void UpdateMonsters(bool publish)
    {
        if (publish)
            monsterMoves.Clear();

        foreach (var control in monsterControls.Values.OrderBy(item => item.owner.actorId))
        {
            var owner = control.owner;
            if (!control.CanAct() || !(owner.input is AIInput input) || !input.agent.enabled)
            {
                control.Stop();
                owner.InterruptSkill();
            }

            if (!publish || !navigation.TryGetAgentState(owner.actorId, out var sample))
                continue;

            var previous = GetActorPosition(owner.actorId);
            var delta = sample.position - previous;
            if (delta != F64Vector3D.Zero)
                control.facing = delta;

            monsterMoves.Add(new FightInput(owner.actorId, delta.X, delta.Z));
            EmitCommand(RenderCommand.CreatePose(owner.actorId, sample.position, control.facing));
            EmitCommand(RenderCommand.CreateLocomotion(owner.actorId,
                delta == F64Vector3D.Zero ? f64.Zero : owner.GetPropertyValue((int)UnitProperty.Speed)));
        }
    }

    /// <summary>Apply direct strikes only for authored normal attack frames.</summary>
    /// <param name="caster">Attacking actor.</param>
    /// <param name="skill">Prepared monster skill.</param>
    /// <param name="executionId">Source execution of the confirmed hit.</param>
    /// <param name="entry">Authored reaction frame.</param>
    private void ApplyDirectHit(IActor caster, WorldSkillConfigure skill,
        long executionId, SkillFrameEvent entry)
    {
        if (entry.checkType != SkillAttackCheckType.Normal)
            return;

        var target = GetSkillTarget(caster);
        if (target == null)
            return;

        var origin = GetActorPosition(caster.actorId);
        var heading = caster == actor ? facing : monsterControls[caster.actorId].facing;
        IEnumerable<IActor> targets = skill.checkType == 7 ? new[] { target }
            : skill.skillType == 2 ? caster.friends.Concat(new[] { caster }) : caster.enemies;
        int remaining = Math.Max(1, skill.checkCount);
        foreach (var receiver in targets.OrderBy(value => value.actorId))
        {
            if (receiver.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
                continue;

            var delta = GetTargetPoint(origin, receiver) - origin;
            var distance = delta.X * delta.X + delta.Z * delta.Z;
            if (distance > skill.skill.maxDistance * skill.skill.maxDistance
                || skill.checkType == 7 && distance < skill.skill.minDistance * skill.skill.minDistance)
                continue;

            if ((skill.checkType == 0 || skill.checkType == 5) && skill.angle < f64.FromInt(180))
            {
                var length = f64.Sqrt(distance * (heading.X * heading.X + heading.Z * heading.Z));
                var cosine = f64.Cos(f64.DegToRad(skill.angle));
                if (length > f64.Zero && delta.X * heading.X + delta.Z * heading.Z < cosine * length)
                    continue;
            }

            ApplyDamage(caster, receiver, skill, executionId, entry);
            remaining--;
            if (remaining == 0)
                break;
        }
    }

    /// <summary>Instance-local decisions owned by one autonomous actor.</summary>
    private sealed partial class MonsterControl
    {
        /// <summary>Actor receiving this input.</summary>
        public readonly IActor owner;

        /// <summary>Last logical heading retained while stationary.</summary>
        public F64Vector3D facing;

        /// <summary>World providing navigation and effect services.</summary>
        private readonly HomeVirtualWorld world;

        /// <summary>Detached profession and skill configuration.</summary>
        public readonly WorldSpawnCandidate candidate;

        /// <summary>Whether this monster has reached a village NPC approach.</summary>
        public bool hasEnteredVillage;

        /// <summary>Selected NPC area during entry.</summary>
        private F64Vector3D? entryTarget;

        /// <summary>Position sampled at the previous entry route check.</summary>
        private F64Vector3D entryPosition;

        /// <summary>NPC whose reachable entry area is currently selected.</summary>
        private int entryNpc = -1;

        /// <summary>Selected side around the current NPC.</summary>
        private int entrySide = -1;

        /// <summary>Sides rejected after the current route stopped advancing.</summary>
        private int entryFailedSides;

        /// <summary>Retry interval for changed or blocked entry routes.</summary>
        private f64 entryRetry;

        /// <summary>Skill selected for the current engagement.</summary>
        private ActorSkill selected;

        /// <summary>Simulation seconds until the next path refresh.</summary>
        private f64 repath;

        /// <summary>Last accepted destination cell.</summary>
        private GridCell? goal;

        /// <summary>Bind one actor to its world and profession.</summary>
        /// <param name="simulation">Owning logical world.</param>
        /// <param name="actor">Controlled actor.</param>
        /// <param name="definition">Profession configuration.</param>
        public MonsterControl(HomeVirtualWorld simulation, IActor actor, WorldSpawnCandidate definition)
        {
            world = simulation;
            owner = actor;
            candidate = definition;
        }

        /// <summary>Check life and movement control restrictions.</summary>
        /// <returns>Whether the actor can perform autonomous actions.</returns>
        public bool CanAct()
        {
            return owner.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && !world.effects.HasStatus(owner, stunStatus);
        }

        /// <summary>Reach a navigable NPC area before enabling combat.</summary>
        /// <param name="deltaTime">Logical elapsed time.</param>
        /// <returns>Running until the entry area has been reached.</returns>
        public BehaviorStatus Approach(f64 deltaTime)
        {
            if (onDuty)
                return Guard(deltaTime);

            if (hasEnteredVillage)
                return BehaviorStatus.Success;

            var position = world.GetActorPosition(owner.actorId);
            if (entryTarget.HasValue && F64Vector3D.Distance(position, entryTarget.Value) <= f64.One)
            {
                hasEnteredVillage = true;
                Stop();

                return BehaviorStatus.Success;
            }

            entryRetry -= deltaTime;
            if (entryRetry > f64.Zero)
                return BehaviorStatus.Running;

            entryRetry = f64.FromInt(2);
            bool advancing = F64Vector3D.Distance(position, entryPosition) > f64.Ratio(1, 4);
            entryPosition = position;
            if (entryTarget.HasValue && advancing && world.navigation.HasDestination(owner.actorId))
                return BehaviorStatus.Running;

            var locations = ((HomeVirtualWorldConfigure)world.configure).entryPoints;
            if (entryNpc >= 0)
            {
                entryFailedSides |= 1 << entrySide;
                if (TryFindEntry(position, locations[entryNpc], entryFailedSides,
                    out var nearby, out _, out var nearbySide))
                {
                    SetEntry(entryNpc, nearbySide, nearby);

                    return BehaviorStatus.Running;
                }
            }

            int bestNpc = -1;
            int bestSide = -1;
            var bestPoint = F64Vector3D.Zero;
            var bestCost = f64.Zero;
            for (int index = 0; index < locations.Length; index++)
            {
                if (index == entryNpc || !TryFindEntry(position, locations[index], 0,
                    out var point, out var cost, out var side))
                    continue;
                if (bestNpc >= 0 && cost >= bestCost)
                    continue;

                bestNpc = index;
                bestSide = side;
                bestPoint = point;
                bestCost = cost;
            }

            if (bestNpc >= 0)
            {
                entryFailedSides = 0;
                SetEntry(bestNpc, bestSide, bestPoint);
            }
            else
            {
                entryNpc = -1;
                entrySide = -1;
                entryFailedSides = 0;
                entryTarget = null;
            }

            return BehaviorStatus.Running;
        }

        /// <summary>Choose an available skill with a legal target.</summary>
        /// <returns>Whether a skill and target were selected.</returns>
        public bool Select()
        {
            world.monsterTargets.Remove(owner.actorId);
            var entries = owner == world.actor
                ? ((HomeVirtualWorldConfigure)world.configure).skills.Values
                    .Where(value => owner.TryGetSkill(value.skill.skillId, out var learned) && learned.isEnabled)
                    .OrderBy(value => value.skill.cooldown).ThenBy(value => value.skill.skillId)
                : candidate.skills.OrderByDescending(value => value.priority)
                    .ThenBy(value => value.skill.cooldown).ThenBy(value => value.skill.skillId);
            foreach (var entry in entries)
            {
                owner.TryGetSkill(entry.skill.skillId, out var owned);
                var skill = (ActorSkill)owned;
                var weapon = owner == world.actor ? world.playerWeapon : candidate.weaponCondition;
                if (!MeetsSkillCondition(skill, weapon))
                    continue;

                if (!skill.autoCast || skill.targetMode == SkillTargetMode.Point
                    || !skill.isEnabled || skill.isPassive || skill.timeline == null
                    || skill.remainingCooldown > f64.Zero)
                    continue;

                IEnumerable<IActor> targets = owner.enemies;
                if (entry.targetType == 0)
                    targets = new[] { owner };
                else if (entry.targetType == 5 || entry.targetType == 9)
                    targets = owner.friends.Concat(new[] { owner });
                else if (entry.targetType == 10)
                    targets = owner.enemies.Concat(owner.friends).Concat(new[] { owner });

                bool patient = entry.targetType == 9;
                var target = targets.Where(value => world.TryFindActor(value.actorId, out var current)
                        && ReferenceEquals(current, value) && value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero)
                    .Where(value => world.IsWithinDetection(owner, value))
                    .Where(value => !patient || value.GetPropertyValue((int)UnitProperty.Hp)
                        < value.GetPropertyValue((int)UnitProperty.MaxHp))
                    .OrderByDescending(value => value == attacker)
                    .ThenBy(value => patient ? value.GetPropertyValue((int)UnitProperty.Hp)
                        : entry.targetType == 4 ? -Distance(value) : Distance(value))
                    .ThenBy(value => value.actorId).FirstOrDefault();
                if (target == null)
                    continue;

                selected = skill;
                world.monsterTargets[owner.actorId] = target;

                return true;
            }

            return false;
        }

        /// <summary>Check both minimum and maximum casting distance.</summary>
        /// <returns>Whether the selected target is inside casting range.</returns>
        public bool InRange()
        {
            var target = world.GetSkillTarget(owner);

            return target != null && Distance(target) <= selected.maxDistance * selected.maxDistance
                && Distance(target) >= selected.minDistance * selected.minDistance;
        }

        /// <summary>Approach or retreat to the selected casting range.</summary>
        /// <param name="deltaTime">Fixed simulation step.</param>
        /// <returns>Current pursuit status.</returns>
        public BehaviorStatus Chase(f64 deltaTime)
        {
            var target = world.GetSkillTarget(owner);
            if (onDuty && attacker != null && (!activeAlarm || !world.IsWithinDetection(owner, attacker)))
                return BehaviorStatus.Failure;

            if (target == null)
                return BehaviorStatus.Failure;
            if (InRange())
                return BehaviorStatus.Success;

            repath -= deltaTime;
            if (repath <= f64.Zero)
            {
                repath = f64.Max(candidate?.thinkTime ?? f64.Ratio(1, 5), f64.Ratio(1, 5));
                var destination = world.GetActorPosition(target.actorId);
                if (target is BuildingActor building
                    && !world.TryGetBuildingApproach(owner, building,
                        selected.minDistance, selected.maxDistance, out destination))
                    return BehaviorStatus.Failure;
                if (!(target is BuildingActor) && Distance(target) < selected.minDistance * selected.minDistance)
                {
                    var away = world.GetActorPosition(owner.actorId) - destination;
                    var length = f64.Sqrt(away.X * away.X + away.Z * away.Z);
                    if (length == f64.Zero)
                        away = new F64Vector3D(f64.One, f64.Zero, f64.Zero);
                    else
                        away = new F64Vector3D(away.X / length, f64.Zero, away.Z / length);

                    var range = (selected.minDistance + selected.maxDistance) / f64.FromInt(2);
                    destination = new F64Vector3D(destination.X + away.X * range,
                        destination.Y, destination.Z + away.Z * range);
                }

                if (!world.navigation.TryWorldToCell(destination, out var cell))
                    return BehaviorStatus.Failure;

                bool changed = !goal.HasValue || goal.Value.x != cell.x || goal.Value.z != cell.z;
                if (changed || !world.navigation.HasDestination(owner.actorId))
                {
                    if (!world.navigation.TrySetDestination(owner.actorId, cell))
                        return BehaviorStatus.Failure;

                    goal = cell;
                }
            }

            return BehaviorStatus.Running;
        }

        /// <summary>Stop movement and begin the selected logical skill.</summary>
        /// <returns>Whether the skill began successfully.</returns>
        public BehaviorStatus Cast()
        {
            Stop();
            if (!InRange() || world.effects.HasStatus(owner, silenceStatus))
                return BehaviorStatus.Failure;

            var weapon = owner == world.actor ? world.playerWeapon : candidate.weaponCondition;
            if (!selected.autoCast || selected.targetMode == SkillTargetMode.Point
                || !MeetsSkillCondition(selected, weapon))
                return BehaviorStatus.Failure;

            facing = world.GetTargetPoint(world.GetActorPosition(owner.actorId), world.GetSkillTarget(owner))
                - world.GetActorPosition(owner.actorId);
            world.EmitCommand(RenderCommand.CreatePose(owner.actorId, world.GetActorPosition(owner.actorId), facing));
            if (owner == world.actor)
            {
                world.facing = facing;

                return world.TryCastSkill(selected.skillId) == SkillCastResult.Accepted
                    ? BehaviorStatus.Success : BehaviorStatus.Failure;
            }

            return world.StartCombatSkill(owner, selected)
                ? BehaviorStatus.Success : BehaviorStatus.Failure;
        }

        /// <summary>Cancel the active navigation route.</summary>
        public void Stop()
        {
            if (!world.charges.ContainsKey(owner.actorId) && world.navigation != null
                && world.navigation.TryGetAgentState(owner.actorId, out _))
                world.navigation.StopAgentImmediately(owner.actorId);
        }

        /// <summary>Find the lowest-cost free route into one NPC's surrounding area.</summary>
        /// <param name="position">Current logical position.</param>
        /// <param name="location">Configured NPC position.</param>
        /// <param name="excluded">Sides rejected by a stalled route.</param>
        /// <param name="point">Selected reachable destination.</param>
        /// <param name="cost">Actual grid route cost.</param>
        /// <param name="side">Selected side index.</param>
        /// <returns>Whether a free reachable destination exists.</returns>
        private bool TryFindEntry(F64Vector3D position, F64Vector3D location, int excluded,
            out F64Vector3D point, out f64 cost, out int side)
        {
            point = F64Vector3D.Zero;
            cost = f64.Zero;
            side = -1;
            for (int direction = 0; direction < 8; direction++)
            {
                if ((excluded & (1 << direction)) != 0)
                    continue;

                int cell = direction < 4 ? direction : direction + 1;
                var destination = location + new F64Vector3D(f64.FromInt((cell % 3 - 1) * 2),
                    f64.Zero, f64.FromInt((cell / 3 - 1) * 2));
                int reservation = int.MinValue + owner.actorId;
                if (!world.navigation.TryAddAgent(reservation, destination, f64.One))
                    continue;

                world.navigation.RemoveAgent(reservation);
                if (!world.navigation.TryFindPath(position, destination, out var path))
                    continue;
                if (side >= 0 && path.cost >= cost)
                    continue;

                point = destination;
                cost = path.cost;
                side = direction;
            }

            return side >= 0;
        }

        /// <summary>Keep one entry route until arrival or measured lack of progress.</summary>
        /// <param name="npc">Configured NPC index.</param>
        /// <param name="side">Selected approach side.</param>
        /// <param name="point">Validated destination.</param>
        /// <returns>Whether navigation accepted the route.</returns>
        private bool SetEntry(int npc, int side, F64Vector3D point)
        {
            if (!world.navigation.TrySetDestination(owner.actorId, point))
                return false;

            entryNpc = npc;
            entrySide = side;
            entryTarget = point;

            return true;
        }

        /// <summary>Compute squared planar distance to a live target.</summary>
        /// <param name="target">Live target actor.</param>
        /// <returns>Squared planar distance.</returns>
        private f64 Distance(IActor target)
        {
            var origin = world.GetActorPosition(owner.actorId);
            var delta = world.GetTargetPoint(origin, target) - origin;

            return delta.X * delta.X + delta.Z * delta.Z;
        }

    }
}
