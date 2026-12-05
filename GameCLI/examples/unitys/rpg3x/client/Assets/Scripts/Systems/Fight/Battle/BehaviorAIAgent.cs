using System;
using Oathx.Behavior;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Adapts an independently bound behavior tree to the existing actor AI contract.
    /// </summary>
    public sealed class BehaviorAIAgent : IAIAgent
    {
        /// <summary>
        /// Whether simulation should advance this instance.
        /// </summary>
        private bool active = true;

        /// <summary>
        /// Actor controlled by the binding used to create this agent.
        /// </summary>
        public IActor owner
        { get; }

        /// <summary>
        /// Tree handle for typed blackboard access and observation.
        /// </summary>
        public IBehaviorTree tree
        { get; }

        /// <summary>
        /// Disabling aborts active actions immediately; enabling resumes on the next update.
        /// </summary>
        public bool enabled
        {
            get
            {
                return active;
            }
            set
            {
                if (active && !value)
                    tree.Stop();
                active = value;
            }
        }

        /// <summary>
        /// Bind an actor to a uniquely owned execution instance.
        /// </summary>
        /// <param name="actor">Owner used when creating the tree binding.</param>
        /// <param name="instance">Tree instance that must not be shared with another agent.</param>
        public BehaviorAIAgent(IActor actor, IBehaviorTree instance)
        {
            owner = actor ?? throw new ArgumentNullException(nameof(actor));
            tree = instance ?? throw new ArgumentNullException(nameof(instance));
        }

        /// <summary>
        /// Advance once, restarting completed trees only on a subsequent simulation frame.
        /// </summary>
        /// <param name="deltaTime">Nonnegative fixed simulation seconds.</param>
        public void Update(f64 deltaTime)
        {
            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            if (active && deltaTime > f64.Zero && tree.status != BehaviorStatus.Error)
            {
                if (tree.status == BehaviorStatus.Success || tree.status == BehaviorStatus.Failure
                    || tree.status == BehaviorStatus.Aborted)
                    tree.Reset();

                tree.Update(deltaTime);
            }
        }

        /// <summary>
        /// Abort transient work and reset execution while retaining declared blackboard values.
        /// </summary>
        public void Reset()
        {
            tree.Reset();
        }
    }
}
