using System;
using Oathx.Behavior;
using Oathx.Pathfinder;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Actor-specific AI targets and logical skill presentation.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Resolve the leader's active opponent during a completed step.</summary>
    public IActor GetOpponent(int attacker, out int characterId)
    {
        characterId = 0;

        if (actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return null;

        if (!monsterTargets.TryGetValue(actor.actorId, out var target) && attacker != 0)
            TryFindActor(attacker, out target);

        if (target == null || target.campId == actor.campId
            || target.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || !monsterControls.TryGetValue(target.actorId, out var control))
            return null;

        characterId = control.candidate.characterId;

        return target;
    }

    /// <summary>Scratch destinations shared by sequential AI decisions on the simulation thread.</summary>
    private readonly List<F64Vector3D> entryCandidates = new List<F64Vector3D>(64);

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

    /// <summary>Resolve the deployed actor even when the hero was already dead at login.</summary>
    /// <param name="hero">Roster identity.</param>
    /// <param name="member">Deployed actor identity.</param>
    /// <returns>Whether the roster member is present in this world.</returns>
    internal bool MemberId(int hero, out int member)
    {
        member = actorId;

        return hero == villageChief || defenders.TryGetValue(hero, out member);
    }

    /// <summary>Check the short segment between speakers against the village obstacle grid.</summary>
    /// <param name="target">Speaker position.</param>
    /// <returns>Whether the segment is unobstructed.</returns>
    internal bool HasConversationSight(F64Vector3D target)
    {
        var delta = target - position;
        var distance = F64Vector3D.Distance(position, target);
        var step = map.cellSize * f64.Ratio(1, 2);
        for (var along = step; along < distance; along += step)
        {
            if (navigation.IsBlocked(position + delta * (along / distance)))
                return false;
        }

        return true;
    }

    /// <summary>Give a recovered defender a mailbox destination before normal patrol resumes.</summary>
    internal bool DeliverRequest(int heroId, F64Vector3D mailbox, f64 radius, out F64Vector3D point, out bool direct)
    {
        point = F64Vector3D.Zero;
        direct = false;
        if (!TryGetDefender(heroId, out var sender))
            return false;

        var control = monsterControls[sender.actorId];
        if (control.aftercare || !control.onDuty)
            return false;

        point = GetActorPosition(sender.actorId);
        direct = F64Vector3D.Distance(point, position) <= radius;
        if (!direct && F64Vector3D.Distance(point, mailbox) > map.cellSize)
        {
            control.firstPost = mailbox;

            return false;
        }

        control.firstPost = null;

        return true;
    }

    private readonly List<HeroDeath> deaths = new();
    private HeroDeath requestedRevival;
    private F64Vector3D revivalPoint;

    /// <summary>Record the actual lethal hit before the actor and its buffs are cleared.</summary>
    private void RecordDeath(IActor hero, int source, int skill, int damage, bool starvation)
    {
        if (source == 0)
            source = f64.CeilToInt(Stat(hero, UnitProperty.Murderer));

        bool attacked = monsters.TryGetValue(source, out int killer);
        var at = GetActorPosition(hero.actorId);
        var time = clock.time;
        deaths.Insert(0, new HeroDeath
        {
            heroId = hero == actor ? villageChief : monsterControls[hero.actorId].rosterId,
            stamp = clock.elapsedSeconds.Raw,
            cause = starvation ? "Hunger" : attacked ? "Combat" : "Other",
            killer = killer,
            damage = damage,
            skill = skill,
            minute = time.totalMinutes,
            day = time.day,
            month = time.month,
            year = time.year,
            x = at.X.Float,
            z = at.Z.Float
        });
        eventRevision++;
    }

    /// <summary>Resolve a walkable return point before requesting any materials.</summary>
    internal bool PrepareRevival(HeroDeath selected, F64Vector3D site)
    {
        if (requestedRevival != null)
            return false;

        var death = deaths.Find(item => !item.revived && item.heroId == selected.heroId && item.stamp == selected.stamp);
        if (death == null || !MemberId(selected.heroId, out int member) || !deadActors.Contains(member))
            return false;

        var occupied = new List<F64Vector3D> { site };
        foreach (int id in defenders.Values.Prepend(actorId))
        {
            if (!deadActors.Contains(id))
                occupied.Add(GetActorPosition(id));
        }

        var inward = spawn - site;
        var distance = F64Vector3D.Distance(site, spawn);
        var offset = distance > f64.Zero ? f64.Ratio(5, 2) / distance : f64.Zero;
        var approach = new F64Vector3D(site.X + inward.X * offset, site.Y, site.Z + inward.Z * offset);
        if (!TryReserveMonsterSpawn(int.MinValue, approach, out revivalPoint, occupied, spawn,
            MemberRadius(FindActor(member))))
            return false;

        navigation.RemoveAgent(int.MinValue);
        requestedRevival = death.Copy();
        eventRevision++;

        return true;
    }

    /// <summary>Restore only the selected casualty after the local server commits payment.</summary>
    /// <param name="result">Committed revival receipt.</param>
    /// <param name="rebirthDuration">Duration of the equipped get-up motion.</param>
    /// <returns>Whether the selected casualty was restored.</returns>
    internal bool ApplyRevival(RevivalResult result, f64 rebirthDuration)
    {
        var request = requestedRevival;
        if (request == null || request.heroId != result.death.heroId || request.stamp != result.death.stamp)
            return false;

        requestedRevival = null;
        if (!string.IsNullOrEmpty(result.error) || !MemberId(request.heroId, out int id) || !deadActors.Remove(id))
            return false;

        var death = deaths.Find(item => item.heroId == request.heroId && item.stamp == request.stamp);
        death.revived = true;
        foreach (var old in deaths.Where(item => item.revived).Skip(30).ToArray())
            deaths.Remove(old);

        foreach (var cost in result.spent)
        {
            var item = kitchen.BagProduct(cost.id);
            if (item != null)
                StorePortion(item.id, -(int)cost.number);
        }

        var rule = RevivalRules.For(death);
        var hero = FindActor(id);
        if (!TryReserveMonsterSpawn(int.MinValue, revivalPoint, out var landing, bodyRadius: MemberRadius(hero)))
            throw new InvalidOperationException("No free revival position.");

        navigation.RemoveAgent(int.MinValue);
        ResetMember(hero);
        var maxHp = Stat(hero, UnitProperty.MaxHp);
        var hp = rule.HpPercent == 100 ? maxHp : Percent(hero, rule.HpPercent, UnitProperty.MaxHp);
        hero.SetPropertyBaseValue((int)UnitProperty.Hp, hp);
        hero.SetPropertyBaseValue((int)BattlePower.Rage, f64.Zero);
        hero.SetPropertyBaseValue((int)BattlePower.Energy, f64.FromInt(100));
        hero.SetPropertyBaseValue((int)UnitProperty.Mp, Stat(hero, UnitProperty.MaxMp));
        var food = nutrition[death.heroId];
        if (rule.Satiety > 0)
            food.Restore(rule.Satiety);

        hero.PlayRebirth(rebirthDuration);
        EmitCommand(RenderCommand.CreateRevive(id));
        PlaceMember(hero, landing);
        RefreshFoodBonus(hero, food);
        EmitCommand(RenderCommand.CreateHealth(id, hp, maxHp));
        if (hero != actor && rule.Aftercare != 0)
        {
            var setting = (PartyVirtualWorldConfigure)configure;
            var random = new BattleDamageRandom(unchecked((uint)(clock.elapsedSeconds.Raw >> 12) ^ (uint)id * 2654435761u));
            bool surgery = !SpringAvailable() || ClinicAvailable() && random.Next(1, 100) <= setting.heroSurgeryPercent;
            monsterControls[id].BeginAftercare(surgery);
        }

        eventRevision++;

        return true;
    }

    /// <summary>Restore only fallen party members from the last Home checkpoint.</summary>
    /// <param name="heroId">Persistent hero identity.</param>
    /// <param name="member">Newly deployed actor.</param>
    private void RestoreCasualty(int heroId, IActor member)
    {
        var saved = ((PartyVirtualWorldConfigure)configure).checkpoint;
        if (saved != null && saved.fallenHeroes.Contains(heroId))
        {
            member.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Zero);
            PublishDeath(member, restoring: true);
        }
    }

    /// <summary>Deploy an ally near its recruitment site without adding it to the invasion checkpoint.</summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <param name="candidate">Character template with the recruit's own attributes and skills.</param>
    /// <param name="site">Preferred walkable spawn location.</param>
    /// <param name="joining">Keep the position already occupied by a rescued guest.</param>
    /// <param name="firstPost">Optional first assignment for a newly recruited defender.</param>
    /// <param name="recruitId">Story identity of the recruited hero.</param>
    /// <returns>Whether a new ally joined the battle.</returns>
    public bool DeployDefender(int heroId, WorldSpawnCandidate candidate, F64Vector3D site, bool joining = false,
        F64Vector3D? firstPost = null, int recruitId = 0)
    {
        if (WasDeployed(heroId))
            return false;

        var saved = ((PartyVirtualWorldConfigure)configure).checkpoint;
        var recovery = saved?.recoveries.Find(item => item.heroId == heroId);
        var post = site;
        var occupied = new List<F64Vector3D> { position };
        foreach (int id in defenders.Values)
        {
            if (TryFindActor(id, out _))
                occupied.Add(GetActorPosition(id));
        }

        if (recovery != null)
            post = F64Vector3D.FromRaw(recovery.xRaw, 0, recovery.zRaw);
        else if (!joining)
        {
            occupied.Add(site);
            var outward = site - position;
            var length = f64.Sqrt(outward.X * outward.X + outward.Z * outward.Z);
            var offset = length > f64.Zero ? f64.FromInt(4) / length : f64.Zero;
            post = new F64Vector3D(site.X + outward.X * offset, site.Y, site.Z + outward.Z * offset);
        }

        if (!TryReserveMonsterSpawn(int.MinValue, post, out var point, occupied, bodyRadius: candidate.bodyRadius))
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

        InstallPower(defender);
        InstallCombatAI(defender, candidate);
        navigation.SetPassingGroup(defender.actorId, campId);
        monsterControls[defender.actorId].hasEnteredVillage = true;
        monsterControls[defender.actorId].isDefender = true;
        monsterControls[defender.actorId].rosterId = heroId;
        monsterControls[defender.actorId].firstPost = firstPost;
        if (saved != null && saved.meals.TryGetValue(heroId, out long meal))
            monsterControls[defender.actorId].lastMeal = meal;

        defenders.Add(heroId, defender.actorId);
        if (recruitId > 0)
            recruitedActors[recruitId] = defender.actorId;

        RestoreCasualty(heroId, defender);
        if (kitchen != null)
            RestoreNutrition(heroId, defender, candidate.satietyMax);

        if (recovery != null)
        {
            var hp = f64.Min(f64.FromRaw(recovery.hpRaw), Stat(defender, UnitProperty.MaxHp));
            defender.SetPropertyBaseValue((int)UnitProperty.Hp, hp);
            monsterControls[defender.actorId].BeginAftercare(recovery.surgery || !SpringAvailable(), recovery.ticks);
        }


        return true;
    }

    /// <summary>Reserve a deterministic nearby cell before mutating actors or spawn randomness.</summary>
    /// <param name="reservationId">Temporary navigation identity.</param>
    /// <param name="requested">Authored or saved position.</param>
    /// <param name="point">Reserved walkable cell center.</param>
    /// <param name="occupied">Keep recruits clear of the NPC, player and other defenders.</param>
    /// <param name="reachableFrom">Require a path from this point when placing revived heroes.</param>
    /// <returns>Whether a free cell was reserved within thirty-two cells.</returns>
    private bool TryReserveMonsterSpawn(int reservationId, F64Vector3D requested, out F64Vector3D point,
        List<F64Vector3D> occupied = null, F64Vector3D? reachableFrom = null, f64 bodyRadius = default)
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

                    if (!navigation.CanStand(reservationId, origin.x + x, origin.z + z, bodyRadius)
                        || !navigation.TryAddAgent(reservationId, origin.x + x, origin.z + z, f64.One, bodyRadius))
                        continue;

                    navigation.TryGetAgentState(reservationId, out var state);
                    bool crowded = occupied != null && occupied.Any(other =>
                        F64Vector3D.Distance(state.position, other) < f64.Ratio(3, 2));

                    if (crowded || (reachableFrom.HasValue && !navigation.TryFindPath(reachableFrom.Value, state.position, out _)))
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
    /// <param name="skill">Optional skill with its own engagement range.</param>
    /// <returns>Whether the candidate is inside this actor's detection area.</returns>
    private bool IsWithinDetection(IActor source, IActor target, ActorSkill skill = null)
    {
        if (!CanEngage(source, target))
            return false;

        if (source != actor && source.campId != target.campId
            && monsterControls[source.actorId].BeyondLeash(target))
            return false;

        var radius = source == actor ? ((PartyVirtualWorldConfigure)configure).detectionRadius
            : monsterControls[source.actorId].candidate.detectionRadius;
        if (skill?.skillId == chargeSkillId || skill?.skillId == interveneId)
            radius = f64.Max(radius, AttackRange(source, skill));

        var origin = GetActorPosition(source.actorId);
        var offset = GetTargetPoint(origin, target) - origin;

        return offset.X * offset.X + offset.Z * offset.Z <= radius * radius;
    }

    /// <summary>Keep combat stance independent from steering and from the AI's temporary target.</summary>
    internal bool chiefInRange { get; private set; }

    /// <summary>Use the chief's configured detection radius even while manual movement suspends AI.</summary>
    private bool HasNearbyEnemy()
    {
        if (Stat(actor, UnitProperty.Hp) <= f64.Zero)
            return false;

        for (int i = 0; i < actor.enemies.Count; i++)
        {
            var enemy = actor.enemies[i];
            if (Stat(enemy, UnitProperty.Hp) > f64.Zero
                && (IsWithinDetection(actor, enemy) || IsRescueTarget(enemy, out _)))
                return true;
        }

        return false;
    }

    /// <summary>Read the target selected by AI, retaining manual untargeted casting.</summary>
    /// <param name="caster">Skill owner.</param>
    /// <param name="selected">Pending skill before its execution starts.</param>
    /// <returns>Selected live target.</returns>
    private IActor GetSkillTarget(IActor caster, ActorSkill selected = null)
    {
        var definition = caster.currentSkillExecution == null ? null
            : GetCombatSkill(caster, caster.currentSkillExecution.skillId);
        if (definition?.targetType == 0)
            return caster;

        if (monsterTargets.TryGetValue(caster.actorId, out var target)
            && !(definition?.skillType == 2 && target is BuildingActor))
        {
            if (!TryFindActor(target.actorId, out var current) || current != target || Stat(target, UnitProperty.Hp) <= f64.Zero)
                return null;

            var skill = selected ?? definition?.skill;
            if (skill != null && HolySpell(skill.skillId))
                return target is MasterActor && target.campId == caster.campId
                    && InRadius(caster, target, f64.CeilToInt(skill.maxDistance)) ? target : null;

            bool assigned = target == GetInvasionTarget(caster) || HuntDefender(caster, target);

            return assigned || IsWithinDetection(caster, target, skill) ? target : null;
        }

        IEnumerable<IActor> candidates = caster.enemies;
        if (definition?.skillType == 2)
            candidates = caster.friends.Concat(new[] { caster }).Where(value => !(value is BuildingActor));

        return candidates.Where(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && IsWithinDetection(caster, value, selected ?? definition?.skill))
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
    private void InstallMonsterAI(IActor value, int characterId, int scalePercent)
    {
        InstallCombatAI(value, MonsterTemplate(characterId), scalePercent);
    }

    /// <summary>Resolve the same body for spawn placement and movement.</summary>
    private WorldSpawnCandidate MonsterTemplate(int characterId)
    {
        var setting = (PartyVirtualWorldConfigure)configure;

        return setting.spawnGroups.SelectMany(group => group.candidates)
            .First(item => item.characterId == characterId);
    }

    /// <summary>Additional center distance allowed by the two combat footprints.</summary>
    private f64 BodyReach(IActor source, IActor target)
    {
        if (source == target)
            return f64.Zero;

        var radius = navigation.GetBodyRadius(source.actorId);

        return target is BuildingActor ? radius : radius + navigation.GetBodyRadius(target.actorId);
    }

    /// <summary>Planar gap between bodies. Building points already lie on the perimeter.</summary>
    private f64 BodyDistance(IActor source, IActor target)
    {
        var origin = GetActorPosition(source.actorId);
        var delta = GetTargetPoint(origin, target) - origin;

        return f64.Max(f64.Zero, f64.Sqrt(delta.X * delta.X + delta.Z * delta.Z) - BodyReach(source, target));
    }

    /// <summary>Share skill frames, navigation and behavior between invaders and defenders.</summary>
    /// <param name="value">Controlled actor.</param>
    /// <param name="candidate">Detached combat setup.</param>
    private void InstallCombatAI(IActor value, WorldSpawnCandidate candidate, int scalePercent = 100)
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
            value.GetPropertyValue((int)UnitProperty.Speed), candidate.bodyRadius * f64.Ratio(scalePercent, 100));
        navigation.SetCrowdWeight(value.actorId, 1);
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

        int rank = 0;
        foreach (var control in monsterControls.Values.OrderBy(item => item.owner.actorId))
        {
            var owner = control.owner;
            bool canAct = control.CanAct();
            if (!publish && navigation.TryGetAgentState(owner.actorId, out _))
                navigation.SetCrowdWeight(owner.actorId,
                    canAct && !owner.isReacting && owner.currentSkillExecution == null ? 1 : 2);

            if (!canAct || !(owner.input is AIInput input) || !input.agent.enabled)
            {
                control.Stop();
                control.patrolRequested = false;
                if (owner.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
                    control.Sheath();

                owner.InterruptSkill();
            }
            else if (!publish && control.patrolRequested && control.onDuty)
            {
                navigation.SetAgentSpeed(owner.actorId, walkSpeed);
                if (control.route != null)
                    control.March(0);
                else
                {
                    if (rank == 0)
                        RecordPatrol(owner.actorId);

                    control.March(rank++);
                }
            }

            if (!publish || !navigation.TryGetAgentState(owner.actorId, out var sample))
                continue;

            bool walking = control.patrolRequested;
            if (walking)
            {
                control.patrolRequested = false;
                talentSpeeds.TryGetValue(owner.actorId, out int ratio);
                SetTalentSpeed(owner.actorId, ratio);
            }

            var previous = GetActorPosition(owner.actorId);
            var delta = sample.position - previous;
            if (!sample.separated && delta != F64Vector3D.Zero)
                control.facing = delta;

            monsterMoves.Add(new FightInput(owner.actorId, delta.X, delta.Z));
            EmitCommand(RenderCommand.CreatePose(owner.actorId, sample.position, control.facing));
            var speed = walking ? walkSpeed : owner.GetPropertyValue((int)UnitProperty.Speed);
            PublishLocomotion(owner.actorId, sample.separated || delta == F64Vector3D.Zero ? f64.Zero : speed, walking);
        }

        if (!publish && rank == 0)
            patrolLeader = 0;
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

        // Attack3 has multiple impact frames. Resolve the finisher once per cast.
        if (skill.skill.skillId == eviscerate && (!training.TryGetValue(caster.actorId, out var finisher)
            || finisher.combo == 0 || !finisher.First(eviscerate, executionId)))
            return;

        var target = GetSkillTarget(caster);
        if (target == null)
            return;

        var origin = GetActorPosition(caster.actorId);
        var heading = caster == actor ? facing : monsterControls[caster.actorId].facing;
        IEnumerable<IActor> targets = skill.checkType == 7 || GetInvasionTarget(caster) != null
            ? new[] { target }
            : skill.skillType == 2 ? caster.friends.Concat(new[] { caster }) : caster.enemies;
        int remaining = Math.Max(1, skill.checkCount);
        if (training.TryGetValue(caster.actorId, out var talents))
        {
            if (skill.skill.skillId == 13003)
                remaining += talents[23105];
            if (skill.skill.skillId == 11002 && talents[20110] > 0)
                remaining = Math.Max(3, remaining);
            if (skill.skill.skillId == 12005 && talents[24215] > 0)
                remaining = Math.Max(3, remaining);
        }
        if (skill.skill.skillId == 14003 && talents?[21207] > 0 && talents.First(14003, executionId))
        {
            BeginStorm(caster, target, skill, executionId, entry);

            return;
        }

        var range = AttackRange(caster, skill.skill);
        int hits = 0;
        var swept = skill.skill.skillId == 11002 && talents?[20110] > 0 ? new List<IActor>() : null;

        foreach (var receiver in targets.OrderBy(value => value.actorId))
        {
            if (skill.skillType == 2 && receiver is BuildingActor)
                continue;

            if (receiver.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
                continue;

            var delta = GetTargetPoint(origin, receiver) - origin;
            var distance = delta.X * delta.X + delta.Z * delta.Z;
            var reach = BodyReach(caster, receiver);
            var maximum = range + reach;
            var minimum = skill.skill.minDistance + reach;
            if (distance > maximum * maximum
                || skill.checkType == 7 && skill.skill.minDistance > f64.Zero && distance < minimum * minimum)
                continue;

            if ((skill.checkType == 0 || skill.checkType == 5) && skill.angle < f64.FromInt(180))
            {
                var length = f64.Sqrt(distance * (heading.X * heading.X + heading.Z * heading.Z));
                var cosine = f64.Cos(f64.DegToRad(skill.angle));
                if (length > f64.Zero && delta.X * heading.X + delta.Z * heading.Z < cosine * length)
                    continue;
            }

            if (ApplyDamage(caster, receiver, skill, executionId, entry))
            {
                hits++;
                swept?.Add(receiver);
            }

            remaining--;
            if (remaining == 0)
                break;
        }

        if (swept != null && hits >= 3)
        {
            foreach (var unit in swept)
                Modify(caster, unit, 20110, 4, UnitProperty.Attack, -4 * talents[20110], true);
        }

        if (skill.skill.skillId == 13003 && hits >= 2 && talents?[23115] > 0 && Aura(caster, 23111) != null)
            Give(caster, caster, 23107, 6, default, 3);
    }

    /// <summary>Apply charge talents and melee reach bonuses to their respective skills.</summary>
    /// <param name="owner">Casting actor.</param>
    /// <param name="skill">Skill being evaluated.</param>
    /// <returns>Maximum casting distance in world units.</returns>
    private f64 AttackRange(IActor owner, ActorSkill skill)
    {
        if (skill.skillId == chargeSkillId && training.TryGetValue(owner.actorId, out var talents))
            return skill.maxDistance * (f64.One + f64.Ratio(talents[20003], 10));

        if ((skill.skillId / 1000 == 11 || skill.skillId / 1000 == 13) && Aura(owner, 20114) != null)
            return skill.maxDistance + f64.Ratio(training[owner.actorId][20114], 2);

        return skill.maxDistance;
    }

    /// <summary>Instance-local decisions owned by one autonomous actor.</summary>
    private sealed partial class MonsterControl
    {
        /// <summary>Actor receiving this input.</summary>
        public readonly IActor owner;

        /// <summary>Last logical heading retained while stationary.</summary>
        public F64Vector3D facing;

        /// <summary>World providing navigation and effect services.</summary>
        private readonly PartyVirtualWorld world;

        /// <summary>Detached profession and skill configuration.</summary>
        public readonly WorldSpawnCandidate candidate;

        /// <summary>Per-instance boss override for a chapter finale.</summary>
        public bool boss;

        /// <summary>Whether the invader has reached attack range, retained for checkpoint compatibility.</summary>
        public bool hasEnteredVillage;

        /// <summary>Selected NPC area during entry.</summary>
        private F64Vector3D? entryTarget;

        /// <summary>Position sampled at the previous entry route check.</summary>
        private F64Vector3D entryPosition;

        /// <summary>Squared distance at the previous check for a blocked attack position.</summary>
        private f64 entryDistance;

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
        public MonsterControl(PartyVirtualWorld simulation, IActor actor, WorldSpawnCandidate definition)
        {
            world = simulation;
            owner = actor;
            candidate = definition;
            boss = definition?.boss == true;
        }

        /// <summary>Check life and movement control restrictions.</summary>
        /// <returns>Whether the actor can perform autonomous actions.</returns>
        public bool CanAct()
        {
            return !owner.isReviving && owner.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && !world.effects.HasStatus(owner, stunStatus);
        }

        /// <summary>Remaining retreat time or cooldown before choosing another position.</summary>
        private f64 retreatRetry;

        /// <summary>True while navigating toward a safer casting position.</summary>
        private bool retreating;

        /// <summary>Return to casting range without leading the party into an idle pack.</summary>
        private bool KeepDistance(f64 deltaTime)
        {
            if (!isDefender || !candidate.rangedThreat || candidate.followRadius <= f64.Zero)
                return false;

            retreatRetry -= deltaTime;
            if (!retreating && retreatRetry > f64.Zero)
                return false;

            var limit = candidate.followRadius * f64.Ratio(1, 2);
            var origin = world.GetActorPosition(owner.actorId);
            var nearest = Clearance(origin);
            if (!retreating && nearest >= limit * limit)
            {
                retreatRetry = f64.Ratio(1, 4);

                return false;
            }

            bool urgent = owner.currentSkillExecution != null || BeyondLeash(owner)
                || owner.TryGetSkill(quickHeal, out var heal) && heal.isEnabled
                && owner.friends.Any(ally => ally is MasterActor && Stat(ally, UnitProperty.Hp) > f64.Zero
                    && Below(ally, world.policy.desperate) && Distance(ally) <= candidate.detectionRadius * candidate.detectionRadius);

            if (retreating)
            {
                if (!urgent && nearest < candidate.followRadius * candidate.followRadius * f64.Ratio(1, 2)
                    && world.navigation.HasDestination(owner.actorId) && retreatRetry > f64.Zero)
                    return true;

                Stop();
                retreating = false;
                goal = null;
                retreatRetry = f64.One;

                return false;
            }

            retreatRetry = f64.Ratio(1, 4);
            if (urgent)
                return false;

            var points = world.entryCandidates;
            points.Clear();
            var radius = ((PartyVirtualWorldConfigure)world.configure).detectionRadius;
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0)
                        continue;

                    var direction = F64Vector3D.Normalize(F64Vector3D.FromInt(x, 0, z));
                    var point = origin + direction * limit;
                    if (!world.navigation.TryWorldToCell(point, out var cell) || !world.map.IsWalkable(cell.x, cell.z))
                        continue;

                    point = world.navigation.GetCellCenter(cell.x, cell.z);
                    if (withLeader && F64Vector3D.LengthSqr(point - world.position) > radius * radius)
                        continue;

                    if (Clearance(point) > nearest + world.map.cellSize * world.map.cellSize
                        && Clearance(origin + (point - origin) * f64.Ratio(1, 2)) > nearest)
                        points.Add(point);
                }
            }

            if (points.Count == 0)
                return false;

            Stop();
            retreating = world.navigation.TryApproach(owner.actorId, points);
            retreatRetry = f64.Ratio(3, 2);

            return retreating;
        }

        /// <summary>Only engaged, living hostiles influence a retreat.</summary>
        private f64 Clearance(F64Vector3D point)
        {
            var nearest = candidate.detectionRadius * candidate.detectionRadius;
            foreach (var enemy in owner.enemies)
            {
                if (enemy is BuildingActor || Stat(enemy, UnitProperty.Hp) <= f64.Zero || !world.CanEngage(owner, enemy))
                    continue;

                var offset = point - world.GetActorPosition(enemy.actorId);
                nearest = f64.Min(nearest, F64Vector3D.LengthSqr(offset));
            }

            return nearest;
        }

        /// <summary>Only defenders patrol before combat. Invaders select their objective immediately.</summary>
        public BehaviorStatus Approach(f64 deltaTime)
        {
            if (onDuty && drawing)
                return BehaviorStatus.Running;

            if (world.TryOrder(owner, out bool moving))
                return moving ? BehaviorStatus.Running : BehaviorStatus.Success;

            if (Recover())
                return BehaviorStatus.Running;

            if (owner == world.actor)
                return BehaviorStatus.Success;

            if (world.beastOwners.TryGetValue(owner.actorId, out var master))
            {
                if (world.monsterTargets.TryGetValue(master.actorId, out var victim)
                    && Stat(victim, UnitProperty.Hp) > f64.Zero)
                    return BehaviorStatus.Success;

                entryRetry -= deltaTime;
                if (world.InRadius(owner, master, 2))
                    Stop();
                else if (entryRetry <= f64.Zero)
                {
                    entryRetry = f64.Ratio(1, 2);
                    world.navigation.TrySetDestination(owner.actorId, world.GetActorPosition(master.actorId));
                }

                return BehaviorStatus.Running;
            }

            if (KeepDistance(deltaTime) || ScoutAhead(deltaTime) || Regroup(deltaTime))
                return BehaviorStatus.Running;

            if (onDuty)
                return Guard(deltaTime);

            if (world.GetInvasionTarget(owner) != null || hasEnteredVillage || !world.monsters.ContainsKey(owner.actorId))
                return BehaviorStatus.Success;

            if (owner.enemies.Any(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && world.IsWithinDetection(owner, value)))
            {
                Stop();

                return BehaviorStatus.Success;
            }

            if (world.navigation.IsFollowingFlow(owner.actorId))
                return BehaviorStatus.Running;

            var setting = (PartyVirtualWorldConfigure)world.configure;
            if (world.TryFindActor(setting.invasionBuildingId, out var spring)
                && Distance(spring) > f64.FromInt(9) && world.navigation.TryFollowFlow(owner.actorId))
                return BehaviorStatus.Running;

            return BehaviorStatus.Success;
        }

        /// <summary>Actual HP lost to each hero during this invader's current engagement.</summary>
        private List<(IActor hero, f64 damage)> hatred;

        /// <summary>Forget the previous encounter when a guard returns to its post.</summary>
        public void ResetEncounter()
        {
            ResetGuard();
            hatred?.Clear();
            world.monsterTargets.Remove(owner.actorId);
            world.navigation.StopAgentImmediately(owner.actorId);
        }

        /// <summary>Accumulate damage independently for each invader.</summary>
        /// <param name="hero">Hero responsible for this hit.</param>
        /// <param name="damage">Health lost after mitigation and absorption.</param>
        /// <returns>Accumulated threat from this hero.</returns>
        public f64 AddHatred(IActor hero, f64 damage)
        {
            world.report?.Threat(hero.actorId, damage);
            hatred ??= new List<(IActor hero, f64 damage)>();
            for (int index = 0; index < hatred.Count; index++)
            {
                var entry = hatred[index];
                if (entry.hero == hero)
                {
                    hatred[index] = (hero, entry.damage + damage);

                    return hatred[index].damage;
                }
            }

            hatred.Add((hero, damage));

            return damage;
        }

        /// <summary>Match the leading live hero and add an attack-scaled margin.</summary>
        /// <param name="guard">Hero claiming this monster.</param>
        /// <param name="multiplier">Bonus in units of attack power.</param>
        /// <param name="ensureSwitch">Also clear the normal threat-switch threshold without forcing a target.</param>
        public void TakeLead(IActor guard, int multiplier, bool ensureSwitch = false)
        {
            var highest = f64.Zero;
            var own = f64.Zero;
            if (hatred != null)
            {
                foreach (var entry in hatred)
                {
                    if (entry.hero == guard)
                        own = entry.damage;
                    else if (Stat(entry.hero, UnitProperty.Hp) > f64.Zero && world.IsWithinDetection(owner, entry.hero))
                        highest = f64.Max(highest, entry.damage);
                }
            }

            if (ensureSwitch)
            {
                var rules = ((PartyVirtualWorldConfigure)world.configure).threatSwitch;
                bool ranged = world.monsterControls.TryGetValue(guard.actorId, out var member)
                    && member.candidate.rangedThreat;
                highest *= f64.Ratio(ranged ? rules.rangedPercent : rules.meleePercent, 100);
            }
            var bonus = f64.Max(f64.One, Stat(guard, UnitProperty.Attack)) * f64.FromInt(multiplier);
            AddHatred(guard, f64.Max(f64.Zero, highest - own) + bonus);
        }

        private f64 ThreatOf(IActor hero)
        {
            if (hatred != null && hero != null)
            {
                foreach (var entry in hatred)
                {
                    if (entry.hero == hero)
                        return entry.damage;
                }
            }

            return f64.Zero;
        }

        /// <summary>Keep untouched ambient monsters outside a party's contact-coverage rotation.</summary>
        /// <param name="camp">Party camp identity.</param>
        /// <returns>Whether a living party member has established positive threat.</returns>
        public bool HasPartyThreat(int camp)
        {
            return hatred != null && hatred.Any(entry => entry.damage > f64.Zero && entry.hero.campId == camp
                && Stat(entry.hero, UnitProperty.Hp) > f64.Zero);
        }

        /// <summary>Prioritize loose enemies before rivals approaching the tank's threat.</summary>
        /// <param name="guard">Tank whose threat is being assessed; the leader is the rescue default.</param>
        /// <returns>Loose, unstable or controlled threat priority.</returns>
        public int GuardRisk(IActor guard = null)
        {
            guard ??= world.actor;
            if (world.monsterTargets.TryGetValue(owner.actorId, out var victim)
                && victim is MasterActor && victim != guard && Stat(victim, UnitProperty.Hp) > f64.Zero)
                return 2;

            if (hatred == null)
                return 0;

            var warning = ThreatOf(guard) * f64.FromInt(world.guardPolicy.warningPercent);
            foreach (var entry in hatred)
            {
                if (entry.hero != guard && entry.damage > f64.Zero && entry.damage * f64.FromInt(100) >= warning
                    && Stat(entry.hero, UnitProperty.Hp) > f64.Zero && world.IsWithinDetection(owner, entry.hero))
                    return 1;
            }

            return 0;
        }

        /// <summary>Drop lost contacts and break equal damage by stable actor ID.</summary>
        /// <returns>The highest threat in sight or the default siege objective.</returns>
        private IActor GetPriorityTarget()
        {
            var forced = world.effects.GetHostility(owner);
            if (forced != null && forced.campId != owner.campId && Stat(forced, UnitProperty.Hp) > f64.Zero
                && world.TryFindActor(forced.actorId, out var currentGuard) && currentGuard == forced
                && world.IsWithinDetection(owner, forced))
                return forced;

            var taunt = world.Aura(owner, 20207);
            if (taunt != null && !world.IsLeader(owner) && world.TryFindActor(taunt.casterActorId, out var challenger)
                && Stat(challenger, UnitProperty.Hp) > f64.Zero && world.IsWithinDetection(owner, challenger))
                return challenger;

            if (hatred == null)
                return world.SiegeTarget(owner);

            world.monsterTargets.TryGetValue(owner.actorId, out var held);
            var retained = held is MasterActor && Stat(held, UnitProperty.Hp) > f64.Zero
                && world.TryFindActor(held.actorId, out var live) && live == held && world.IsWithinDetection(owner, held)
                ? ThreatOf(held) : f64.Zero;
            var rules = ((PartyVirtualWorldConfigure)world.configure).threatSwitch;
            IActor target = null;
            var highest = f64.Zero;
            for (int index = hatred.Count - 1; index >= 0; index--)
            {
                var entry = hatred[index];
                var hero = entry.hero;
                if (!world.TryFindActor(hero.actorId, out var current) || current != hero
                    || hero.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
                    || !world.IsWithinDetection(owner, hero))
                {
                    hatred.RemoveAt(index);

                    continue;
                }

                if (retained > f64.Zero && hero != held)
                {
                    bool ranged = world.monsterControls.TryGetValue(hero.actorId, out var member)
                        && member.candidate.rangedThreat;
                    int percent = ranged ? rules.rangedPercent : rules.meleePercent;
                    if (entry.damage * f64.FromInt(100) <= retained * f64.FromInt(percent))
                        continue;
                }

                if (target == null || entry.damage > highest
                    || entry.damage == highest && hero.actorId < target.actorId)
                {
                    target = hero;
                    highest = entry.damage;
                }
            }

            if (target != null && world.training.TryGetValue(target.actorId, out var rogue) && rogue[23207] > 0
                && target.friends.Any(x => x is MasterActor && x != target && Stat(x, UnitProperty.Hp) > f64.Zero
                    && world.InRadius(target, x, 8)) && world.Ready(rogue, 23207, 15 - 2 * rogue[23208]))
            {
                AddHatred(target, -highest * f64.Ratio(35, 100));

                return GetPriorityTarget();
            }

            return target ?? world.SiegeTarget(owner);
        }

        /// <summary>Choose an available skill with a legal target.</summary>
        /// <returns>Whether a skill and target were selected.</returns>
        public bool Select()
        {
            var objective = activeAlarm ? attacker : GetPriorityTarget();
            world.monsterTargets.TryGetValue(owner.actorId, out var previous);
            if (!world.monsters.ContainsKey(owner.actorId))
                world.monsterTargets.Remove(owner.actorId);

            if (isDefender && world.training.TryGetValue(owner.actorId, out var combat) && combat.interruptTarget != 0
                && world.TryFindActor(combat.interruptTarget, out var caster) && caster.currentSkillExecution != null)
                objective = caster;

            if (world.beastOwners.TryGetValue(owner.actorId, out var master))
                world.monsterTargets.TryGetValue(master.actorId, out objective);

            if (CanIntervene(out var rescue))
            {
                selected = rescue;
                world.monsterTargets[owner.actorId] = attacker;

                return true;
            }

            if (rescuePending && activeAlarm && world.Challenge(owner, attacker))
                rescuePending = false;

            var guardTarget = world.GuardOpponent(owner);
            if (guardTarget != null)
                objective = guardTarget;

            var entries = owner == world.actor
                ? ((PartyVirtualWorldConfigure)world.configure).skills.Values
                    .Where(value => owner.TryGetSkill(value.skill.skillId, out var learned) && learned.isEnabled)
                    .OrderByDescending(value => value.skill.skillId == chargeSkillId)
                    .ThenBy(value => value.skill.cooldown).ThenBy(value => value.skill.skillId)
                : candidate.skills.OrderByDescending(value => value.skillType == 2)
                    .ThenByDescending(value => owner is MasterActor && value.skill.skillId == chargeSkillId)
                    .ThenByDescending(value => value.priority)
                    .ThenBy(value => value.skill.cooldown).ThenBy(value => value.skill.skillId);
            IActor[] patients = null;
            foreach (var entry in entries)
            {
                if (entry.skill.skillId == interveneId || entry.skill.skillId == tauntId)
                    continue;

                if (!owner.TryGetSkill(entry.skill.skillId, out var owned) || owned is not ActorSkill skill
                    || world.SpellLocked(owner, skill.skillId))
                    continue;

                if (skill.skillId == eviscerate && (!world.training.TryGetValue(owner.actorId, out var rogue)
                    || rogue.combo < 4))
                    continue;

                var weapon = owner == world.actor ? world.playerWeapon : candidate.weaponCondition;
                if (entry.openerOnly && world.InCombat(owner))
                    continue;

                if (!MeetsSkillCondition(skill, weapon))
                    continue;

                if (!skill.autoCast || skill.targetMode == SkillTargetMode.Point
                    || !skill.isEnabled || skill.isPassive || skill.timeline == null
                    || skill.remainingCooldown > f64.Zero)
                    continue;

                if (!world.CanPay(owner, entry))
                    continue;

                if (HolySpell(skill.skillId))
                {
                    patients ??= world.Patients(owner, f64.CeilToInt(candidate?.detectionRadius ?? skill.maxDistance)).ToArray();
                    var patientTarget = world.ChoosePatient(owner, skill.skillId, patients);
                    if (patientTarget == null)
                        continue;

                    selected = skill;
                    world.monsterTargets[owner.actorId] = patientTarget;

                    return true;
                }

                if (objective != null && entry.skillType != 2)
                {
                    if (entry.targetType == 0 || entry.targetType == 5 || entry.targetType == 9)
                        continue;

                    if (TooCloseToCharge(entry, objective))
                        continue;

                    selected = skill;
                    SelectTarget(objective, previous);

                    return true;
                }

                IEnumerable<IActor> targets = owner.enemies;
                if (entry.targetType == 0)
                    targets = new[] { owner };
                else if (entry.targetType == 5 || entry.targetType == 9)
                    targets = owner.friends.Concat(new[] { owner });
                else if (entry.targetType == 10)
                    targets = owner.enemies.Concat(owner.friends).Concat(new[] { owner });

                bool patient = entry.skillType == 2 || entry.targetType == 9;
                var target = targets.Where(value => world.TryFindActor(value.actorId, out var current)
                        && ReferenceEquals(current, value) && value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero)
                    .Where(value => world.IsWithinDetection(owner, value, skill))
                    .Where(value => !patient || (!(value is BuildingActor)
                        && Stat(value, UnitProperty.Hp) < Stat(value, UnitProperty.MaxHp)))
                    .OrderBy(value => patient ? Stat(value, UnitProperty.Hp) / Stat(value, UnitProperty.MaxHp)
                        : entry.targetType == 4 ? -Distance(value) : Distance(value))
                    .ThenBy(value => value.actorId).FirstOrDefault();
                if (target == null || TooCloseToCharge(entry, target))
                    continue;

                selected = skill;
                SelectTarget(target, previous);

                return true;
            }

            return false;
        }

        private void SelectTarget(IActor target, IActor previous)
        {
            world.monsterTargets[owner.actorId] = target;
            if (target != previous && target is MasterActor && target != world.actor && world.monsters.ContainsKey(owner.actorId))
                world.guardRetryTick = 0;
        }

        /// <summary>Use a charge to close a gap, never back away to create one.</summary>
        private bool TooCloseToCharge(WorldSkillConfigure entry, IActor target)
        {
            var minimum = entry.skill.minDistance;
            if (minimum <= f64.Zero || !(owner is MasterActor))
                return false;

            var commands = entry.effects.momentarys;

            return commands.Count > 0 && commands[0].kind == BattleEffectKind.Path
                && Distance(target) < minimum * minimum;
        }

        /// <summary>Check both minimum and maximum casting distance.</summary>
        /// <returns>Whether the selected target is inside casting range.</returns>
        public bool InRange()
        {
            var target = world.GetSkillTarget(owner, selected);

            if (target == null)
                return false;

            var gap = world.BodyDistance(owner, target);

            return gap <= world.AttackRange(owner, selected) && gap >= selected.minDistance;
        }

        /// <summary>Approach or retreat to the selected casting range.</summary>
        /// <param name="deltaTime">Fixed simulation step.</param>
        /// <returns>Current pursuit status.</returns>
        public BehaviorStatus Chase(f64 deltaTime)
        {
            if (NeedsRecovery() || BeyondLeash(owner))
                return BehaviorStatus.Failure;

            var target = world.GetSkillTarget(owner, selected);
            bool intercept = world.training.TryGetValue(owner.actorId, out var state) && state.interruptTarget == target?.actorId;
            if (!intercept && onDuty && attacker != null && target?.campId != owner.campId
                && (!activeAlarm || target != attacker || !world.IsWithinDetection(owner, attacker, selected)))
                return BehaviorStatus.Failure;

            if ((hatred != null || target is BuildingActor)
                && GetPriorityTarget() is IActor priority && priority != target)
            {
                repath = f64.Zero;
                entryDistance = f64.Zero;
                goal = null;

                return BehaviorStatus.Failure;
            }

            if (target == null)
                return BehaviorStatus.Failure;

            if (target.campId != owner.campId && world.InCombat(owner))
            {
                world.Engage(owner);
                if (world.GetCombatSkill(owner, selected.skillId).openerOnly)
                {
                    Stop();

                    return BehaviorStatus.Failure;
                }
            }

            if (InRange())
                return BehaviorStatus.Success;

            if (selected.minDistance > f64.Zero && TooCloseToCharge(world.GetCombatSkill(owner, selected.skillId), target))
            {
                Stop();

                return BehaviorStatus.Failure;
            }

            repath -= deltaTime;
            if (repath <= f64.Zero)
            {
                repath = f64.Max(candidate?.thinkTime ?? f64.Ratio(1, 5), f64.Ratio(1, 5));
                if (target == world.invasionTarget)
                {
                    repath = f64.One;
                    var position = world.GetActorPosition(owner.actorId);
                    bool moving = F64Vector3D.Distance(position, entryPosition) > f64.Ratio(1, 4);
                    entryPosition = position;
                    if (world.navigation.HasDestination(owner.actorId))
                    {
                        var approach = selected.maxDistance + world.map.cellSize * f64.FromInt(4);
                        if (Distance(target) <= approach * approach)
                        {
                            var previous = entryDistance;
                            entryDistance = Distance(target);
                            if (previous > f64.Zero && entryDistance >= previous)
                            {
                                world.navigation.StopAgentImmediately(owner.actorId);
                                world.CollectAttackPositions(owner, world.invasionTarget, selected.minDistance, selected.maxDistance);
                                if (world.navigation.TryApproach(owner.actorId, world.entryCandidates))
                                    return BehaviorStatus.Running;
                            }
                        }

                        if (moving || world.navigation.IsFollowingFlow(owner.actorId))
                            return BehaviorStatus.Running;
                    }
                    else if (selected.maxDistance >= f64.FromInt(2)
                        && Distance(target) > selected.maxDistance * selected.maxDistance
                        && world.navigation.TryFollowFlow(owner.actorId))
                    {
                        goal = null;

                        return BehaviorStatus.Running;
                    }
                }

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

                    var range = (selected.minDistance + selected.maxDistance) / f64.FromInt(2)
                        + world.BodyReach(owner, target);
                    destination = new F64Vector3D(destination.X + away.X * range,
                        destination.Y, destination.Z + away.Z * range);
                }

                if (!world.navigation.TryWorldToCell(destination, out var cell))
                    return BehaviorStatus.Failure;

                bool changed = !goal.HasValue || goal.Value.x != cell.x || goal.Value.z != cell.z;
                bool needsRoute = changed || !world.navigation.HasDestination(owner.actorId);
                if (owner is MasterActor)
                {
                    var position = world.GetActorPosition(owner.actorId);
                    bool stalled = F64Vector3D.Distance(position, entryPosition) < world.map.cellSize * f64.Ratio(1, 4);
                    entryPosition = position;

                    if (stalled)
                        needsRoute = true;
                }

                if (needsRoute)
                {
                    bool rogue = isDefender && candidate.power == BattlePower.Energy && target is not BuildingActor
                        && selected.minDistance == f64.Zero && target.campId != owner.campId;
                    if (!TryMeleePosition(target, cell, rogue)
                        && !world.navigation.TrySetDestination(owner.actorId, cell))
                        return BehaviorStatus.Failure;

                    goal = cell;
                    if (activeAlarm && target == attacker)
                        world.BeginRescue(owner, target);
                }
            }

            return BehaviorStatus.Running;
        }

        /// <summary>Route a melee hero to a reachable attack cell around the occupied target.</summary>
        private bool TryMeleePosition(IActor target, GridCell cell, bool rogue)
        {
            if (target is BuildingActor || selected.minDistance > f64.Zero)
                return false;

            var range = world.AttackRange(owner, selected);
            if (range > world.map.cellSize * f64.FromInt(3) && !rogue)
                return false;

            range = f64.Min(range, world.map.cellSize * f64.FromInt(3)) + world.BodyReach(owner, target);
            int radius = f64.CeilToInt(range / world.map.cellSize);
            var center = world.GetActorPosition(target.actorId);
            var tank = world.position - center;
            bool flank = rogue && F64Vector3D.Length(tank) <= range + world.map.cellSize
                && !world.deadActors.Contains(world.actorId);
            if (flank && TryAttackSide(cell, center, radius, range, tank))
                return true;

            return TryAttackSide(cell, center, radius, range, F64Vector3D.Zero);
        }

        /// <summary>Prefer the open half of the target, then allow any reachable attack cell.</summary>
        private bool TryAttackSide(GridCell cell, F64Vector3D center, int radius, f64 range, F64Vector3D tank)
        {
            var points = world.entryCandidates;
            points.Clear();

            for (int z = cell.z - radius; z <= cell.z + radius; z++)
            {
                for (int x = cell.x - radius; x <= cell.x + radius; x++)
                {
                    if ((x == cell.x && z == cell.z) || !world.map.IsWalkable(x, z))
                        continue;

                    var point = world.navigation.GetCellCenter(x, z);
                    var delta = point - center;
                    if (F64Vector3D.Dot(delta, delta) > range * range
                        || !world.navigation.CanStand(owner.actorId, x, z, world.navigation.GetBodyRadius(owner.actorId)))
                        continue;

                    if (F64Vector3D.Dot(tank, delta) > f64.Zero)
                        continue;

                    points.Add(point);
                }
            }

            return world.navigation.TryApproach(owner.actorId, points);
        }

        /// <summary>Stop movement and begin the selected logical skill.</summary>
        /// <returns>Whether the skill began successfully.</returns>
        public BehaviorStatus Cast()
        {
            if (!owner.attackWindowOpen)
                return BehaviorStatus.Failure;

            Stop();
            if (world.GetCombatSkill(owner, selected.skillId).openerOnly && world.InCombat(owner))
                return BehaviorStatus.Failure;

            if (NeedsRecovery() || BeyondLeash(owner) || !InRange() || world.effects.HasStatus(owner, silenceStatus))
                return BehaviorStatus.Failure;

            var weapon = owner == world.actor ? world.playerWeapon : candidate.weaponCondition;
            if (!selected.autoCast || selected.targetMode == SkillTargetMode.Point
                || !MeetsSkillCondition(selected, weapon))
                return BehaviorStatus.Failure;

            if (world.monsters.ContainsKey(owner.actorId))
                hasEnteredVillage = true;

            // Navigation has advanced, but VirtualWorld commits positions after actor updates.
            world.navigation.TryGetAgentState(owner.actorId, out var sample);
            facing = world.GetTargetPoint(sample.position, world.GetSkillTarget(owner, selected)) - sample.position;
            world.EmitCommand(RenderCommand.CreatePose(owner.actorId, sample.position, facing));

            if (owner == world.actor)
            {
                world.facing = facing;

                return world.TryCastSkill(selected.skillId) == SkillCastResult.Accepted
                    ? BehaviorStatus.Success : BehaviorStatus.Failure;
            }

            if (selected.skillId == interveneId && !CanIntervene(out _))
                return BehaviorStatus.Failure;

            if (isDefender && (HolySpell(selected.skillId) || world.PowerOf(owner) == BattlePower.Energy)
                && !world.CanPay(owner, world.GetCombatSkill(owner, selected.skillId)))
                return BehaviorStatus.Failure;

            if (!world.StartCombatSkill(owner, selected))
                return BehaviorStatus.Failure;

            if (selected.skillId == interveneId)
                rescuePending = false;

            return BehaviorStatus.Success;
        }

        /// <summary>Cancel the active navigation route.</summary>
        public void Stop()
        {
            if (!world.charges.ContainsKey(owner.actorId) && world.navigation != null
                && world.navigation.TryGetAgentState(owner.actorId, out _))
                world.navigation.StopAgentImmediately(owner.actorId);
        }

        /// <summary>Find a free patrol or defense position beside a village NPC.</summary>
        /// <param name="position">Current position of the moving actor.</param>
        /// <param name="location">Center of the approach area.</param>
        /// <param name="point">Reachable free approach point.</param>
        /// <param name="spacing">Offset in world units from the center.</param>
        /// <returns>Whether a free approach exists.</returns>
        private bool TryFindEntry(F64Vector3D position, F64Vector3D location, out F64Vector3D point, int spacing = 2)
        {
            var points = world.entryCandidates;
            points.Clear();
            for (int cell = 0; cell < 9; cell++)
            {
                if (cell == 4)
                    continue;

                points.Add(location + new F64Vector3D(f64.FromInt((cell % 3 - 1) * spacing),
                    f64.Zero, f64.FromInt((cell / 3 - 1) * spacing)));
            }

            bool found = world.navigation.TryFindNearestFree(position, points, out int best, out _, out _);
            point = found ? points[best] : F64Vector3D.Zero;

            return found;
        }

        /// <summary>Compute squared planar distance to a live target.</summary>
        /// <param name="target">Live target actor.</param>
        /// <returns>Squared planar distance.</returns>
        private f64 Distance(IActor target)
        {
            var gap = world.BodyDistance(owner, target);

            return gap * gap;
        }

    }
}
