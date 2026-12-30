using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Movement displacement on the XZ plane for one tick. Each actor has at most one input per tick.
    /// </summary>
    public readonly struct FightInput
    {
        /// <summary>
        /// Actor receiving this input.
        /// </summary>
        public int actorId
        { get; }

        /// <summary>
        /// Displacement on the x axis.
        /// </summary>
        public f64 deltaX
        { get; }

        /// <summary>
        /// Displacement on the z axis.
        /// </summary>
        public f64 deltaZ
        { get; }

        /// <summary>
        /// Capture movement for one tick.
        /// </summary>
        /// <param name="targetActorId">Target actor identifier.</param>
        /// <param name="movementX">Displacement on x.</param>
        /// <param name="movementZ">Displacement on z.</param>
        public FightInput(int targetActorId, f64 movementX, f64 movementZ)
        {
            actorId = targetActorId;
            deltaX = movementX;
            deltaZ = movementZ;
        }
    }

    /// <summary>
    /// Visual operation emitted by the simulation.
    /// </summary>
    public enum RenderOp
    {
        /// <summary>
        /// Instantiate the actor view.
        /// </summary>
        Spawn,

        /// <summary>
        /// Apply a simulated position.
        /// </summary>
        Move,

        /// <summary>
        /// Release the actor view.
        /// </summary>
        Despawn,

        /// <summary>
        /// Apply a full pose sample.
        /// </summary>
        Pose,

        /// <summary>
        /// Update continuous locomotion.
        /// </summary>
        Locomotion,

        /// <summary>
        /// Play an explicit animation state.
        /// </summary>
        PlayAnimation,

        /// <summary>Consume a simulation timeline event.</summary>
        SkillEvent,

        /// <summary>Release presentation belonging to a finished execution.</summary>
        SkillEnd,

        /// <summary>Static battle effect presentation.</summary>
        BattleVisual,

        /// <summary>Publish authoritative calendar state.</summary>
        WorldTime,

        /// <summary>Play the terminal death presentation.</summary>
        Death,

        /// <summary>Play the authored reaction on a confirmed direct-hit recipient.</summary>
        Hit,

        /// <summary>Authoritative health sample.</summary>
        Health,

        /// <summary>Restore an existing fallen actor before its new pose is applied.</summary>
        Revive,

        /// <summary>Changed overhead gauges.</summary>
        Vitals,

        /// <summary>One resolved hit or heal.</summary>
        CombatText,

        /// <summary>Play the struck unit's own reaction independently of the attacker's effects.</summary>
        Reaction,

        /// <summary>Confirmed talent activation or impact.</summary>
        Talent,

        /// <summary>Return to the armed stance at the end of a rush.</summary>
        ChargeContact
    }

    /// <summary>Resource properties for a combatant. Mana retains its original property key.</summary>
    public enum BattlePower
    {
        None,
        Mana = 52,
        Rage = 547,
        Energy = 548
    }

    /// <summary>Per-mille gauges or a signed health change. No actor references cross threads.</summary>
    public struct CombatReadout
    {
        public BattlePower power;
        public BattleDamageFlags flags;
        public int amount;
        public bool starvation;
        public ushort life;
        public ushort shield;
        public ushort resource;
        public ushort experience;
        public bool boss;
        public bool visible;

        /// <summary>Ignore changes too small to display.</summary>
        public bool Matches(CombatReadout other)
        {
            return life == other.life && shield == other.shield && power == other.power
                && resource == other.resource && experience == other.experience
                && boss == other.boss && visible == other.visible;
        }
    }

    /// <summary>
    /// Presentation update for one actor.
    /// </summary>
    public readonly struct RenderCommand
    {
        /// <summary>
        /// Operation applied to the actor view.
        /// </summary>
        public RenderOp op
        { get; }

        /// <summary>
        /// Actor targeted by the command.
        /// </summary>
        public int actorId
        { get; }

        /// <summary>Source actor whose authored reaction belongs to a hit.</summary>
        public int sourceActorId
        { get; }

        /// <summary>Presentation key from the talent tree.</summary>
        public int talentId { get; }

        /// <summary>Target a confirmed talent independently of the weapon animation.</summary>
        public RenderCommand(int talent, int source, int target)
            : this(RenderOp.Talent, target, default, default, default, null, source: source)
        {
            talentId = talent;
        }

        /// <summary>Snapshot a persistent talent effect without retaining the mutable buff.</summary>
        public RenderCommand(TalentBuff buff)
            : this(RenderOp.Talent, buff.ownerActorId, default, default, default, null,
                execution: buff.instanceId, source: buff.casterActorId)
        {
            talentId = buff.buffId;
        }

        /// <summary>Current health.</summary>
        public f64 health { get; }

        /// <summary>Optional overhead presentation sample.</summary>
        public CombatReadout readout { get; }

        /// <summary>Copy the latest gauge values or a single hit into the frame.</summary>
        public RenderCommand(RenderOp operation, int id, CombatReadout sample)
            : this(operation, id, default, default, 0)
        {
            readout = sample;
        }

        /// <summary>Maximum health.</summary>
        public f64 maxHealth { get; }

        /// <summary>Factory identity carried by spawn commands.</summary>
        public int actorType
        { get; }

        /// <summary>
        /// Absolute simulation x coordinate.
        /// </summary>
        public f64 x
        { get; }

        /// <summary>
        /// Absolute simulation z coordinate.
        /// </summary>
        public f64 z
        { get; }

        /// <summary>
        /// Full position sample.
        /// </summary>
        public F64Vector3D position
        { get; }

        /// <summary>
        /// Facing direction.
        /// </summary>
        public F64Vector3D direction
        { get; }

        /// <summary>
        /// Locomotion parameter.
        /// </summary>
        public f64 speed
        { get; }

        /// <summary>Use the walking gait for this locomotion sample.</summary>
        public bool walking
        { get; }

        /// <summary>
        /// Animator state name.
        /// </summary>
        public string animationName
        { get; }

        /// <summary>Actor-local execution identity.</summary>
        public long executionId
        { get; }

        /// <summary>Simulation event payload.</summary>
        public SkillFrameEvent frameEvent
        { get; }

        /// <summary>Detached static battle visual payload.</summary>
        public BattleVisualCommand battleVisual
        { get; }

        /// <summary>Authoritative calendar sample.</summary>
        public WorldTime worldTime
        { get; }

        /// <summary>Whether execution ended by cancellation.</summary>
        public bool interrupted
        { get; }

        /// <summary>
        /// Record an actor update.
        /// </summary>
        /// <param name="operation">Visual operation.</param>
        /// <param name="targetActorId">Target actor identifier.</param>
        /// <param name="positionX">Absolute x coordinate.</param>
        /// <param name="positionZ">Absolute z coordinate.</param>
        /// <param name="type">Factory identity for spawn commands.</param>
        internal RenderCommand(RenderOp operation, int targetActorId, f64 positionX, f64 positionZ, int type = 0)
        {
            op = operation;
            talentId = 0;
            actorId = targetActorId;
            readout = default;
            actorType = type;
            sourceActorId = 0;
            health = default;
            maxHealth = default;
            x = positionX;
            z = positionZ;
            position = default;
            direction = default;
            speed = default;
            walking = false;
            animationName = null;
            executionId = 0;
            frameEvent = default;
            interrupted = false;
            battleVisual = null;
            worldTime = default;
        }

        /// <summary>
        /// Capture a typed presentation command.
        /// </summary>
        /// <param name="operation">Operation.</param>
        /// <param name="id">Actor identity.</param>
        /// <param name="point">Position sample.</param>
        /// <param name="heading">Facing direction.</param>
        /// <param name="value">Speed parameter.</param>
        /// <param name="state">Animation state.</param>
        /// <param name="execution">Actor-local execution identity.</param>
        /// <param name="entry">Timeline event payload.</param>
        /// <param name="cancelled">Whether execution was interrupted.</param>
        /// <param name="visual">Static effect presentation payload.</param>
        /// <param name="calendar">Immutable calendar sample.</param>
        /// <param name="source">Source actor for confirmed hits.</param>
        /// <param name="currentHealth">Current logical health.</param>
        /// <param name="maximumHealth">Maximum logical health.</param>
        /// <param name="walk">Select the walking gait.</param>
        private RenderCommand(RenderOp operation, int id, F64Vector3D point, F64Vector3D heading,
            f64 value, string state, long execution = 0, SkillFrameEvent entry = default,
            bool cancelled = false, BattleVisualCommand visual = null, WorldTime calendar = default, int source = 0,
            f64 currentHealth = default, f64 maximumHealth = default, bool walk = false)
        {
            op = operation;
            talentId = 0;
            actorId = id;
            readout = default;
            actorType = 0;
            sourceActorId = source;
            health = currentHealth;
            maxHealth = maximumHealth;
            position = point;
            direction = heading;
            speed = value;
            walking = walk;
            animationName = state;
            executionId = execution;
            frameEvent = entry;
            interrupted = cancelled;
            battleVisual = visual;
            worldTime = calendar;
            x = point.X;
            z = point.Z;
        }

        /// <summary>Publish logical health for presentation.</summary>
        /// <param name="actorId">Target identity.</param>
        /// <param name="current">Current health.</param>
        /// <param name="maximum">Maximum health.</param>
        /// <returns>Immutable health command.</returns>
        public static RenderCommand CreateHealth(int actorId, f64 current, f64 maximum)
        {
            return new RenderCommand(RenderOp.Health, actorId, default, default, default, null,
                currentHealth: current, maximumHealth: maximum);
        }

        /// <summary>Capture a confirmed direct hit independently of animation callbacks.</summary>
        /// <param name="targetActorId">Actual recipient.</param>
        /// <param name="sourceActorId">Attacking actor.</param>
        /// <param name="executionId">Source skill execution.</param>
        /// <param name="entry">Authored hit frame.</param>
        /// <returns>Recipient reaction command.</returns>
        public static RenderCommand CreateHit(int targetActorId, int sourceActorId,
            long executionId, SkillFrameEvent entry)
        {
            return new RenderCommand(RenderOp.Hit, targetActorId, default, default, default, null,
                executionId, entry, source: sourceActorId);
        }

        /// <summary>Notify presentation of an authoritative death once.</summary>
        /// <param name="actorId">Dead logical actor.</param>
        /// <returns>A terminal presentation command.</returns>
        public static RenderCommand CreateDeath(int actorId)
        {
            return new RenderCommand(RenderOp.Death, actorId, default, default, default, null);
        }

        /// <summary>Reset death and dissolve presentation on an existing hero.</summary>
        /// <param name="actorId">Returning hero identity.</param>
        /// <returns>Ordered revival command.</returns>
        public static RenderCommand CreateRevive(int actorId)
        {
            return new RenderCommand(RenderOp.Revive, actorId, default, default, default, null);
        }

        /// <summary>Capture a calendar update without an actor target.</summary>
        /// <param name="value">Authoritative calendar sample.</param>
        /// <returns>Calendar frame command.</returns>
        public static RenderCommand CreateWorldTime(WorldTime value)
        {
            return new RenderCommand(RenderOp.WorldTime, 0, default, default, default, null, calendar: value);
        }

        /// <summary>Capture a logical static effect presentation command.</summary>
        /// <param name="visual">Resolved presentation payload.</param>
        /// <returns>A frame command with no gameplay callback.</returns>
        public static RenderCommand CreateBattleVisual(BattleVisualCommand visual)
        {
            return new RenderCommand(RenderOp.BattleVisual, visual.targetActorId, default, default,
                default, null, visual: visual);
        }

        /// <summary>Create execution animation playback.</summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="executionId">Execution identity.</param>
        /// <param name="animation">Animation state.</param>
        /// <param name="speed">Playback multiplier.</param>
        /// <returns>Animation command.</returns>
        public static RenderCommand CreateSkillAnimation(int actorId, long executionId, string animation, f64 speed)
        {
            return new RenderCommand(RenderOp.PlayAnimation, actorId, default, default, speed, animation, executionId);
        }

        /// <summary>Create a timeline event presentation command.</summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="executionId">Execution identity.</param>
        /// <param name="evt">Simulation event.</param>
        /// <returns>Event command.</returns>
        public static RenderCommand CreateSkillEvent(int actorId, long executionId, SkillFrameEvent evt)
        {
            return new RenderCommand(RenderOp.SkillEvent, actorId, default, default, default, null, executionId, evt);
        }

        /// <summary>Release execution presentation.</summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="executionId">Execution identity.</param>
        /// <param name="interrupted">Whether execution was cancelled.</param>
        /// <returns>Completion command.</returns>
        public static RenderCommand CreateSkillEnd(int actorId, long executionId, bool interrupted)
        {
            return new RenderCommand(RenderOp.SkillEnd, actorId, default, default, default, null,
                executionId, default, interrupted);
        }

        /// <summary>
        /// Create a full pose sample.
        /// </summary>
        /// <param name="id">Actor identity.</param>
        /// <param name="position">World position.</param>
        /// <param name="direction">Facing direction.</param>
        /// <returns>Pose command.</returns>
        public static RenderCommand CreatePose(int id, F64Vector3D position, F64Vector3D direction)
        {
            return new RenderCommand(RenderOp.Pose, id, position, direction, default, null);
        }

        /// <summary>
        /// Create a continuous locomotion parameter update.
        /// </summary>
        /// <param name="id">Actor identity.</param>
        /// <param name="speed">Animation speed parameter.</param>
        /// <param name="walk">Use the walking gait while moving.</param>
        /// <returns>Locomotion command.</returns>
        public static RenderCommand CreateLocomotion(int id, f64 speed, bool walk = false)
        {
            return new RenderCommand(RenderOp.Locomotion, id, default, default, speed, null, walk: walk);
        }

        /// <summary>Stop the rush animation without cancelling its remaining timeline events.</summary>
        public static RenderCommand CreateChargeContact(int id, long executionId)
        {
            return new RenderCommand(RenderOp.ChargeContact, id, default, default, default, null, executionId);
        }

        /// <summary>Fit the authored reaction clip to the authoritative recovery interval.</summary>
        public static RenderCommand CreateReaction(int actorId, f64 duration)
        {
            return new RenderCommand(RenderOp.Reaction, actorId, default, default, duration, null);
        }

        /// <summary>
        /// Create an explicit animation playback command.
        /// </summary>
        /// <param name="id">Actor identity.</param>
        /// <param name="animationName">Animator state name.</param>
        /// <returns>Animation command.</returns>
        public static RenderCommand CreateAnimation(int id, string animationName)
        {
            if (string.IsNullOrWhiteSpace(animationName))
                throw new System.ArgumentException("Animation state is required.", nameof(animationName));

            return new RenderCommand(RenderOp.PlayAnimation, id, default, default, default, animationName);
        }

    }

    /// <summary>
    /// Deliver these ordered batches to the presentation layer on its own schedule.
    /// </summary>
    public sealed class FightFrame
    {
        /// <summary>
        /// Fight producing this frame.
        /// </summary>
        public int fightId
        { get; }

        /// <summary>
        /// Frame sequence starting at zero.
        /// </summary>
        public long tick
        { get; }

        /// <summary>
        /// Ordered presentation commands.
        /// </summary>
        public IReadOnlyList<RenderCommand> commands
        { get; }

        /// <summary>
        /// Publish a read-only command batch.
        /// </summary>
        /// <param name="sourceFightId">Positive fight identifier.</param>
        /// <param name="frameTick">Input frame number.</param>
        /// <param name="renderCommands">Ordered actor updates.</param>
        public FightFrame(int sourceFightId, long frameTick, RenderCommand[] renderCommands)
        {
            fightId = sourceFightId;
            tick = frameTick;
            commands = System.Array.AsReadOnly((RenderCommand[])renderCommands.Clone());
        }
    }
}
