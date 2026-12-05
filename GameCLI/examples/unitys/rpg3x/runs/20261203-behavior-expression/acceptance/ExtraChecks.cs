using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Expression;
using Oathx.Behavior;
using Oathx.Battle.Maths;

internal static class ExtraChecks
{
    private static ExpressionValue Explode(ExpressionArguments arguments)
    {
        throw new Exception("Callback must not run during inspection");
    }

    public static void Run(Action<bool, string> check)
    {
        var engine = new ExpressionEngine();
        var types = new Dictionary<string, ExpressionValueKind>();
        engine.Register("Query", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean, Explode);
        engine.Register("Command", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean, Explode);
        check(engine.Inspect(engine.Compile("Query()"), types).result == ExpressionValueKind.Boolean,
            "Inspect never invokes Query");
        check(engine.Inspect(engine.Compile("Command()", ExpressionMode.Execute), types).result == ExpressionValueKind.Boolean,
            "Inspect never invokes Command");
        bool rejected = false;
        try
        {
            engine.Inspect(engine.Compile("true || (false && 5)"), types);
        }
        catch (Exception)
        {
            rejected = true;
        }
        check(rejected, "Inspect rejects unreachable wrong type");
        check(engine.Inspect(engine.Compile("(true && false) || (false || true)"), types).result
            == ExpressionValueKind.Boolean, "nested boolean inference");
        var info = engine.GetFunctions().First(item => item.name == "min");
        rejected = false;
        try
        {
            ((IList<ExpressionValueKind>)info.parameters)[0] = ExpressionValueKind.String;
        }
        catch (NotSupportedException)
        {
            rejected = true;
        }
        check(rejected, "catalog parameter list immutable");
        engine.Unregister("Command");
        check(!engine.GetFunctions().Any(item => item.name == "Command"), "catalog tracks unregister");
        var cached = engine.Compile("Query()");
        engine.Unregister("Query");
        engine.Register("Query", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean, Explode);
        rejected = false;
        try
        {
            engine.Run(cached, engine.CreateContext());
        }
        catch (ExpressionException)
        {
            rejected = true;
        }
        check(rejected, "old Evaluate handle rejects replacement Command");
        foreach (var source in new[] { "abs(-2147483648)", "2147483647 / 0.00000000023283064365386962890625" })
        {
            rejected = false;
            try
            {
                engine.Evaluate(source, engine.CreateContext());
            }
            catch (Exception)
            {
                rejected = true;
            }
            check(rejected, "checked boundary " + source);
        }
        var d = new BehaviorDefinition { treeId = "reactive-expression", rootId = "root" };
        d.blackboard.Add(new BehaviorVariable { key = "urgent", initial = new BehaviorValue
            { kind = BehaviorValueKind.Boolean, value = "false" } });
        d.nodes.Add(new BehaviorNodeDefinition { id = "root", kind = BehaviorNodeKind.ReactiveSelector,
            children = new List<string> { "high", "low" } });
        d.nodes.Add(new BehaviorNodeDefinition { id = "high", kind = BehaviorNodeKind.Sequence,
            children = new List<string> { "guard", "work" } });
        d.nodes.Add(new BehaviorNodeDefinition { id = "guard", kind = BehaviorNodeKind.ExpressionCondition,
            expression = "urgent" });
        d.nodes.Add(new BehaviorNodeDefinition { id = "work", kind = BehaviorNodeKind.Action, type = "running" });
        d.nodes.Add(new BehaviorNodeDefinition { id = "low", kind = BehaviorNodeKind.Action, type = "running" });
        var service = new BehaviorService();
        service.RegisterLeaf(new BehaviorLeafDescriptor { type = "running", kind = BehaviorNodeKind.Action });
        var binding = new Binding();
        check(service.TryCreate(d, binding, out var tree, out var errors), "create reactive expression guard");
        if (tree != null)
        {
            tree.Update(f64.One);
            tree.TrySetValue("urgent", new BehaviorValue { kind = BehaviorValueKind.Boolean, value = "true" });
            tree.Update(f64.One);
            check(binding.low.updates == 1 && binding.low.exits == 1 && binding.high.updates == 1,
                "expression guard preempts with single Exit");
        }
    }

    private sealed class Binding : IBehaviorExpressionBinding
    {
        internal readonly Running low = new Running();
        internal readonly Running high = new Running();
        public IExpressionEngine CreateExpressionEngine()
        {
            return new ExpressionEngine();
        }
        public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
        {
            return node.id == "low" ? low : high;
        }
        public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class Running : IBehaviorAction
    {
        internal int updates;
        internal int exits;
        public void Enter() { }
        public BehaviorStatus Update(f64 deltaTime)
        {
            updates++;
            return BehaviorStatus.Running;
        }
        public void Exit(BehaviorExitReason reason)
        {
            exits++;
        }
    }
}
