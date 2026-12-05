using System;
using System.Collections.Generic;
using System.Globalization;
using Oathx.Expression;

namespace Oathx.Behavior
{
    /// <summary>Compiles once and refreshes declared scalar inputs before each invocation.</summary>
    internal sealed class BehaviorExpression
    {
        /// <summary>Instance-owned engine state.</summary>
        private readonly IExpressionEngine engine;

        /// <summary>Instance-owned context state.</summary>
        private readonly ExpressionContext context;

        /// <summary>Instance-owned program state.</summary>
        private readonly CompiledExpression program;

        /// <summary>Instance-owned node state.</summary>
        private readonly BehaviorNodeDefinition node;

        /// <summary>Instance-owned blackboard state.</summary>
        private readonly IBehaviorBlackboard blackboard;

        /// <summary>Instance-owned variables state.</summary>
        private readonly IReadOnlyList<string> variables;


        /// <summary>Compile and validate a subject-bound expression without running methods.</summary>
        /// <param name="sourceEngine">Subject-specific engine.</param>
        /// <param name="sourceNode">Expression node.</param>
        /// <param name="sourceBlackboard">Instance blackboard.</param>
        /// <param name="declarations">Declared variable types.</param>
        internal BehaviorExpression(IExpressionEngine sourceEngine, BehaviorNodeDefinition sourceNode,
            IBehaviorBlackboard sourceBlackboard, List<BehaviorVariable> declarations)
        {
            engine = sourceEngine;
            node = sourceNode;
            blackboard = sourceBlackboard;
            context = engine.CreateContext();
            program = engine.Compile(node.expression, node.kind == BehaviorNodeKind.ExpressionCondition
                ? ExpressionMode.Evaluate : ExpressionMode.Execute);
            var types = new Dictionary<string, ExpressionValueKind>();
            foreach (var variable in declarations)
            {
                if (variable.initial.kind != BehaviorValueKind.Vector)
                    types.Add(variable.key, variable.initial.kind == BehaviorValueKind.Boolean
                        ? ExpressionValueKind.Boolean : ExpressionValueKind.Number);
            }
            var info = engine.Inspect(program, types);
            variables = info.variables;
            if (node.kind == BehaviorNodeKind.ExpressionCondition && info.result != ExpressionValueKind.Boolean)
                throw new InvalidOperationException("Expression condition must return Boolean: " + node.id);
            if (!string.IsNullOrEmpty(node.resultKey))
            {
                blackboard.TryGetValue(node.resultKey, out var target);
                if (target.kind == BehaviorValueKind.Vector || info.result !=
                    (target.kind == BehaviorValueKind.Boolean
                        ? ExpressionValueKind.Boolean : ExpressionValueKind.Number))
                    throw new InvalidOperationException("Expression result type mismatch: " + node.id);
            }
        }

        /// <summary>Evaluate once after refreshing input values.</summary>
        /// <returns>Condition result or command completion.</returns>
        public BehaviorStatus Run()
        {
            Refresh();
            var result = engine.Run(program, context);
            if (node.kind == BehaviorNodeKind.ExpressionCondition)
                return result.AsBoolean() ? BehaviorStatus.Success : BehaviorStatus.Failure;
            if (!string.IsNullOrEmpty(node.resultKey))
            {
                blackboard.TryGetValue(node.resultKey, out var destination);
                var value = new BehaviorValue { kind = destination.kind };
                if (destination.kind == BehaviorValueKind.Boolean)
                    value.value = result.AsBoolean().ToString();
                else if (destination.kind == BehaviorValueKind.Fixed)
                    value.value = BehaviorService.FormatFixed(result.AsNumber());
                else if (destination.kind == BehaviorValueKind.Integer)
                {
                    long raw = result.AsNumber().Raw;
                    if ((raw & 4294967295L) != 0)
                        throw new InvalidOperationException("Integer result must be exact.");
                    value.value = checked((int)(raw >> 32)).ToString(CultureInfo.InvariantCulture);
                }
                else
                    throw new InvalidOperationException("Vector expression results are unsupported.");
                if (!blackboard.TrySetValue(node.resultKey, value))
                    throw new InvalidOperationException("Result cannot be written to the declared key.");
            }

            return result.kind == ExpressionValueKind.Boolean && !result.AsBoolean()
                ? BehaviorStatus.Failure : BehaviorStatus.Success;
        }

        /// <summary>Copy scalar blackboard values into reusable expression slots.</summary>
        private void Refresh()
        {
            foreach (var variable in variables)
            {
                blackboard.TryGetValue(variable, out var value);
                context.Set(variable, value.kind == BehaviorValueKind.Boolean
                    ? new ExpressionValue(bool.Parse(value.value))
                    : new ExpressionValue(BehaviorService.ParseFixed(value.value)));
            }
        }
    }
}
