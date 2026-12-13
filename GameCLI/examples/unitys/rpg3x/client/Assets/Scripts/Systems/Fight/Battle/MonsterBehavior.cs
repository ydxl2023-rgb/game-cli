using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Behavior;

namespace Oathx.Battle
{
    /// <summary>Composes observable monster decisions using the shared behavior runtime.</summary>
    public static class MonsterBehavior
    {
        /// <summary>Bind one independent tree to the world's explicit combat operations.</summary>
        /// <param name="actor">Controlled logical actor.</param>
        /// <param name="canAct">Whether life and control effects permit decisions.</param>
        /// <param name="isCasting">Whether a logical skill is executing.</param>
        /// <param name="select">Choose an eligible skill and target.</param>
        /// <param name="inRange">Test the selected skill range.</param>
        /// <param name="chase">Advance pursuit until range is reached or the target is lost.</param>
        /// <param name="cast">Start the selected logical skill.</param>
        /// <param name="stop">Cancel owned movement.</param>
        /// <param name="approach">Optional entry route completed before combat selection.</param>
        /// <returns>An actor-owned decision agent.</returns>
        public static BehaviorAIAgent Create(IActor actor, Func<bool> canAct, Func<bool> isCasting,
            Func<bool> select, Func<bool> inRange, Func<f64, BehaviorStatus> chase,
            Func<BehaviorStatus> cast, Action stop, Func<f64, BehaviorStatus> approach = null)
        {
            var conditions = new Dictionary<string, Func<bool>>
            {
                { "CannotAct", () => !canAct() },
                { "IsCasting", isCasting },
                { "CanDecide", canAct },
                { "InRange", inRange }
            };

            var actions = new Dictionary<string, Func<f64, BehaviorStatus>>
            {
                { "Stop", delta =>
                    {
                        stop();

                        return BehaviorStatus.Running;
                    }
                },
                { "Select", delta =>
                    {
                        if (select())
                            return BehaviorStatus.Success;

                        stop();

                        return BehaviorStatus.Failure;
                    }
                },
                { "Approach", approach ?? (delta => BehaviorStatus.Success) },
                { "Chase", chase },
                { "Cast", delta => cast() }
            };

            var binding = new Binding(conditions, actions, stop);
            var service = CreateService();
            if (!service.TryCreate(CreateDefinition(), binding, out var tree, out var errors))
                throw new InvalidOperationException(string.Join("; ", errors.Select(value => value.message)));

            return new BehaviorAIAgent(actor, tree);
        }

        /// <summary>Expose the same capability catalog to tools and validation.</summary>
        /// <returns>A service containing the monster leaf schemas.</returns>
        public static BehaviorService CreateService()
        {
            var service = new BehaviorService();
            foreach (string type in new[] { "CannotAct", "IsCasting", "CanDecide", "InRange" })
            {
                service.RegisterLeaf(new BehaviorLeafDescriptor
                {
                    type = type,
                    kind = BehaviorNodeKind.Condition,
                    domain = BehaviorDomain.Actor,
                    description = type
                });
            }

            foreach (string type in new[] { "Stop", "Select", "Chase", "Cast", "Approach" })
            {
                service.RegisterLeaf(new BehaviorLeafDescriptor
                {
                    type = type,
                    kind = BehaviorNodeKind.Action,
                    domain = BehaviorDomain.Actor,
                    description = type
                });
            }

            return service;
        }

        /// <summary>Describe the executable tree, including its editor layout.</summary>
        /// <returns>A detached definition suitable for export and inspection.</returns>
        public static BehaviorDefinition CreateDefinition()
        {
            return new BehaviorDefinition
            {
                treeId = "MonsterCombat",
                domain = BehaviorDomain.Actor,
                rootId = "root",
                nodes = new List<BehaviorNodeDefinition>
                {
                    Node("root", BehaviorNodeKind.ReactiveSelector, null, 0, 0, "blocked", "casting", "combat"),
                    Node("blocked", BehaviorNodeKind.Sequence, null, 260, 0, "blockedGuard", "halt"),
                    Node("blockedGuard", BehaviorNodeKind.Condition, "CannotAct", 520, 0),
                    Node("halt", BehaviorNodeKind.Action, "Stop", 520, 120),
                    Node("casting", BehaviorNodeKind.Sequence, null, 260, 240, "castingGuard", "waitCast"),
                    Node("castingGuard", BehaviorNodeKind.Condition, "IsCasting", 520, 240),
                    Node("waitCast", BehaviorNodeKind.Action, "Stop", 520, 360),
                    Node("combat", BehaviorNodeKind.Sequence, null, 260, 480,
                        "combatGuard", "approach", "select", "engage"),
                    Node("combatGuard", BehaviorNodeKind.Condition, "CanDecide", 520, 480),
                    Node("approach", BehaviorNodeKind.Action, "Approach", 520, 540),
                    Node("select", BehaviorNodeKind.Action, "Select", 520, 600),
                    Node("engage", BehaviorNodeKind.Selector, null, 520, 720, "attack", "chase"),
                    Node("attack", BehaviorNodeKind.Sequence, null, 780, 720, "range", "cast"),
                    Node("range", BehaviorNodeKind.Condition, "InRange", 1040, 720),
                    Node("cast", BehaviorNodeKind.Action, "Cast", 1040, 840),
                    Node("chase", BehaviorNodeKind.Action, "Chase", 780, 960)
                }
            };
        }

