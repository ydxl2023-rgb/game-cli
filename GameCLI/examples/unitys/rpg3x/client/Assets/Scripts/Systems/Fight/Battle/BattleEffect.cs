using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Expression;

namespace Oathx.Battle
{
    /// <summary>Deterministic projectile geometry.</summary>
    public enum BattleProjectileTrajectory
    {
        /// <summary>Linear flight.</summary>
        Straight,

        /// <summary>Gravity-shaped flight.</summary>
        Parabolic
    }

    /// <summary>BattleEffectKind categories.</summary>
    public enum BattleEffectKind
    {

        /// <summary>Heal behavior.</summary>
        Heal,

        /// <summary>Path behavior.</summary>
        Path,

        /// <summary>Play behavior.</summary>
        Play,

        /// <summary>AddStatus behavior.</summary>
        AddStatus,

        /// <summary>RemoveStatus behavior.</summary>
        RemoveStatus,

        /// <summary>Sfx behavior.</summary>
        Sfx,

        /// <summary>PlaySfx behavior.</summary>
        PlaySfx,

        /// <summary>Skin behavior.</summary>
        Skin,

        /// <summary>HealChain behavior.</summary>
        HealChain,

        /// <summary>UVChain behavior.</summary>
        UVChain,

        /// <summary>Bullet behavior.</summary>
        Bullet,

        /// <summary>Teleport behavior.</summary>
        Teleport,

        /// <summary>Sound behavior.</summary>
        Sound,

        /// <summary>Cond behavior.</summary>
        Cond,

        /// <summary>Attr behavior.</summary>
        Attr,

        /// <summary>Timer behavior.</summary>
        Timer,

        /// <summary>AddBuff behavior.</summary>
        AddBuff,

        /// <summary>RemoveBuff behavior.</summary>
        RemoveBuff,

        /// <summary>AOE behavior.</summary>
        AOE,

        /// <summary>Summon behavior.</summary>
        Summon,

        /// <summary>Hostility behavior.</summary>
        Hostility,

        /// <summary>UseSkill behavior.</summary>
        UseSkill,

        /// <summary>AddSkill behavior.</summary>
        AddSkill
    }

    /// <summary>BattleEffectTarget categories.</summary>
    public enum BattleEffectTarget
    {

        /// <summary>Target behavior.</summary>
        Target,

        /// <summary>Self behavior.</summary>
        Self,

        /// <summary>Friend behavior.</summary>
        Friend,

        /// <summary>Enemy behavior.</summary>
        Enemy,

        /// <summary>All behavior.</summary>
        All,

        /// <summary>Closer behavior.</summary>
        Closer,

        /// <summary>Furthest behavior.</summary>
        Furthest,

        /// <summary>Npc behavior.</summary>
        Npc,

        /// <summary>Boss behavior.</summary>
        Boss,

        /// <summary>Hatred behavior.</summary>
        Hatred,

        /// <summary>Patient behavior.</summary>
        Patient
    }
    /// <summary>BattleAttributeOperation categories.</summary>
    public enum BattleAttributeOperation
    {

        /// <summary>Set behavior.</summary>
        Set,

        /// <summary>Add behavior.</summary>
        Add,

        /// <summary>Multiply behavior.</summary>
        Multiply
    }
    /// <summary>BattleVisualKind categories.</summary>
    public enum BattleVisualKind
    {

        /// <summary>Play behavior.</summary>
        Play,

        /// <summary>Effect behavior.</summary>
        Effect,

        /// <summary>Sound behavior.</summary>
        Sound,

        /// <summary>Skin behavior.</summary>
        Skin,

        /// <summary>Chain behavior.</summary>
        Chain,

        /// <summary>Bullet behavior.</summary>
        Bullet,

        /// <summary>MoveBullet behavior.</summary>
        MoveBullet,

        /// <summary>Stop behavior.</summary>
        Stop
    }

    /// <summary>Typed immutable-by-convention configuration outside the serialization layer.</summary>
    public sealed class BattleEffectDefinition
    {
        /// <summary>Flight geometry.</summary>
        public BattleProjectileTrajectory trajectory
        { get; set; }

        /// <summary>Follow a living target.</summary>
        public bool trackTarget
        { get; set; } = true;

        /// <summary>Authored gravity.</summary>
        public f64 gravity
        { get; set; }

        /// <summary>Untargeted flight distance.</summary>
        public f64 projectileDistance
        { get; set; } = f64.FromInt(6);

        /// <summary>Logical collision radius.</summary>
        public f64 projectileRadius
        { get; set; } = f64.Ratio(1, 4);

        /// <summary>Explicit configuration overrides.</summary>
        public int projectileOverrides
        { get; set; }



        /// <summary>kind owned by this effect instance.</summary>
        public BattleEffectKind kind
        { get; set; }

        /// <summary>value owned by this effect instance.</summary>
        public string value
        { get; set; } = "0";

        /// <summary>condition owned by this effect instance.</summary>
        public string condition
        { get; set; } = "true";

        /// <summary>id owned by this effect instance.</summary>
        public int id
        { get; set; }

        /// <summary>propertyId owned by this effect instance.</summary>
        public int propertyId
        { get; set; }

        /// <summary>operation owned by this effect instance.</summary>
        public BattleAttributeOperation operation
        { get; set; }

        /// <summary>targetType owned by this effect instance.</summary>
        public BattleEffectTarget targetType
        { get; set; }

        /// <summary>duration owned by this effect instance.</summary>
        public f64 duration
        { get; set; }

        /// <summary>interval owned by this effect instance.</summary>
        public f64 interval
        { get; set; }

        /// <summary>delay owned by this effect instance.</summary>
        public f64 delay
        { get; set; }

        /// <summary>radius owned by this effect instance.</summary>
        public f64 radius
        { get; set; }

        /// <summary>speed owned by this effect instance.</summary>
        public f64 speed
        { get; set; }

        /// <summary>path owned by this effect instance.</summary>
        public string path
        { get; set; }

        /// <summary>hitEffect owned by this effect instance.</summary>
        public string hitEffect
        { get; set; }

        /// <summary>paths owned by this effect instance.</summary>
        public IReadOnlyList<string> paths
        { get; set; } = Array.Empty<string>();

        /// <summary>offset owned by this effect instance.</summary>
        public F64Vector3D offset
        { get; set; }

        /// <summary>count owned by this effect instance.</summary>
        public int count
        { get; set; }

        /// <summary>level owned by this effect instance.</summary>
        public int level
        { get; set; } = 1;

        /// <summary>tooltip owned by this effect instance.</summary>
        public int tooltip
        { get; set; }

        /// <summary>sourceBone owned by this effect instance.</summary>
        public int sourceBone
        { get; set; }

        /// <summary>targetBone owned by this effect instance.</summary>
        public int targetBone
        { get; set; }

        /// <summary>mode owned by this effect instance.</summary>
        public int mode
        { get; set; }

        /// <summary>force owned by this effect instance.</summary>
        public bool force
        { get; set; } = true;

        /// <summary>noUseSkillTarget owned by this effect instance.</summary>
        public bool noUseSkillTarget
        { get; set; }

        /// <summary>effects owned by this effect instance.</summary>
        public IReadOnlyList<BattleEffectDefinition> effects
        { get; set; } = Array.Empty<BattleEffectDefinition>();

        /// <summary>attributes owned by this effect instance.</summary>
        public IReadOnlyList<BattleEffectDefinition> attributes
        { get; set; } = Array.Empty<BattleEffectDefinition>();
    }

