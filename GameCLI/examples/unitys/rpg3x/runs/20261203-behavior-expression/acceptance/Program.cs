using System;
using Oathx.Expression;
using Oathx.Battle.Maths;

internal static class Program
{
    private static int failures;
    private static int calls;

    private static void Check(bool result, string label)
    {
        Console.WriteLine((result ? "PASS " : "FAIL ") + label);
        if (!result)
            failures++;
    }

    private static void Reject(Action operation, string label)
    {
        try
        {
            operation();
            Check(false, label);
        }
        catch (Exception)
        {
            Check(true, label);
        }
    }

    private static ExpressionValue Command(ExpressionArguments arguments)
    {
        calls++;

        return new ExpressionValue(true);
    }

    private static int Main()
    {
        var engine = new ExpressionEngine();
        var context = engine.CreateContext();
        Check(engine.Evaluate("0.5 + 0.25", context).AsNumber().Raw == 3221225472, "exact fractional arithmetic");
        Check(engine.Evaluate("0.00000000023283064365386962890625", context).AsNumber().Raw == 1,
            "minimum raw literal");
        Check(engine.Evaluate("-2147483648", context).AsNumber().Raw == long.MinValue, "minimum signed literal");
        Reject(() => engine.Evaluate("2147483647 + 1", context), "addition overflow");
        Reject(() => engine.Evaluate("1 / 0", context), "division by zero");
        Reject(() => engine.Evaluate("1 % 0", context), "modulo zero");
        Reject(() => engine.Evaluate("65536 * 65536", context), "multiplication overflow");
        Check(!engine.Evaluate("false && 1 / 0 > 0", context).AsBoolean(), "and short circuit");
        Check(engine.Evaluate("true || 1 / 0 > 0", context).AsBoolean(), "or short circuit");
        Check(ReferenceEquals(engine.Compile("1+2"), engine.Compile("1+2")), "compile cache");
        engine.Register("Command", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean, Command);
        Reject(() => engine.Evaluate("Command()", context), "query rejects command");
        Check(calls == 0, "rejection has no side effects");
        Check(engine.Execute("Command()", context).AsBoolean() && calls == 1, "explicit execution invokes once");
        context.Set("x", new ExpressionValue(f64.One));
        var other = engine.CreateContext();
        other.Set("x", new ExpressionValue(f64.Two));
        var compiled = engine.Compile("x + 1");
        Check(engine.Run(compiled, context).AsNumber() == f64.Two, "first context");
        Check(engine.Run(compiled, other).AsNumber().Raw == 12884901888, "second context isolated");
        BehaviorChecks.Run(Check);
        ExtraChecks.Run(Check);
        Console.WriteLine("Failures=" + failures);

        return failures == 0 ? 0 : 1;
    }
}


