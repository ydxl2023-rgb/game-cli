using System;
using Oathx.Expression;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Behavior
{
    /// <summary>Owns independent execution state for a validated definition.</summary>
    internal sealed class BehaviorTree : IBehaviorTree
    {
        /// <summary>Private validated definition snapshot.</summary>
        private readonly BehaviorDefinition definition;

        /// <summary>Per-node execution storage.</summary>
        private readonly Dictionary<string, State> states = new Dictionary<string, State>();

        /// <summary>Instance-owned blackboard values.</summary>
        private readonly Dictionary<string, BehaviorValue> values = new Dictionary<string, BehaviorValue>();

        /// <summary>Last runtime failure including the responsible node.</summary>
        private string error;

        /// <summary>Optional per-tree expression engine.</summary>
        private IExpressionEngine expressionEngine;

        /// <summary>Current root lifecycle status.</summary>
        public BehaviorStatus status
        { get; private set; }

        /// <summary>Per-node execution storage.</summary>
        private sealed class State
        {
            /// <summary>Precompiled expression execution.</summary>
            public BehaviorExpression expression;

            /// <summary>Definition of this node.</summary>
            public BehaviorNodeDefinition node;

            /// <summary>Last observed node result.</summary>
            public BehaviorStatus status;

            /// <summary>Active child index.</summary>
            public int cursor;

            /// <summary>Accumulated Q32.32 wait time.</summary>
            public long elapsed;

            /// <summary>Duration captured when the wait starts.</summary>
            public long duration;

            /// <summary>Whether the wait has captured its duration.</summary>
            public bool waiting;

            /// <summary>Whether an action requires its matching Exit call.</summary>
            public bool entered;

            /// <summary>Instance-owned action handler.</summary>
            public IBehaviorAction action;

            /// <summary>Instance-owned condition handler.</summary>
            public IBehaviorCondition condition;
        }

        /// <summary>Creates isolated execution state and binds leaf handlers.</summary>
        /// <param name="sourceDefinition">Validated private definition.</param>
        /// <param name="binding">Factories bound to the controlling actor or group.</param>
        internal BehaviorTree(BehaviorDefinition sourceDefinition, IBehaviorBinding binding)
        {
            definition = sourceDefinition;
            foreach (var variable in definition.blackboard)
                values.Add(variable.key, BehaviorService.Copy(variable.initial));
            foreach (var node in definition.nodes)
            {
                var state = new State { node = node };
                if (node.kind == BehaviorNodeKind.Action)
                {
                    state.action = binding.CreateAction(CopyNode(node), this);
                    if (state.action == null)
                        throw new InvalidOperationException("Unknown action: " + node.type);
                }
                if (node.kind == BehaviorNodeKind.Condition)
                {
                    state.condition = binding.CreateCondition(CopyNode(node), this);
                    if (state.condition == null)
                        throw new InvalidOperationException("Unknown condition: " + node.type);
                }
                if (node.kind == BehaviorNodeKind.ExpressionCondition || node.kind == BehaviorNodeKind.ExpressionAction)
                {
                    if (expressionEngine == null)
                        expressionEngine = (binding as IBehaviorExpressionBinding)?.CreateExpressionEngine()
                            ?? new ExpressionEngine();
                    try
                    {
                        state.expression = new BehaviorExpression(expressionEngine, node, this, definition.blackboard);
                    }
                    catch (Exception exception)
                    {
                        throw new InvalidOperationException("Node " + node.id + ": " + exception.Message, exception);
                    }
                }
                states.Add(node.id, state);
            }
        }

        /// <summary>Advances one simulation step and traps node failures.</summary>
        /// <param name="deltaTime">Nonnegative simulation time step.</param>
        /// <returns>The resulting node or root status.</returns>
        public BehaviorStatus Update(f64 deltaTime)
        {
            if (deltaTime.Raw < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (deltaTime.Raw == 0 || (status != BehaviorStatus.Idle && status != BehaviorStatus.Running))
                return status;
            try
            {
                status = Tick(states[definition.rootId], deltaTime);
            }
            catch (Exception exception)
            {
                error = exception.Message;
                AbortAll(BehaviorExitReason.Error);
                status = BehaviorStatus.Error;
            }

            return status;
        }

        /// <summary>Aborts active actions once and latches the stopped state.</summary>
        public void Stop()
        {
            AbortAll(BehaviorExitReason.Aborted);
            status = error == null ? BehaviorStatus.Aborted : BehaviorStatus.Error;
        }

        /// <summary>Aborts execution and resets cursors while preserving blackboard values.</summary>
        public void Reset()
        {
            error = null;
            AbortAll(BehaviorExitReason.Aborted);
            if (error != null)
            {
                status = BehaviorStatus.Error;

                return;
            }
            foreach (var node in definition.nodes)
            {
                var state = states[node.id];
                state.status = BehaviorStatus.Idle;
                state.cursor = 0;
                state.elapsed = 0;
                state.waiting = false;
            }
            error = null;
            status = BehaviorStatus.Idle;
        }

        /// <summary>Reads an independent copy of a declared blackboard value.</summary>
        /// <param name="key">Declared blackboard key.</param>
        /// <param name="value">Independent copy, or null when absent.</param>
        /// <returns>Whether the requested operation succeeded.</returns>
        public bool TryGetValue(string key, out BehaviorValue value)
        {
            BehaviorValue stored;
            bool found = values.TryGetValue(key, out stored);
            value = found ? BehaviorService.Copy(stored) : null;

            return found;
        }

        /// <summary>Validates and copies a value into an existing typed slot.</summary>
        /// <param name="key">Declared blackboard key.</param>
        /// <param name="value">Typed value to copy.</param>
        /// <returns>Whether the requested operation succeeded.</returns>
        public bool TrySetValue(string key, BehaviorValue value)
        {
            BehaviorValue old;
            if (!values.TryGetValue(key, out old) || value == null || old.kind != value.kind)
                return false;
            try
            {
                BehaviorService.CheckValue(value);
            }
            catch (Exception)
            {
                return false;
            }
            values[key] = BehaviorService.Copy(value);

            return true;
        }

        /// <summary>Copies observable state without exposing mutable execution storage.</summary>
        /// <returns>An independent observation snapshot.</returns>
        public BehaviorSnapshot GetSnapshot()
        {
            var snapshot = new BehaviorSnapshot
            {
                treeId = definition.treeId, domain = definition.domain,
                status = status, error = error,
                nodes = new List<BehaviorNodeSnapshot>(), blackboard = new List<BehaviorVariable>()
            };

            foreach (var node in definition.nodes)
                snapshot.nodes.Add(new BehaviorNodeSnapshot { nodeId = node.id, status = states[node.id].status });
            foreach (var variable in definition.blackboard)
                snapshot.blackboard.Add(new BehaviorVariable
                {
                    key = variable.key,
                    initial = BehaviorService.Copy(values[variable.key])
                });

            return snapshot;
        }

        /// <summary>Copies leaf configuration before handing it to external factories.</summary>
        /// <param name="node">Validated private definition.</param>
        /// <returns>A factory-owned copy that cannot modify tree topology.</returns>
        private static BehaviorNodeDefinition CopyNode(BehaviorNodeDefinition node)
        {
            var copy = new BehaviorNodeDefinition
            {
                expression = node.expression, resultKey = node.resultKey,
                id = node.id,
                kind = node.kind,
                type = node.type,
                children = new List<string>(node.children),
                x = node.x,
                y = node.y
            };

            foreach (var parameter in node.parameters)
            {
                copy.parameters.Add(new BehaviorParameter
                {
                    name = parameter.name,
                    key = parameter.key,
                    literal = parameter.literal == null ? null : BehaviorService.Copy(parameter.literal)
                });
            }

            return copy;
        }

        /// <summary>Records a node result and annotates runtime failures.</summary>
        /// <param name="state">Node instance state.</param>
        /// <param name="delta">Simulation time step.</param>
        /// <returns>The resulting node or root status.</returns>
        private BehaviorStatus Tick(State state, f64 delta)
        {
            try
            {
                state.status = Run(state, delta);

                return state.status;
            }
            catch (Exception exception)
            {
                state.status = BehaviorStatus.Error;
                throw new InvalidOperationException("Node " + state.node.id + ": " + exception.Message, exception);
            }
        }

        /// <summary>Executes one node according to its kind.</summary>
        /// <param name="state">Node instance state.</param>
        /// <param name="delta">Simulation time step.</param>
        /// <returns>The resulting node or root status.</returns>
        private BehaviorStatus Run(State state, f64 delta)
        {
            var node = state.node;
            switch (node.kind)
            {
                case BehaviorNodeKind.ExpressionCondition:
                case BehaviorNodeKind.ExpressionAction:
                    return state.expression.Run();
                case BehaviorNodeKind.Condition:
                    return state.condition.Evaluate() ? BehaviorStatus.Success : BehaviorStatus.Failure;
                case BehaviorNodeKind.Action:
                    if (!state.entered)
                    {
                        state.entered = true;
                        state.action.Enter();
                    }
                    var result = state.action.Update(delta);
                    if (result != BehaviorStatus.Running
                        && result != BehaviorStatus.Success
                        && result != BehaviorStatus.Failure)
                        throw new InvalidOperationException("Invalid action result.");
                    if (result != BehaviorStatus.Running)
                    {
                        state.entered = false;
                        state.action.Exit(result == BehaviorStatus.Success
                            ? BehaviorExitReason.Success : BehaviorExitReason.Failure);
                    }
                    return result;
                case BehaviorNodeKind.Wait:
                    if (!state.waiting)
                    {
                        BehaviorParameter duration = node.parameters.Find(item => item.name == "duration");
                        BehaviorValue time = string.IsNullOrEmpty(duration.key)
                            ? duration.literal : values[duration.key];
                        if (time.kind != BehaviorValueKind.Fixed)
                            throw new InvalidOperationException("Duration must be fixed.");
                        state.duration = BehaviorService.ParseFixed(time.value).Raw;
                        if (state.duration < 0)
                            throw new InvalidOperationException("Duration must be nonnegative.");
                        state.waiting = true;
                    }
                    if (delta.Raw >= state.duration - state.elapsed)
                        return BehaviorStatus.Success;
                    state.elapsed += delta.Raw;

                    return BehaviorStatus.Running;
                case BehaviorNodeKind.Inverter:
                    var childResult = Tick(states[node.children[0]], delta);
                    return childResult == BehaviorStatus.Success ? BehaviorStatus.Failure
                        : childResult == BehaviorStatus.Failure ? BehaviorStatus.Success : childResult;
                case BehaviorNodeKind.ReactiveSelector:
                    return Reactive(state, delta);
                default:
                    bool sequence = node.kind == BehaviorNodeKind.Sequence;
                    while (state.cursor < node.children.Count)
                    {
                        var next = Tick(states[node.children[state.cursor]], delta);
                        if (next == BehaviorStatus.Running)
                            return next;
                        if (sequence && next == BehaviorStatus.Failure || !sequence && next == BehaviorStatus.Success)
                            return next;
                        state.cursor++;
                    }
                    return sequence ? BehaviorStatus.Success : BehaviorStatus.Failure;
            }
        }

        /// <summary>Selects the first eligible branch and aborts preempted work.</summary>
        /// <param name="state">Selector instance state.</param>
        /// <param name="delta">Simulation time step.</param>
        /// <returns>The resulting node or root status.</returns>
        private BehaviorStatus Reactive(State state, f64 delta)
        {
            for (int index = 0; index < state.node.children.Count; index++)
            {
                var branch = states[state.node.children[index]];
                bool guarded = branch.node.kind == BehaviorNodeKind.Sequence && branch.node.children.Count > 0
                    && (states[branch.node.children[0]].node.kind == BehaviorNodeKind.Condition
                        || states[branch.node.children[0]].node.kind == BehaviorNodeKind.ExpressionCondition);
                if (guarded && Tick(states[branch.node.children[0]], delta) == BehaviorStatus.Failure)
                    continue;
                if (state.cursor != index || branch.status != BehaviorStatus.Running)
                {
                    Clear(states[state.node.children[state.cursor]]);
                    Clear(branch);
                    state.cursor = index;
                }
                if (guarded && branch.cursor == 0)
                {
                    states[branch.node.children[0]].status = BehaviorStatus.Success;
                    branch.cursor = 1;
                }
                var result = Tick(branch, delta);
                if (result != BehaviorStatus.Failure)
                    return result;
            }
            Clear(states[state.node.children[state.cursor]]);

            return BehaviorStatus.Failure;
        }

        /// <summary>Clears one subtree after canceling any entered actions.</summary>
        /// <param name="state">Subtree to cancel and clear.</param>
        private void Clear(State state)
        {
            if (state.entered)
            {
                state.entered = false;
                state.action.Exit(BehaviorExitReason.Aborted);
            }
            foreach (string child in state.node.children)
                Clear(states[child]);
            if (state.status == BehaviorStatus.Running)
                state.status = BehaviorStatus.Aborted;
            else if (state.status != BehaviorStatus.Error)
                state.status = BehaviorStatus.Idle;
            state.cursor = 0;
            state.elapsed = 0;
            state.waiting = false;
        }

        /// <summary>Releases every active action even when one cleanup throws.</summary>
        /// <param name="reason">Reason delivered to every active action.</param>
        private void AbortAll(BehaviorExitReason reason)
        {
            foreach (var node in definition.nodes)
            {
                var state = states[node.id];
                if (state.entered)
                {
                    state.entered = false;
                    try
                    {
                        state.action.Exit(reason);
                    }
                    catch (Exception exception)
                    {
                        error = (error ?? "") + " Exit: " + exception.Message;
                    }
                    if (state.status != BehaviorStatus.Error)
                        state.status = BehaviorStatus.Aborted;
                }
                if (state.status == BehaviorStatus.Running)
                    state.status = BehaviorStatus.Aborted;
            }
        }
    }
}