    /// <summary>BattleBuffDefinition runtime data.</summary>
    public sealed class BattleBuffDefinition
    {

        /// <summary>groupId owned by this effect instance.</summary>
        public int groupId
        { get; set; }

        /// <summary>groupType owned by this effect instance.</summary>
        public int groupType
        { get; set; }

        /// <summary>combineType owned by this effect instance.</summary>
        public int combineType
        { get; set; }

        /// <summary>duration owned by this effect instance.</summary>
        public f64 duration
        { get; set; }

        /// <summary>skin owned by this effect instance.</summary>
        public string skin
        { get; set; }

        /// <summary>acquireSfx owned by this effect instance.</summary>
        public IReadOnlyList<string> acquireSfx
        { get; set; } = Array.Empty<string>();

        /// <summary>vanishSfx owned by this effect instance.</summary>
        public string vanishSfx
        { get; set; }

        /// <summary>id owned by this effect instance.</summary>
        public int id
        { get; set; }

        /// <summary>maxStackCount owned by this effect instance.</summary>
        public int maxStackCount
        { get; set; } = 1;

        /// <summary>isDispellable owned by this effect instance.</summary>
        public bool isDispellable
        { get; set; } = true;

        /// <summary>effects owned by this effect instance.</summary>
        public IReadOnlyList<BattleEffectDefinition> effects
        { get; set; } = Array.Empty<BattleEffectDefinition>();
    }

    /// <summary>Detached presentation command without gameplay authority.</summary>
    public sealed class BattleVisualCommand
    {
        /// <summary>Authoritative flight progress.</summary>
        public f64 progress
        { get; set; }



        /// <summary>impacted owned by this effect instance.</summary>
        public bool impacted
        { get; set; }

        /// <summary>kind owned by this effect instance.</summary>
        public BattleVisualKind kind
        { get; set; }

        /// <summary>visualId owned by this effect instance.</summary>
        public long visualId
        { get; set; }

        /// <summary>sourceActorId owned by this effect instance.</summary>
        public int sourceActorId
        { get; set; }

        /// <summary>targetActorId owned by this effect instance.</summary>
        public int targetActorId
        { get; set; }

        /// <summary>path owned by this effect instance.</summary>
        public string path
        { get; set; }

        /// <summary>sourceBone owned by this effect instance.</summary>
        public int sourceBone
        { get; set; }

        /// <summary>targetBone owned by this effect instance.</summary>
        public int targetBone
        { get; set; }

        /// <summary>position owned by this effect instance.</summary>
        public F64Vector3D position
        { get; set; }

        /// <summary>targetPosition owned by this effect instance.</summary>
        public F64Vector3D targetPosition
        { get; set; }

        /// <summary>offset owned by this effect instance.</summary>
        public F64Vector3D offset
        { get; set; }

        /// <summary>duration owned by this effect instance.</summary>
        public f64 duration
        { get; set; }

        /// <summary>level owned by this effect instance.</summary>
        public int level
        { get; set; }

        /// <summary>mode owned by this effect instance.</summary>
        public int mode
        { get; set; }

        /// <summary>actorIds owned by this effect instance.</summary>
        public int[] actorIds
        { get; set; } = Array.Empty<int>();
    }

    /// <summary>World operations required by pure battle effects.</summary>
    public abstract class BattleEffectHost
    {
        /// <summary>Read authoritative firing direction.</summary>
        /// <param name="actor">Firing actor.</param>
        /// <returns>World direction.</returns>
        public virtual F64Vector3D GetFacing(IActor actor)
        {
            return F64Vector3D.FromRaw(0, 0, f64.One.Raw);
        }


        /// <summary>GetPosition through the owning world.</summary>
        /// <param name="actor">actor input.</param>
        /// <returns>Operation result.</returns>
        public abstract F64Vector3D GetPosition(IActor actor);

        /// <summary>Resolve the nearest target contact point for projectile and area queries.</summary>
        /// <param name="origin">Origin of the query.</param>
        /// <param name="target">Queried target.</param>
        /// <returns>Contact point, or the ordinary actor position.</returns>
        public virtual F64Vector3D GetTargetPosition(F64Vector3D origin, IActor target)
        {
            return GetPosition(target);
        }


        /// <summary>TryMove through the owning world.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="point">point input.</param>
        /// <param name="speed">speed input.</param>
        /// <returns>Operation result.</returns>
        public abstract bool TryMove(IActor actor, F64Vector3D point, f64 speed);

        /// <summary>TryTeleport through the owning world.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="radius">radius input.</param>
        /// <param name="random">random input.</param>
        /// <returns>Operation result.</returns>
        public abstract bool TryTeleport(IActor actor, f64 radius, uint random);

        /// <summary>TrySummon through the owning world.</summary>
        /// <param name="caster">caster input.</param>
        /// <param name="configurationId">configurationId input.</param>
        /// <param name="position">position input.</param>
        /// <param name="actor">actor input.</param>
        /// <returns>Operation result.</returns>
        public abstract bool TrySummon(IActor caster, int configurationId, F64Vector3D position, out IActor actor);

        /// <summary>TryUseSkill through the owning world.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="skillId">skillId input.</param>
        /// <param name="force">force input.</param>
        /// <returns>Operation result.</returns>
        public abstract bool TryUseSkill(IActor actor, int skillId, bool force);

        /// <summary>TryAddSkill through the owning world.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="skillId">skillId input.</param>
        /// <returns>Operation result.</returns>
        public abstract bool TryAddSkill(IActor actor, int skillId);

        /// <summary>Present through the owning world.</summary>
        /// <param name="command">command input.</param>
        /// <returns>Operation result.</returns>
        public abstract bool Present(BattleVisualCommand command);

        /// <summary>CreateBuff through the owning world.</summary>
        /// <param name="id">id input.</param>
        /// <returns>Operation result.</returns>
        public abstract BattleBuffDefinition CreateBuff(int id);

        /// <summary>Whether other actors can intercept a targeted projectile.</summary>
        /// <param name="caster">Projectile owner.</param>
        /// <returns>True to test other units along the trajectory.</returns>
        public virtual bool AllowInterception(IActor caster)
        {
            return true;
        }

        /// <summary>MatchesTarget through the owning world.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="type">type input.</param>
        /// <returns>Operation result.</returns>
        public virtual bool MatchesTarget(IActor actor, BattleEffectTarget type)
        {
            return false;
        }
    }

    /// <summary>Shared stateless effect entry.</summary>
    public static class BattleEffect
    {

        /// <summary>Apply ordered commands or revoke source-owned state.</summary>
        /// <param name="runtime">runtime input.</param>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="sourceId">sourceId input.</param>
        /// <param name="skillId">skillId input.</param>
        /// <param name="effects">effects input.</param>
        /// <param name="apply">apply input.</param>
        /// <returns>Operation result.</returns>
        public static bool Execute(BattleEffectRuntime runtime, IActor entity, IActor caster, long sourceId,
            int skillId, IReadOnlyList<BattleEffectDefinition> effects, bool apply = true)
        {
            return runtime.Execute(entity, caster, sourceId, skillId, effects, apply);
        }
    }

    /// <summary>World-owned deterministic effect execution and source lifetime tracking.</summary>
    public sealed class BattleEffectRuntime
    {

        /// <summary>host owned by this effect instance.</summary>
        private readonly BattleEffectHost host;

        /// <summary>hp owned by this effect instance.</summary>
        private readonly int hp;

        /// <summary>maxHp owned by this effect instance.</summary>
        private readonly int maxHp;

        /// <summary>mp owned by this effect instance.</summary>
        private readonly int mp;