        /// <summary>Create a stable node with ordered children.</summary>
        /// <param name="id">Node identity.</param>
        /// <param name="kind">Runtime node kind.</param>
        /// <param name="type">Registered leaf capability.</param>
        /// <param name="x">Editor horizontal position.</param>
        /// <param name="y">Editor vertical position.</param>
        /// <param name="children">Execution order.</param>
        /// <returns>A new node definition.</returns>
        private static BehaviorNodeDefinition Node(string id, BehaviorNodeKind kind, string type,
            float x, float y, params string[] children)
        {
            return new BehaviorNodeDefinition
            {
                id = id,
                kind = kind,
                type = type,
                x = x,
                y = y,
                children = children.ToList()
            };
        }

        /// <summary>Bind only the declared monster capabilities.</summary>
        private sealed class Binding : IBehaviorBinding
        {
            /// <summary>Pure condition callbacks.</summary>
            private readonly Dictionary<string, Func<bool>> conditions;

            /// <summary>Logical action callbacks.</summary>
            private readonly Dictionary<string, Func<f64, BehaviorStatus>> actions;

            /// <summary>Release navigation on interrupted pursuit.</summary>
            private readonly Action stop;

            /// <summary>Capture this actor's callbacks.</summary>
            /// <param name="predicates">Pure logical conditions.</param>
            /// <param name="operations">Bound logical actions.</param>
            /// <param name="cleanup">Navigation cancellation.</param>
            public Binding(Dictionary<string, Func<bool>> predicates,
                Dictionary<string, Func<f64, BehaviorStatus>> operations, Action cleanup)
            {
                conditions = predicates;
                actions = operations;
                stop = cleanup;
            }

            /// <summary>Create an independent action activation.</summary>
            /// <param name="node">Registered leaf definition.</param>
            /// <param name="blackboard">Instance values.</param>
            /// <returns>A new action handler.</returns>
            public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
            {
                return new LeafAction(actions[node.type], node.type == "Chase" ? stop : null);
            }

            /// <summary>Create a pure condition evaluator.</summary>
            /// <param name="node">Registered predicate definition.</param>
            /// <param name="blackboard">Instance values.</param>
            /// <returns>A new condition handler.</returns>
            public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
            {
                return new Condition(conditions[node.type]);
            }
        }

        /// <summary>Evaluate a bound logical predicate.</summary>
        private sealed class Condition : IBehaviorCondition
        {
            /// <summary>Actor-local predicate.</summary>
            private readonly Func<bool> evaluate;

            /// <summary>Bind the predicate.</summary>
            /// <param name="predicate">Pure logical query.</param>
            public Condition(Func<bool> predicate)
            {
                evaluate = predicate;
            }

            /// <summary>Read current logical state.</summary>
            /// <returns>Whether the predicate is satisfied.</returns>
            public bool Evaluate()
            {
                return evaluate();
            }
        }

        /// <summary>Adapt a logical action with explicit cancellation cleanup.</summary>
        private sealed class LeafAction : IBehaviorAction
        {
            /// <summary>Fixed-step execution callback.</summary>
            private readonly Func<f64, BehaviorStatus> update;

            /// <summary>Optional movement cleanup.</summary>
            private readonly Action stop;

            /// <summary>Bind execution and cleanup callbacks.</summary>
            /// <param name="execute">Fixed-step operation.</param>
            /// <param name="cleanup">Optional navigation cleanup.</param>
            public LeafAction(Func<f64, BehaviorStatus> execute, Action cleanup)
            {
                update = execute;
                stop = cleanup;
            }

            /// <summary>Work begins on the first logical update.</summary>
            public void Enter()
            {
            }

            /// <summary>Advance the world-owned operation.</summary>
            /// <param name="deltaTime">Fixed simulation seconds.</param>
            /// <returns>Current action result.</returns>
            public BehaviorStatus Update(f64 deltaTime)
            {
                return update(deltaTime);
            }

            /// <summary>Stop pursuit when complete or interrupted.</summary>
            /// <param name="reason">Reason for leaving the action.</param>
            public void Exit(BehaviorExitReason reason)
            {
                stop?.Invoke();
            }
        }
    }
}
