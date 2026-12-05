using System;
using System.Collections.Generic;

namespace Oathx.Expression
{
    /// <summary>Detached method signature for configuration authors and tools.</summary>
    public sealed class ExpressionFunctionInfo
    {
        /// <summary>Case-sensitive registered identifier.</summary>
        public string name
        { get; }

        /// <summary>Query or state-changing command permission.</summary>
        public ExpressionFunctionKind kind
        { get; }

        /// <summary>Declared return type.</summary>
        public ExpressionValueKind result
        { get; }

        /// <summary>Immutable ordered argument types.</summary>
        public IReadOnlyList<ExpressionValueKind> parameters
        { get; }

        /// <summary>Copy a live registration into detached metadata.</summary>
        /// <param name="method">Registration to copy.</param>
        internal ExpressionFunctionInfo(ExpressionMethod method)
        {
            name = method.name;
            kind = method.kind;
            result = method.result;
            parameters = Array.AsReadOnly((ExpressionValueKind[])method.parameters.Clone());
        }
    }

    /// <summary>Statically inferred program type and required variable identifiers.</summary>
    public sealed class ExpressionProgramInfo
    {
        /// <summary>Result inferred without invoking any host callback.</summary>
        public ExpressionValueKind result
        { get; }

        /// <summary>Unique required variables in first-use order.</summary>
        public IReadOnlyList<string> variables
        { get; }

        /// <summary>Capture immutable inspection results.</summary>
        /// <param name="resultKind">Inferred result type.</param>
        /// <param name="names">Variables discovered in source order.</param>
        internal ExpressionProgramInfo(ExpressionValueKind resultKind, List<string> names)
        {
            result = resultKind;
            variables = Array.AsReadOnly(names.ToArray());
        }
    }

    /// <summary>Type-checks compiled instructions without evaluating values or methods.</summary>
    internal static class ExpressionInspector
    {
        /// <summary>Infer types on the complete right-hand paths of short-circuit branches.</summary>
        /// <param name="engine">Program owner.</param>
        /// <param name="program">Compiled instruction stream.</param>
        /// <param name="variables">Available variable type declarations.</param>
        /// <returns>Result type and required variable names.</returns>
        internal static ExpressionProgramInfo Inspect(ExpressionEngine engine, CompiledExpression program,
            IReadOnlyDictionary<string, ExpressionValueKind> variables)
        {
            if (!ReferenceEquals(program.owner, engine))
                throw new ArgumentException("Expression belongs to a different engine.");
            var stack = new ExpressionValueKind[program.instructions.Length + 1];
            var names = new List<string>();
            int top = 0;
            foreach (var instruction in program.instructions)
            {
                try
                {
                    switch (instruction.op)
                    {
                        case ExpressionOp.Literal:
                            stack[top++] = instruction.literal.kind;
                            break;
                        case ExpressionOp.Variable:
                            string name = engine.VariableName(instruction.operand);
                            if (!variables.TryGetValue(name, out var type) || type == ExpressionValueKind.Void
                                || !Enum.IsDefined(typeof(ExpressionValueKind), type))
                                throw new InvalidOperationException("Variable is not declared: " + name);
                            if (!names.Contains(name))
                                names.Add(name);
                            stack[top++] = type;
                            break;
                        case ExpressionOp.Call:
                            var method = engine.FindMethod(instruction.method.name);
                            if (program.mode == ExpressionMode.Evaluate
                                && method.kind != ExpressionFunctionKind.Query)
                                throw new InvalidOperationException("Command is forbidden in a query: " + method.name);
                            if (instruction.operand != method.parameters.Length)
                                throw new InvalidOperationException("Argument count changed: " + method.name);
                            int start = top - instruction.operand;
                            for (int index = 0; index < instruction.operand; index++)
                                Require(stack[start + index], method.parameters[index]);
                            stack[start] = method.result;
                            top = start + 1;
                            break;
                        case ExpressionOp.AndBranch:
                        case ExpressionOp.OrBranch:
                            Require(stack[--top], ExpressionValueKind.Boolean);
                            break;
                        case ExpressionOp.Boolean:
                        case ExpressionOp.Not:
                            Require(stack[top - 1], ExpressionValueKind.Boolean);
                            break;
                        case ExpressionOp.Positive:
                        case ExpressionOp.Negative:
                            Require(stack[top - 1], ExpressionValueKind.Number);
                            break;
                        default:
                            var right = stack[--top];
                            var left = stack[top - 1];
                            bool equality = instruction.op == ExpressionOp.Equal
                                || instruction.op == ExpressionOp.NotEqual;
                            if (equality)
                            {
                                if (left == ExpressionValueKind.Void || right != left)
                                    throw new InvalidOperationException("Equality requires matching concrete types.");
                            }
                            else
                            {
                                Require(left, ExpressionValueKind.Number);
                                Require(right, ExpressionValueKind.Number);
                            }
                            bool comparison = equality || instruction.op == ExpressionOp.Less
                                || instruction.op == ExpressionOp.LessEqual || instruction.op == ExpressionOp.Greater
                                || instruction.op == ExpressionOp.GreaterEqual;
                            stack[top - 1] = comparison ? ExpressionValueKind.Boolean : ExpressionValueKind.Number;
                            break;
                    }
                }
                catch (Exception error)
                {
                    throw new ExpressionException(error.Message, instruction.position, error);
                }
            }
            if (top != 1)
                throw new InvalidOperationException("Invalid compiled expression stack.");

            return new ExpressionProgramInfo(stack[0], names);
        }

        /// <summary>Reject implicit conversions during authoring validation.</summary>
        /// <param name="actual">Inferred operand type.</param>
        /// <param name="expected">Required operand type.</param>
        private static void Require(ExpressionValueKind actual, ExpressionValueKind expected)
        {
            if (actual != expected)
                throw new InvalidOperationException("Expected " + expected + ", received " + actual + ".");
        }
    }
}