        /// <summary>maxMp owned by this effect instance.</summary>
        private readonly int maxMp;

        /// <summary>Instance-owned engine.</summary>
        private readonly ExpressionEngine engine = new ExpressionEngine();

        /// <summary>context owned by this effect instance.</summary>
        private readonly ExpressionContext context;

        /// <summary>Instance-owned jobs.</summary>
        private readonly List<EffectJob> jobs = new List<EffectJob>();

        /// <summary>Instance-owned changes.</summary>
        private readonly List<EffectChange> changes = new List<EffectChange>();

        /// <summary>Instance-owned buffs.</summary>
        private readonly List<EffectBuff> buffs = new List<EffectBuff>();

        /// <summary>Instance-owned targets.</summary>
        private readonly Dictionary<int, IActor> targets = new Dictionary<int, IActor>();

        /// <summary>expressionEntity owned by this effect instance.</summary>
        private IActor expressionEntity;

        /// <summary>expressionCaster owned by this effect instance.</summary>
        private IActor expressionCaster;

        /// <summary>randomState owned by this effect instance.</summary>
        private uint randomState;

        /// <summary>sequence owned by this effect instance.</summary>
        private long sequence;

        /// <summary>clock owned by this effect instance.</summary>
        private f64 clock;

        /// <summary>releasing owned by this effect instance.</summary>
        private bool releasing;

        /// <summary>Nested periodic operations apply simple resources immediately.</summary>
        private int timerDepth;

        /// <summary>hit owned by this effect instance.</summary>
        public event Action<IActor, IActor, int, f64> hit;

        /// <summary>Area pulse ordinal and pulse count for source-specific effects.</summary>
        public event Action<IActor, IActor, int, int, int> areaHit;

        /// <summary>Resolve talents after all original chain recipients.</summary>
        public event Action<IActor> chainEnded;

        /// <summary>BattleEffectRuntime through the owning world.</summary>
        /// <param name="owner">owner input.</param>
        /// <param name="health">health input.</param>
        /// <param name="maximumHealth">maximumHealth input.</param>
        /// <param name="mana">mana input.</param>
        /// <param name="maximumMana">maximumMana input.</param>
        /// <param name="seed">seed input.</param>
        public BattleEffectRuntime(BattleEffectHost owner, int health, int maximumHealth, int mana,
            int maximumMana, uint seed = 1)
        {
            host = owner;
            hp = health;
            maxHp = maximumHealth;
            mp = mana;
            maxMp = maximumMana;
            randomState = seed == 0 ? 1 : seed;
            context = engine.CreateContext();
            engine.Register("floor", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                args => new ExpressionValue(f64.Floor(args[0].AsNumber())), ExpressionValueKind.Number);
            engine.Register("Attr", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                args => new ExpressionValue(expressionEntity.GetPropertyValue(f64.FloorToInt(args[0].AsNumber()))),
                ExpressionValueKind.Number);
            engine.Register("CasterAttr", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                args => new ExpressionValue(expressionCaster.GetPropertyValue(f64.FloorToInt(args[0].AsNumber()))),
                ExpressionValueKind.Number);
            engine.Register("HpRate", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                args => new ExpressionValue(Rate(expressionEntity, hp, maxHp)));
            engine.Register("MpRate", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                args => new ExpressionValue(Rate(expressionEntity, mp, maxMp)));
            engine.Register("Roll", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
                args => new ExpressionValue(f64.FromInt((int)(NextRandom() % 101))));
        }

        /// <summary>Apply ordered commands or revoke source-owned state.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="sourceId">sourceId input.</param>
        /// <param name="skillId">skillId input.</param>
        /// <param name="effects">effects input.</param>
        /// <param name="apply">apply input.</param>
        /// <returns>Computed operation result.</returns>
        public bool Execute(IActor entity, IActor caster, long sourceId, int skillId,
            IReadOnlyList<BattleEffectDefinition> effects, bool apply = true)
        {
            if (!apply)
            {
                Revoke(entity, caster, sourceId);

                return true;
            }

            var result = true;
            foreach (var effect in effects)
                result &= Apply(entity, caster, sourceId, skillId, effect);

            return result;
        }

        /// <summary>Advance deterministic scheduled work and expirations.</summary>
        /// <param name="deltaTime">deltaTime input.</param>
        public void Update(f64 deltaTime)
        {
            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            clock += deltaTime;
            foreach (var job in jobs.ToArray())
            {
                if (!jobs.Contains(job))
                    continue;
                if (job.projectile)
                {
                    AdvanceBullet(job);
                    continue;
                }

                var buffOwner = buffs.FirstOrDefault(value => value.instanceId == job.source);
                while (jobs.Contains(job) && job.next <= clock && job.next <= job.end
                    && (buffOwner == null || buffOwner.isPermanent || job.next < buffOwner.expires))
                {
                    var frameTime = clock;
                    clock = job.next;
                    try
                    {
                        job.action();
                    }
                    finally
                    {
                        clock = frameTime;
                    }
                    if (job.interval <= f64.Zero)
                    {
                        jobs.Remove(job);
                        break;
                    }

                    job.next += job.interval;
                }

                if (clock >= job.end)
                    jobs.Remove(job);
            }

            foreach (var change in changes.ToArray())
            {
                if (change.expires > f64.Zero && change.expires <= clock)
                    Undo(change);
            }

            foreach (var buff in buffs.ToArray())
            {
                if (!buff.isPermanent)
                {
                    buff.remainingDuration = f64.Max(f64.Zero, buff.expires - clock);
                    if (buff.remainingDuration == f64.Zero)
                        RemoveBuff(buff);
                }
            }
        }

        /// <summary>Read the current forced target.</summary>
        /// <param name="actor">actor input.</param>
        /// <returns>Computed operation result.</returns>
        public IActor GetHostility(IActor actor)
        {
            var change = changes.LastOrDefault(value => value.actor == actor && value.hostility);

            return change == null ? null : change.caster;
        }

        /// <summary>Query active status flags.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="status">status input.</param>
        /// <returns>Computed operation result.</returns>
        public bool HasStatus(IActor actor, int status)
        {
            return changes.Any(value => value.actor == actor && (value.status & status) != 0);
        }

        /// <summary>Find an active enemy effect without allocating a copy of the actor's buff list.</summary>
        public EffectBuff FindHostileBuff(IActor actor, int buffId)
        {
            foreach (var buff in buffs)
            {
                if (buff.actor == actor && buff.buffId == buffId && buff.caster != null && buff.caster.campId != actor.campId)
                    return buff;
            }

            return null;
        }

        /// <summary>Bind the selected skill target.</summary>
        /// <param name="caster">caster input.</param>
        /// <param name="target">target input.</param>
        public void SetTarget(IActor caster, IActor target)
        {
            targets[caster.actorId] = target;
        }

        /// <summary>Release work involving a departing actor.</summary>
        /// <param name="actor">actor input.</param>
        public void RemoveActor(IActor actor)
        {
            releasing = true;
            foreach (var change in changes.Where(value => value.actor == actor || value.caster == actor).ToArray())
                Undo(change);
            foreach (var job in jobs.Where(value => value.actor == actor || value.caster == actor).ToArray())
                StopJob(job);
            foreach (var buff in buffs.Where(value => value.actor == actor || value.caster == actor).ToArray())
                RemoveBuff(buff);

            targets.Remove(actor.actorId);
            foreach (var key in targets.Where(value => value.Value == actor).Select(value => value.Key).ToArray())
                targets.Remove(key);

            releasing = false;
        }

