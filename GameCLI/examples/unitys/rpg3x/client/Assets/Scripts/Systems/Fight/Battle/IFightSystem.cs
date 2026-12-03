using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Owns multiple independent fight runtimes. The host serializes creation and destruction.</summary>
    public interface IFightSystem
    {
        /// <summary>Create an independent fight runtime.</summary>
        /// <param name="fightId">Positive fight identifier.</param>
        /// <param name="actorIds">Unique positive actor identifiers.</param>
        /// <returns>Independent battle runtime handle.</returns>
        IFightRuntime CreateFight(int fightId, IReadOnlyList<int> actorIds);

        /// <summary>Create a fight with an explicit fixed simulation step.</summary>
        /// <param name="fightId">Positive fight identifier.</param>
        /// <param name="actorIds">Unique positive actor identifiers, initially on team zero.</param>
        /// <param name="deltaTime">Positive fixed simulation seconds per step.</param>
        /// <returns>Independent runtime handle.</returns>
        IFightRuntime CreateFight(int fightId, IReadOnlyList<int> actorIds, f64 deltaTime);

        /// <summary>Release one runtime and publish actor removals.</summary>
        /// <param name="runtime">Runtime returned by CreateFight.</param>
        /// <param name="frame">Final presentation frame containing actor removals.</param>
        /// <returns>True for an owned live runtime; false for a foreign, stale or already destroyed handle.</returns>
        bool DestroyFight(IFightRuntime runtime, out FightFrame frame);
    }

    /// <summary>Movement displacement on the XZ plane for one tick. Each actor has at most one input per tick.</summary>
    public readonly struct FightInput
    {
        /// <summary>Actor receiving this input.</summary>
        public int actorId
        { get; }

        /// <summary>Displacement on the x axis.</summary>
        public f64 deltaX
        { get; }

        /// <summary>Displacement on the z axis.</summary>
        public f64 deltaZ
        { get; }

        /// <summary>Capture movement for one tick.</summary>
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

    /// <summary>Visual operation emitted by the simulation.</summary>
    public enum RenderOp
    {
        /// <summary>Instantiate the actor view.</summary>
        Spawn,

        /// <summary>Apply a simulated position.</summary>
        Move,

        /// <summary>Release the actor view.</summary>
        Despawn
    }

    /// <summary>Presentation update for one actor.</summary>
    public readonly struct RenderCommand
    {
        /// <summary>Operation applied to the actor view.</summary>
        public RenderOp op
        { get; }

        /// <summary>Actor targeted by the command.</summary>
        public int actorId
        { get; }

        /// <summary>Absolute simulation x coordinate.</summary>
        public f64 x
        { get; }

        /// <summary>Absolute simulation z coordinate.</summary>
        public f64 z
        { get; }

        /// <summary>Record an actor update.</summary>
        /// <param name="operation">Visual operation.</param>
        /// <param name="targetActorId">Target actor identifier.</param>
        /// <param name="positionX">Absolute x coordinate.</param>
        /// <param name="positionZ">Absolute z coordinate.</param>
        internal RenderCommand(RenderOp operation, int targetActorId, f64 positionX, f64 positionZ)
        {
            op = operation;
            actorId = targetActorId;
            x = positionX;
            z = positionZ;
        }
    }

    /// <summary>Deliver these ordered batches to the presentation layer on its own schedule.</summary>
    public sealed class FightFrame
    {
        /// <summary>Fight producing this frame.</summary>
        public int fightId
        { get; }

        /// <summary>Frame sequence starting at zero.</summary>
        public long tick
        { get; }

        /// <summary>Ordered presentation commands.</summary>
        public IReadOnlyList<RenderCommand> commands
        { get; }

        /// <summary>Publish a read-only command batch.</summary>
        /// <param name="sourceFightId">Positive fight identifier.</param>
        /// <param name="frameTick">Input frame number.</param>
        /// <param name="renderCommands">Ordered actor updates.</param>
        internal FightFrame(int sourceFightId, long frameTick, RenderCommand[] renderCommands)
        {
            fightId = sourceFightId;
            tick = frameTick;
            commands = System.Array.AsReadOnly(renderCommands);
        }
    }
}
