using System;
using System.Collections.Generic;
using Oathx.Behavior;
using Oathx.Battle.Maths;
class Program
{
    static int failures;
    static void Check(bool ok, string name)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok)
            failures++;
    }
    static BehaviorDefinition Wait(string duration = "1")
    {
        return new BehaviorDefinition { treeId = "test", rootId = "wait", nodes = new List<BehaviorNodeDefinition> { new BehaviorNodeDefinition { id = "wait", kind = BehaviorNodeKind.Wait, parameters = new List<BehaviorParameter> { new BehaviorParameter { name = "duration", literal = new BehaviorValue { kind = BehaviorValueKind.Fixed, value = duration } } } } } };
    }
    static int Main()
    {
        var s = new BehaviorService();
        foreach (long raw in new long[] { 1, -1, 3, -3, long.MaxValue, long.MinValue, 4294967295, 123456789123456789 })
        {
            try
            {
                Check(BehaviorService.ParseFixed(BehaviorService.FormatFixed(f64.FromRaw(raw))).Raw == raw, "fixed roundtrip " + raw);
            }
            catch (Exception e) { Check(false, "fixed " + raw + " " + e.Message); }
        }
        var random = new Random(37);
        bool exact = true;
        for (int n = 0; n < 10000; n++)
        {
            long raw = random.NextInt64(long.MinValue, long.MaxValue);
            exact &= BehaviorService.ParseFixed(BehaviorService.FormatFixed(f64.FromRaw(raw))).Raw == raw;
        }
        Check(exact, "10000 seeded raw roundtrips");
        var d = Wait();
        Check(s.TryCreate(d, null, out var a, out var errors), "create wait");
        s.TryCreate(d, null, out var b, out _);
        Check(a.Update(f64.FromRaw(2147483648)) == BehaviorStatus.Running, "half duration");
        Check(b.status == BehaviorStatus.Idle, "instance isolation");
        d.nodes[0].parameters[0].literal.value = "100";
        Check(a.Update(f64.FromRaw(2147483648)) == BehaviorStatus.Success, "definition mutation isolation");
        Check(a.Update(f64.One) == BehaviorStatus.Success, "terminal latch");
        a.Reset();
        Check(a.Update(f64.Zero) == BehaviorStatus.Idle, "zero no advance");
        Check(s.Validate(Wait("-1")).Count > 0, "negative duration rejected before runtime");
        var bad = Wait();
        bad.nodes[0].parameters[0].literal.kind = BehaviorValueKind.Boolean;
        bad.nodes[0].parameters[0].literal.value = "true";
        Check(s.Validate(bad).Count > 0, "duration type rejected");
        bad = Wait();
        bad.nodes.Add(new BehaviorNodeDefinition { id = "orphan", kind = BehaviorNodeKind.Condition, type = "unknown" });
        Check(s.Validate(bad).Count > 0, "unreachable rejected");
        bad = Wait();
        bad.nodes[0].kind = BehaviorNodeKind.Sequence;
        bad.nodes[0].children.Add("wait");
        Check(s.Validate(bad).Count > 0, "cycle rejected");
        Check(!s.TryImport("{}", out _, out _), "missing fields rejected");
        s.TryCreate(Wait(), null, out var stopped, out _);
        stopped.Update(f64.Half);
        stopped.Stop();
        Check(stopped.GetSnapshot().nodes[0].status == BehaviorStatus.Aborted, "stopped wait observation");
        ReactiveAcceptance.Run();
        GroupAcceptance.Run();
        RegistryAcceptance.Run();
        Console.WriteLine("Failures=" + failures);
        return failures == 0 ? 0 : 1;
    }
}