        /// <summary>Release all effect state on world shutdown.</summary>
        public void Shutdown()
        {
            releasing = true;
            foreach (var change in changes.ToArray())
                Undo(change);
            foreach (var job in jobs.ToArray())
                StopJob(job);
            foreach (var buff in buffs.ToArray())
                RemoveBuff(buff);

            targets.Clear();
            engine.ClearCache();
            releasing = false;
        }

        /// <summary>Revoke a buff and its complete state.</summary>
        /// <param name="buff">buff input.</param>
        /// <returns>Computed operation result.</returns>
        public bool RemoveBuff(EffectBuff buff)
        {
            if (!buffs.Remove(buff))
                return false;

            Revoke(buff.actor, buff.caster, buff.instanceId);
            buff.actor.RemoveBuff(buff.instanceId);
            if (!releasing && !string.IsNullOrEmpty(buff.definition.vanishSfx))
                Visual(buff.actor, buff.caster, AllocateSourceId(),
                    new BattleEffectDefinition { path = buff.definition.vanishSfx, duration = f64.One },
                    BattleVisualKind.Effect);

            return true;
        }

        /// <summary>Allocate a world-local effect source identity.</summary>
        /// <returns>Computed operation result.</returns>
        public long AllocateSourceId()
        {
            return ++sequence;
        }

        /// <summary>Advance the world-owned deterministic random stream.</summary>
        /// <param name="maximumExclusive">maximumExclusive input.</param>
        /// <returns>Computed operation result.</returns>
        public int NextRandom(int maximumExclusive)
        {
            if (maximumExclusive <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumExclusive));

            return (int)(NextRandom() % (uint)maximumExclusive);
        }

        /// <summary>Evaluate a cached fixed-point expression.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="expression">expression input.</param>
        /// <returns>Computed operation result.</returns>
        public f64 Evaluate(IActor entity, IActor caster, string expression)
        {
            expressionEntity = entity;
            expressionCaster = caster;

            return engine.Evaluate(expression, context).AsNumber();
        }

        /// <summary>Apply timer ticks without making resource increments reversible.</summary>
        /// <param name="entity">Recipient.</param>
        /// <param name="caster">Caster.</param>
        /// <param name="source">Timer source.</param>
        /// <param name="skill">Skill identity.</param>
        /// <param name="effects">Tick effects.</param>
        private void ExecuteTimer(IActor entity, IActor caster, long source, int skill,
            IReadOnlyList<BattleEffectDefinition> effects)
        {
            timerDepth++;
            try
            {
                Execute(entity, caster, source, skill, effects);
            }
            finally
            {
                timerDepth--;
            }
        }

        /// <summary>Dispatch one supported effect command.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="sourceId">sourceId input.</param>
        /// <param name="skillId">skillId input.</param>
        /// <param name="effect">effect input.</param>
        /// <returns>Computed operation result.</returns>
        private bool Apply(IActor entity, IActor caster, long sourceId, int skillId, BattleEffectDefinition effect)
        {
            switch (effect.kind)
            {
                case BattleEffectKind.Heal:
                    return Heal(entity, caster, effect.value);
                case BattleEffectKind.Attr:
                    foreach (var attribute in effect.attributes)
                        ApplyAttribute(entity, caster, sourceId, attribute);

                    return true;
                case BattleEffectKind.Cond:
                    expressionEntity = entity;
                    expressionCaster = caster;

                    return !engine.Evaluate(effect.condition, context).AsBoolean()
                        || Execute(entity, caster, sourceId, skillId, effect.effects);
                case BattleEffectKind.Timer:
                    if (effect.interval <= f64.Zero || effect.delay < f64.Zero)
                        return false;

                    Schedule(entity, caster, sourceId, effect.delay, effect.interval, effect.duration,
                        () => ExecuteTimer(entity, caster, sourceId, skillId, effect.effects));

                    return true;
                case BattleEffectKind.AddStatus:
                    var recipient = Redirect(entity, caster);
                    if (!Alive(recipient))
                        return false;

                    changes.Add(new EffectChange { actor = recipient, caster = caster, source = sourceId,
                        status = effect.id, expires = Expiry(effect.duration) });

                    return true;
                case BattleEffectKind.RemoveStatus:
                    var statusTarget = Redirect(entity, caster);
                    foreach (var change in changes.Where(value => value.actor == statusTarget
                        && (value.status & effect.id) != 0).ToArray())
                        Undo(change);

                    return true;
                case BattleEffectKind.AddBuff:
                    return AddBuff(entity, caster, sourceId, skillId, effect);
                case BattleEffectKind.RemoveBuff:
                    foreach (var buff in buffs.Where(value => value.actor == entity
                        && value.buffId == effect.id).ToArray())
                        RemoveBuff(buff);

                    return true;
                case BattleEffectKind.Hostility:
                    var forcedTargets = Select(entity, caster, effect.targetType, effect.radius);
                    if (forcedTargets.Count == 0)
                        return false;

                    foreach (var target in forcedTargets)
                        changes.Add(new EffectChange { actor = target, caster = caster, source = sourceId,
                            hostility = true, expires = Expiry(effect.duration) });

                    return true;
                case BattleEffectKind.UseSkill:
                    return Alive(caster) && host.TryUseSkill(caster, effect.id, effect.force);
                case BattleEffectKind.AddSkill:
                    if (!Alive(entity))
                        return false;

                    var previousLevel = entity.TryGetSkill(effect.id, out var oldSkill) ? oldSkill.level : 0;
                    if (!host.TryAddSkill(entity, effect.id) || !entity.TryGetSkill(effect.id, out _))
                        return false;

                    changes.Add(new EffectChange { actor = entity, caster = caster, source = sourceId,
                        grantedSkill = effect.id, previousLevel = previousLevel });

                    return true;
                case BattleEffectKind.Path:
                    var selected = Select(entity, caster, effect.targetType, effect.radius).FirstOrDefault();
                    if (!Alive(caster) || selected == null || selected == caster || effect.speed <= f64.Zero)
                        return false;

                    SetTarget(caster, selected);

                    return host.TryMove(caster, host.GetPosition(selected), effect.speed);
                case BattleEffectKind.Teleport:
                    return Alive(entity) && host.TryTeleport(entity, effect.radius, NextRandom());
                case BattleEffectKind.Summon:
                    var anchor = Select(entity, caster, effect.targetType, f64.Zero).FirstOrDefault() ?? caster;
                    if (!Alive(caster) || !host.TrySummon(caster, effect.id,
                        host.GetPosition(anchor) + effect.offset, out var summoned))
                        return false;

                    var spawned = Execute(summoned, caster, sourceId, skillId, effect.effects);
                    foreach (var path in effect.paths)
                        spawned &= Visual(summoned, caster, sourceId,
                            new BattleEffectDefinition { path = path }, BattleVisualKind.Effect);

                    return spawned;
                case BattleEffectKind.Bullet:
                    return Bullet(entity, caster, sourceId, skillId, effect);
                case BattleEffectKind.AOE:
                    return Area(entity ?? caster, caster, sourceId, skillId, effect);
                case BattleEffectKind.HealChain:
                    if (entity == null || entity is BuildingActor || caster == null || effect.count <= 0 || hit == null)
                        return false;

                    var chain = new List<IActor> { caster };
                    if (entity != caster)
                        chain.Add(entity);

                    chain.AddRange(entity.friends.Where(value => !chain.Contains(value)
                        && Alive(value) && value.GetPropertyValue(hp) < value.GetPropertyValue(maxHp))
                        .OrderBy(value => value.actorId));
                    chain = chain.Where(CanHeal).Take(effect.count).ToList();
                    foreach (var target in chain)
                    {
                        Heal(target, caster, effect.value);
                        hit.Invoke(caster, target, skillId, f64.One);
                        if (!string.IsNullOrEmpty(effect.hitEffect))
                            Visual(target, caster, sourceId,
                                new BattleEffectDefinition { path = effect.hitEffect, duration = f64.One },
                                BattleVisualKind.Effect);
                    }

                    chainEnded?.Invoke(caster);

                    return chain.Count < 2 || Visual(entity, caster, sourceId, effect, BattleVisualKind.Chain, chain);
                case BattleEffectKind.UVChain:
                    return Visual(entity, caster, sourceId, effect, BattleVisualKind.Chain);
                case BattleEffectKind.Play:
                    return Alive(entity) && Visual(entity, caster, sourceId, effect, BattleVisualKind.Play);
                case BattleEffectKind.Sound:
                    return Visual(entity ?? caster, caster, sourceId, effect, BattleVisualKind.Sound);
                case BattleEffectKind.Sfx:
                    return Visual(effect.noUseSkillTarget ? entity : Redirect(entity, caster), caster,
                        sourceId, effect, BattleVisualKind.Effect);
                case BattleEffectKind.PlaySfx:
                case BattleEffectKind.Skin:
                    var visualTargets = Select(entity, caster, effect.targetType, effect.radius);
                    if (visualTargets.Count == 0)
                        return false;

                    var success = true;
                    foreach (var target in visualTargets)
                        success &= Visual(target, caster, sourceId, effect,
                            effect.kind == BattleEffectKind.Skin ? BattleVisualKind.Skin : BattleVisualKind.Effect);

                    return success;
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect.kind));
            }
        }

        /// <summary>Check configured health before gameplay effects.</summary>
        /// <param name="actor">actor input.</param>
        /// <returns>Computed operation result.</returns>
        private bool Alive(IActor actor)
        {
            return actor != null && actor.TryGetProperty(hp, out var property) && property.finalValue > f64.Zero;
        }

        /// <summary>Read a percentage from configured properties.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="current">current input.</param>
        /// <param name="maximum">maximum input.</param>
        /// <returns>Computed operation result.</returns>
        private f64 Rate(IActor actor, int current, int maximum)
        {
            var limit = actor.GetPropertyValue(maximum);

            return limit <= f64.Zero ? f64.Zero : actor.GetPropertyValue(current) / limit * f64.FromInt(100);
        }

        /// <summary>Advance the world-owned deterministic random stream.</summary>
        /// <returns>Computed operation result.</returns>
        private uint NextRandom()
        {
            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;

            return randomState;
        }

        /// <summary>Convert a duration into world time.</summary>
        /// <param name="duration">duration input.</param>
        /// <returns>Computed operation result.</returns>
        private f64 Expiry(f64 duration)
        {
            return duration <= f64.Zero ? f64.Zero : clock + duration;
        }

        /// <summary>Resolve the selected skill recipient.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <returns>Computed operation result.</returns>
        private IActor Redirect(IActor entity, IActor caster)
        {
            return caster != null && targets.TryGetValue(caster.actorId, out var target)
                && target != null ? target : entity;
        }

        /// <summary>Choose living recipients in stable order.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="type">type input.</param>
        /// <param name="radius">radius input.</param>
        /// <returns>Computed operation result.</returns>
        private List<IActor> Select(IActor entity, IActor caster, BattleEffectTarget type, f64 radius)
        {
            IEnumerable<IActor> candidates;
            switch (type)
            {
                case BattleEffectTarget.Self:
                    candidates = new[] { caster };
                    break;
                case BattleEffectTarget.Friend:
                    candidates = new[] { caster }.Concat(caster.friends);
                    break;
                case BattleEffectTarget.Closer:
                case BattleEffectTarget.Furthest:
                case BattleEffectTarget.Npc:
                case BattleEffectTarget.Boss:
                case BattleEffectTarget.Enemy:
                    candidates = caster.enemies;
                    break;
                case BattleEffectTarget.Patient:
                    candidates = new[] { caster }.Concat(caster.friends)
                        .Where(value => !(value is BuildingActor)
                            && value.GetPropertyValue(hp) < value.GetPropertyValue(maxHp));
                    break;
                case BattleEffectTarget.Hatred:
                    candidates = new[] { GetHostility(caster) ?? Redirect(entity, caster) };
                    break;
                case BattleEffectTarget.All:
                    candidates = new[] { caster }.Concat(caster.friends).Concat(caster.enemies);
                    break;
                default:
                    candidates = new[] { entity };
                    break;
            }

            var result = candidates.Where(Alive).Where(value => radius <= f64.Zero
                || F64Vector3D.Distance(host.GetPosition(caster), host.GetPosition(value)) <= radius)
                .Distinct().OrderBy(value => value.actorId).ToList();
            if (type == BattleEffectTarget.Closer || type == BattleEffectTarget.Furthest)
            {
                result = result.OrderBy(value => F64Vector3D.Distance(host.GetPosition(caster),
                    host.GetPosition(value)))
                    .ThenBy(value => value.actorId).ToList();
                if (type == BattleEffectTarget.Furthest)
                    result.Reverse();

                return result.Take(1).ToList();
            }

            if (type == BattleEffectTarget.Npc || type == BattleEffectTarget.Boss)
                result = result.Where(value => host.MatchesTarget(value, type)).ToList();

            return result;
        }

        /// <summary>Only living characters can receive healing. Buildings require repairs.</summary>
        /// <param name="actor">Candidate recipient.</param>
        /// <returns>Whether the actor can receive healing.</returns>
        private bool CanHeal(IActor actor)
        {
            return !(actor is BuildingActor) && Alive(actor);
        }

        /// <summary>Apply a bounded health change.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="expression">expression input.</param>
        /// <returns>Computed operation result.</returns>
        private bool Heal(IActor entity, IActor caster, string expression)
        {
            if (!CanHeal(entity))
                return false;

            var health = entity.GetPropertyValue(hp);
            var healed = f64.Clamp(health + Evaluate(entity, caster, expression), f64.Zero,
                entity.GetPropertyValue(maxHp));
            entity.TryGetProperty(hp, out var property);
            entity.SetPropertyBaseValue(hp, property.baseValue + (healed - health) / property.multiplyValue);

            return true;
        }

        /// <summary>Apply a reversible property contribution.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        /// <param name="effect">effect input.</param>
        private void ApplyAttribute(IActor entity, IActor caster, long source, BattleEffectDefinition effect)
        {
            // Buildings do not own movement or other unit-only attributes.
            if (entity is BuildingActor && !entity.TryGetProperty(effect.propertyId, out _))
                return;

            var amount = Evaluate(entity, caster, effect.value);
            if (timerDepth > 0 && effect.propertyId < 500)
            {
                entity.TryGetProperty(effect.propertyId, out var resource);
                var next = effect.operation == BattleAttributeOperation.Set ? amount
                    : effect.operation == BattleAttributeOperation.Multiply
                        ? resource.baseValue * (f64.One + amount) : resource.baseValue + amount;
                if (effect.propertyId == hp || effect.propertyId == mp)
                {
                    var maximum = effect.propertyId == hp ? maxHp : maxMp;
                    next = f64.Clamp(next, f64.Zero, entity.GetPropertyValue(maximum));
                }

                entity.SetPropertyBaseValue(effect.propertyId, next);

                return;
            }

            var change = new EffectChange { actor = entity, caster = caster, source = source,
                modifier = ++sequence, property = effect.propertyId };

            if (effect.operation == BattleAttributeOperation.Set)
            {
                entity.TryGetProperty(effect.propertyId, out var property);
                change.previous = property.baseValue;
                change.set = true;
                entity.SetPropertyBaseValue(effect.propertyId, amount);
            }
            else
            {
                entity.AddPropertyModifier(new EffectModifier { modifierId = change.modifier,
                    sourceInstanceId = source, propertyId = effect.propertyId, value = amount,
                    operation = effect.operation == BattleAttributeOperation.Add
                        ? PropertyModifierOperation.Add : PropertyModifierOperation.Multiply });
            }

            changes.Add(change);
        }

        /// <summary>Undo changes and cancel jobs owned by a source.</summary>
        /// <param name="entity">entity input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        private void Revoke(IActor entity, IActor caster, long source)
        {
            foreach (var change in changes.Where(value => value.source == source
                && value.caster == caster).Reverse().ToArray())
                Undo(change);
            foreach (var job in jobs.Where(value => value.source == source && value.caster == caster).ToArray())
                StopJob(job);
        }

        /// <summary>Remove one reversible contribution.</summary>
        /// <param name="change">change input.</param>
        private void Undo(EffectChange change)
        {
            var index = changes.IndexOf(change);
            if (index < 0)
                return;

            var later = changes.Skip(index + 1).FirstOrDefault(value => value.set
                && value.actor == change.actor && value.property == change.property);
            var laterGrant = changes.Skip(index + 1).FirstOrDefault(value => value.actor == change.actor
                && value.grantedSkill == change.grantedSkill && change.grantedSkill != 0);
            changes.RemoveAt(index);
            if (change.set)
            {
                if (later != null)
                    later.previous = change.previous;
                else
                    change.actor.SetPropertyBaseValue(change.property, change.previous);
            }
            else if (change.modifier != 0)
                change.actor.RemovePropertyModifier(change.modifier);
            if (change.grantedSkill != 0)
            {
                if (laterGrant != null)
                    laterGrant.previousLevel = change.previousLevel;
                else if (change.previousLevel == 0)
                    change.actor.RemoveSkill(change.grantedSkill);
                else
                    change.actor.SetSkillLevel(change.grantedSkill, change.previousLevel);
            }

            if (change.visual != 0)
                host.Present(new BattleVisualCommand { kind = BattleVisualKind.Stop, visualId = change.visual,
                    targetActorId = change.actor.actorId, sourceActorId = change.caster.actorId });
        }

        /// <summary>Register fixed-time work without shared static state.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        /// <param name="delay">delay input.</param>
        /// <param name="interval">interval input.</param>
        /// <param name="duration">duration input.</param>
        /// <param name="action">action input.</param>
        private void Schedule(IActor actor, IActor caster, long source, f64 delay, f64 interval,
            f64 duration, Action action)
        {
            jobs.Add(new EffectJob { actor = actor, caster = caster, source = source, next = clock + delay,
                interval = interval, end = duration <= f64.Zero ? f64.MaxValue : clock + duration, action = action });
        }

        /// <summary>Apply or combine a configured buff.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        /// <param name="skill">skill input.</param>
        /// <param name="effect">effect input.</param>
        /// <returns>Computed operation result.</returns>
        private bool AddBuff(IActor actor, IActor caster, long source, int skill, BattleEffectDefinition effect)
        {
            var definition = host.CreateBuff(effect.id);
            if (!Alive(actor) || definition == null)
                return false;

            var duration = effect.duration > f64.Zero ? effect.duration : definition.duration;
            var same = buffs.Where(value => value.actor == actor && value.buffId == effect.id).ToArray();
            var group = buffs.Where(value => value.actor == actor && definition.groupId != 0
                && value.definition.groupId == definition.groupId).ToArray();
            if (definition.groupType == 1 && group.Length > 0)
                return false;

            if (definition.groupType == 2)
            {
                foreach (var previous in group)
                    RemoveBuff(previous);
            }
            else if (same.Length > 0)
            {
                var existing = same[0];
                if (definition.combineType == 1)
                {
                    existing.remainingDuration += duration;
                    existing.expires = clock + existing.remainingDuration;

                    return true;
                }

                if (same.Length >= definition.maxStackCount)
                {
                    existing.remainingDuration = duration;
                    existing.expires = clock + duration;

                    return true;
                }
            }

            var buff = new EffectBuff { runtime = this, actor = actor, caster = caster, instanceId = ++sequence,
                buffId = effect.id, sourceInstanceId = source, stackCount = 1, maxStackCount = definition.maxStackCount,
                isPermanent = duration <= f64.Zero, isDispellable = definition.isDispellable,
                remainingDuration = duration, expires = clock + duration, definition = definition };

            if (!actor.AddBuff(buff))
                return false;
            buffs.Add(buff);

            var result = Execute(actor, caster, buff.instanceId, skill, definition.effects);
            foreach (var path in definition.acquireSfx)
                result &= Visual(actor, caster, buff.instanceId,
                    new BattleEffectDefinition { path = path }, BattleVisualKind.Effect);
            if (!string.IsNullOrEmpty(definition.skin))
                result &= Visual(actor, caster, buff.instanceId,
                    new BattleEffectDefinition { path = definition.skin }, BattleVisualKind.Skin);

            return result;
        }

        /// <summary>Present an already resolved chain without applying a second round of healing.</summary>
        public void PresentHealingChain(IActor caster, long source, BattleEffectDefinition effect, List<IActor> chain)
        {
            if (chain.Count < 2)
                return;

            Visual(chain[1], caster, source, effect, BattleVisualKind.Chain, chain);
            if (string.IsNullOrEmpty(effect.hitEffect))
                return;

            var impact = new BattleEffectDefinition { path = effect.hitEffect, duration = f64.One };
            for (int index = 1; index < chain.Count; index++)
                Visual(chain[index], caster, source, impact, BattleVisualKind.Effect);
        }

        /// <summary>Queue presentation and track its lifetime.</summary>
        /// <param name="actor">actor input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        /// <param name="effect">effect input.</param>
        /// <param name="kind">kind input.</param>
        /// <param name="chain">chain input.</param>
        /// <returns>Computed operation result.</returns>
        private bool Visual(IActor actor, IActor caster, long source, BattleEffectDefinition effect,
            BattleVisualKind kind, List<IActor> chain = null)
        {
            if (actor == null || caster == null)
                return false;

            var id = ++sequence;
            var accepted = host.Present(new BattleVisualCommand { kind = kind, visualId = id, path = effect.path,
                sourceActorId = caster.actorId, targetActorId = actor.actorId, sourceBone = effect.sourceBone,
                targetBone = effect.targetBone, position = host.GetPosition(caster),
                    targetPosition = host.GetPosition(actor),
                offset = effect.offset, duration = effect.duration, level = effect.level, mode = effect.mode,
                actorIds = chain == null ? Array.Empty<int>() : chain.Select(value => value.actorId).ToArray() });
            if (accepted)
                changes.Add(new EffectChange { actor = actor, caster = caster, source = source,
                    visual = id, expires = Expiry(kind == BattleVisualKind.Chain && chain != null
                        ? effect.duration * f64.FromInt(Math.Max(1, chain.Count - 1)) : effect.duration) });

            return accepted;
        }

        /// <summary>Apply spatial hit pulses using the fixed scheduler.</summary>
        /// <param name="anchor">anchor input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        /// <param name="skill">skill input.</param>
        /// <param name="effect">effect input.</param>
        /// <returns>Computed operation result.</returns>
        private bool Area(IActor anchor, IActor caster, long source, int skill, BattleEffectDefinition effect)
        {
            if (!Alive(caster) || hit == null || effect.duration > f64.Zero && effect.interval <= f64.Zero)
                return false;

            var center = host.GetPosition(anchor);
            var count = effect.duration <= f64.Zero ? 1 : Math.Max(1,
                f64.FloorToInt(effect.duration / effect.interval));
            int ordinal = 0;
            Action pulse = () =>
            {
                ordinal++;
                foreach (var target in Select(anchor, caster, BattleEffectTarget.Enemy, f64.Zero))
                {
                    if (F64Vector3D.Distance(center, host.GetTargetPosition(center, target)) <= effect.radius)
                    {
                        hit?.Invoke(caster, target, skill, f64.One / f64.FromInt(count));
                        areaHit?.Invoke(caster, target, skill, ordinal, count);
                    }
                }
            };

            if (effect.duration <= f64.Zero || count == 1)
                pulse();
            else
                Schedule(anchor, caster, source, f64.Zero, effect.interval,
                    effect.interval * f64.FromInt(count - 1), pulse);

            return string.IsNullOrEmpty(effect.path) || Visual(anchor, caster, source, effect, BattleVisualKind.Effect);
        }

        /// <summary>Launch a simulated projectile.</summary>
        /// <param name="target">target input.</param>
        /// <param name="caster">caster input.</param>
        /// <param name="source">source input.</param>
        /// <param name="skill">skill input.</param>
        /// <param name="effect">effect input.</param>
        /// <returns>Computed operation result.</returns>
        private bool Bullet(IActor target, IActor caster, long source, int skill, BattleEffectDefinition effect)
        {
            if (!Alive(caster) || effect.speed <= f64.Zero)
                return false;

            var origin = host.GetPosition(caster) + effect.offset;
            var facing = host.GetFacing(caster);
            if (facing == F64Vector3D.Zero)
                facing = F64Vector3D.FromRaw(0, 0, f64.One.Raw);
            var destination = Alive(target) ? host.GetTargetPosition(origin, target)
                : origin + F64Vector3D.Normalize(facing) * effect.projectileDistance;

            var job = new EffectJob { actor = Alive(target) ? target : null, caster = caster, source = source,
                projectile = true, position = origin, origin = origin, destination = destination,
                speed = effect.speed, skill = skill, definition = effect, started = clock,
                flightDistance = F64Vector3D.Distance(origin, destination), next = clock,
                end = effect.duration > f64.Zero ? clock + effect.duration : f64.MaxValue, visual = ++sequence };

            if (!host.Present(new BattleVisualCommand { kind = BattleVisualKind.Bullet, visualId = job.visual,
                path = effect.path, sourceActorId = caster.actorId, targetActorId = job.actor?.actorId ?? 0,
                position = origin, targetPosition = destination, sourceBone = effect.sourceBone,
                targetBone = effect.targetBone }))
                return false;
            jobs.Add(job);

            return true;
        }

        /// <summary>Sweep a projectile against a building footprint expanded by its radius.</summary>
        /// <param name="start">Segment origin.</param>
        /// <param name="direction">Segment displacement.</param>
        /// <param name="building">Static footprint.</param>
        /// <param name="radius">Projectile radius.</param>
        /// <param name="entry">First contact fraction.</param>
        /// <returns>Whether the segment crosses the footprint.</returns>
        private static bool IntersectBuilding(F64Vector3D start, F64Vector3D direction,
            BuildingActor building, f64 radius, out f64 entry)
        {
            entry = f64.Zero;
            var exit = f64.One;

            return IntersectAxis(start.X, direction.X, building.min.X - radius,
                building.max.X + radius, ref entry, ref exit)
                && IntersectAxis(start.Z, direction.Z, building.min.Z - radius,
                    building.max.Z + radius, ref entry, ref exit);
        }

        /// <summary>Clip a segment interval against one planar slab.</summary>
        /// <param name="origin">Axis origin.</param>
        /// <param name="delta">Axis displacement.</param>
        /// <param name="minimum">Lower boundary.</param>
        /// <param name="maximum">Upper boundary.</param>
        /// <param name="entry">Current entry fraction.</param>
        /// <param name="exit">Current exit fraction.</param>
        /// <returns>Whether an intersecting interval remains.</returns>
        private static bool IntersectAxis(f64 origin, f64 delta, f64 minimum, f64 maximum,
            ref f64 entry, ref f64 exit)
        {
            var finish = origin + delta;
            if (origin >= minimum && origin <= maximum && finish >= minimum && finish <= maximum)
                return true;
            if (origin < minimum && finish < minimum || origin > maximum && finish > maximum)
                return false;

            if (origin < minimum)
                entry = f64.Max(entry, (minimum - origin) / delta);
            else if (origin > maximum)
                entry = f64.Max(entry, (maximum - origin) / delta);

            if (finish < minimum)
                exit = f64.Min(exit, (minimum - origin) / delta);
            else if (finish > maximum)
                exit = f64.Min(exit, (maximum - origin) / delta);

            return entry <= exit;
        }

        /// <summary>Advance flight and sweep living enemies in stable impact order.</summary>
        /// <param name="job">Active projectile.</param>
        private void AdvanceBullet(EffectJob job)
        {
            if (!Alive(job.caster))
            {
                StopJob(job);

                return;
            }

            var effect = job.definition;
            if (effect.trackTarget && Alive(job.actor))
                job.destination = host.GetTargetPosition(job.origin, job.actor);
            var updatedAt = f64.Min(clock, job.end);
            var delta = f64.Max(f64.Zero, updatedAt - job.next);
            job.next = updatedAt;
            var start = job.position;
            var step = job.speed * delta;
            F64Vector3D finish;
            if (effect.trajectory == BattleProjectileTrajectory.Parabolic)
            {
                job.travel += step;
                job.progress = job.flightDistance > f64.Zero
                    ? f64.Min(f64.One, job.travel / job.flightDistance) : f64.One;
                var duration = job.flightDistance / job.speed;
                var height = effect.gravity * duration * duration / f64.FromInt(2)
                    * job.progress * (f64.One - job.progress);
                finish = F64Vector3D.Lerp(job.origin, job.destination, job.progress)
                    + F64Vector3D.FromRaw(0, height.Raw, 0);
            }
            else
            {
                var distance = F64Vector3D.Distance(start, job.destination);
                finish = distance <= step ? job.destination
                    : F64Vector3D.Lerp(start, job.destination, step / distance);
                job.travel += F64Vector3D.Distance(start, finish);
                var remaining = F64Vector3D.Distance(finish, job.destination);
                job.progress = remaining == f64.Zero ? f64.One : job.travel / (job.travel + remaining);
            }

            IActor victim = null;
            var earliest = f64.FromInt(2);
            var segment = finish - start;
            var lengthSquared = F64Vector3D.Dot(segment, segment);
            var candidates = job.caster.enemies.AsEnumerable();
            if (job.actor != null)
                candidates = host.AllowInterception(job.caster)
                    ? candidates.Concat(new[] { job.actor }) : new[] { job.actor };

            foreach (var candidate in candidates.Distinct().OrderBy(value => value.actorId))
            {
                if (!Alive(candidate) || candidate == job.caster)
                    continue;
                var relative = host.GetTargetPosition(start, candidate) - start;
                var radiusSquared = effect.projectileRadius * effect.projectileRadius;
                var relativeSquared = F64Vector3D.Dot(relative, relative);
                var t = f64.Zero;
                if (candidate is BuildingActor building)
                {
                    if (!IntersectBuilding(start, segment, building, effect.projectileRadius, out t))
                        continue;
                }
                else if (relativeSquared > radiusSquared)
                {
                    if (lengthSquared == f64.Zero)
                        continue;
                    var projection = F64Vector3D.Dot(relative, segment);
                    var discriminant = projection * projection
                        - lengthSquared * (relativeSquared - radiusSquared);
                    if (discriminant < f64.Zero)
                        continue;
                    t = (projection - f64.Sqrt(discriminant)) / lengthSquared;
                    if (t < f64.Zero || t > f64.One)
                        continue;
                }
                if (t < earliest)
                {
                    earliest = t;
                    victim = candidate;
                }
            }

            job.position = victim != null ? start + segment * earliest : finish;
            host.Present(new BattleVisualCommand { kind = BattleVisualKind.MoveBullet, visualId = job.visual,
                position = job.position, targetPosition = job.destination, progress = job.progress,
                sourceActorId = job.caster.actorId, targetActorId = job.actor?.actorId ?? 0 });
            if (victim != null)
            {
                StopJob(job, true, victim);
                hit?.Invoke(job.caster, victim, job.skill, f64.One);
            }
            else if (job.progress >= f64.One || clock >= job.end)
                StopJob(job);
        }

        /// <summary>Remove scheduled work and its visual handle.</summary>
        /// <param name="job">job input.</param>
        /// <param name="impacted">impacted input.</param>
        /// <param name="victim">Actual swept impact recipient.</param>
        private void StopJob(EffectJob job, bool impacted = false, IActor victim = null)
        {
            jobs.Remove(job);
            if (job.visual != 0)
                host.Present(new BattleVisualCommand { kind = BattleVisualKind.Stop, visualId = job.visual,
                    position = job.position, sourceActorId = job.caster.actorId,
                    targetActorId = victim?.actorId ?? job.actor?.actorId ?? 0, impacted = impacted });
        }
    }
    /// <summary>EffectChange runtime data.</summary>
    public sealed class EffectChange
    {
        /// <summary>Source-granted skill identity.</summary>
        public int grantedSkill
        { get; set; }

        /// <summary>Learned rank before the grant.</summary>
        public int previousLevel
        { get; set; }


        /// <summary>actor owned by this effect instance.</summary>
        public IActor actor
        { get; set; }

        /// <summary>caster owned by this effect instance.</summary>
        public IActor caster
        { get; set; }

        /// <summary>source owned by this effect instance.</summary>
        public long source
        { get; set; }

        /// <summary>modifier owned by this effect instance.</summary>
        public long modifier
        { get; set; }

        /// <summary>visual owned by this effect instance.</summary>
        public long visual
        { get; set; }

        /// <summary>property owned by this effect instance.</summary>
        public int property
        { get; set; }

        /// <summary>status owned by this effect instance.</summary>
        public int status
        { get; set; }

        /// <summary>hostility owned by this effect instance.</summary>
        public bool hostility
        { get; set; }

        /// <summary>set owned by this effect instance.</summary>
        public bool set
        { get; set; }

        /// <summary>previous owned by this effect instance.</summary>
        public f64 previous
        { get; set; }

        /// <summary>expires owned by this effect instance.</summary>
        public f64 expires
        { get; set; }
    }

    /// <summary>EffectJob runtime data.</summary>
    public sealed class EffectJob
    {
        /// <summary>Projectile configuration.</summary>
        public BattleEffectDefinition definition
        { get; set; }

        /// <summary>Launch position.</summary>
        public F64Vector3D origin
        { get; set; }

        /// <summary>Last known destination.</summary>
        public F64Vector3D destination
        { get; set; }

        /// <summary>Travelled linear distance.</summary>
        public f64 travel
        { get; set; }

        /// <summary>Initial flight distance.</summary>
        public f64 flightDistance
        { get; set; }

        /// <summary>Current flight progress.</summary>
        public f64 progress
        { get; set; }

        /// <summary>Launch clock.</summary>
        public f64 started
        { get; set; }



        /// <summary>actor owned by this effect instance.</summary>
        public IActor actor
        { get; set; }

        /// <summary>caster owned by this effect instance.</summary>
        public IActor caster
        { get; set; }

        /// <summary>source owned by this effect instance.</summary>
        public long source
        { get; set; }

        /// <summary>next owned by this effect instance.</summary>
        public f64 next
        { get; set; }

        /// <summary>interval owned by this effect instance.</summary>
        public f64 interval
        { get; set; }

        /// <summary>end owned by this effect instance.</summary>
        public f64 end
        { get; set; }

        /// <summary>action owned by this effect instance.</summary>
        public Action action
        { get; set; }

        /// <summary>projectile owned by this effect instance.</summary>
        public bool projectile
        { get; set; }

        /// <summary>speed owned by this effect instance.</summary>
        public f64 speed
        { get; set; }

        /// <summary>position owned by this effect instance.</summary>
        public F64Vector3D position
        { get; set; }

        /// <summary>skill owned by this effect instance.</summary>
        public int skill
        { get; set; }

        /// <summary>visual owned by this effect instance.</summary>
        public long visual
        { get; set; }
    }

    /// <summary>EffectModifier runtime data.</summary>
    public sealed class EffectModifier : IPropertyModifier
    {

        /// <summary>modifierId owned by this effect instance.</summary>
        public long modifierId
        { get; set; }

        /// <summary>sourceInstanceId owned by this effect instance.</summary>
        public long sourceInstanceId
        { get; set; }

        /// <summary>propertyId owned by this effect instance.</summary>
        public int propertyId
        { get; set; }

        /// <summary>operation owned by this effect instance.</summary>
        public PropertyModifierOperation operation
        { get; set; }

        /// <summary>value owned by this effect instance.</summary>
        public f64 value
        { get; set; }
    }

    /// <summary>EffectBuff runtime data.</summary>
    public sealed class EffectBuff : IBuff
    {

        /// <summary>ownerActorId owned by this effect instance.</summary>
        public int ownerActorId
        {
            get
            {
                return actor.actorId;
            }
        }

        /// <summary>casterActorId owned by this effect instance.</summary>
        public int casterActorId
        {
            get
            {
                return caster.actorId;
            }
        }

        /// <summary>runtime owned by this effect instance.</summary>
        public BattleEffectRuntime runtime
        { get; set; }

        /// <summary>actor owned by this effect instance.</summary>
        public IActor actor
        { get; set; }

        /// <summary>caster owned by this effect instance.</summary>
        public IActor caster
        { get; set; }

        /// <summary>instanceId owned by this effect instance.</summary>
        public long instanceId
        { get; set; }

        /// <summary>buffId owned by this effect instance.</summary>
        public int buffId
        { get; set; }

        /// <summary>sourceInstanceId owned by this effect instance.</summary>
        public long sourceInstanceId
        { get; set; }

        /// <summary>stackCount owned by this effect instance.</summary>
        public int stackCount
        { get; set; }

        /// <summary>maxStackCount owned by this effect instance.</summary>
        public int maxStackCount
        { get; set; }

        /// <summary>isPermanent owned by this effect instance.</summary>
        public bool isPermanent
        { get; set; }

        /// <summary>isDispellable owned by this effect instance.</summary>
        public bool isDispellable
        { get; set; }

        /// <summary>expires owned by this effect instance.</summary>
        public f64 expires
        { get; set; }

        /// <summary>remainingDuration owned by this effect instance.</summary>
        public f64 remainingDuration
        { get; set; }

        /// <summary>definition owned by this effect instance.</summary>
        public BattleBuffDefinition definition
        { get; set; }
    }

}
