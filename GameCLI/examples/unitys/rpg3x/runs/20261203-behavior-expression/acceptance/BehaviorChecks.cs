using System;
using System.Collections.Generic;
using Oathx.Behavior;
using Oathx.Expression;
using Oathx.Battle.Maths;

internal static class BehaviorChecks
{
    private sealed class Binding : IBehaviorExpressionBinding
    {
        public int calls;
        public IExpressionEngine CreateExpressionEngine()
        {
            var engine = new ExpressionEngine();
            engine.Register("Act", ExpressionFunctionKind.Command, ExpressionValueKind.Boolean, Invoke);
            return engine;
        }
        private ExpressionValue Invoke(ExpressionArguments args)
        {
            calls++;
            return new ExpressionValue(true);
        }
        public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard board)
        {
            throw new NotSupportedException();
        }
        public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard board)
        {
            throw new NotSupportedException();
        }
    }
    private static BehaviorDefinition Make(string expression, BehaviorNodeKind kind, string target = null)
    {
        return new BehaviorDefinition
        {
            treeId = "acceptance", rootId = "root",
            nodes = new List<BehaviorNodeDefinition>
            {
                new BehaviorNodeDefinition { id = "root", kind = kind, expression = expression, resultKey = target }
            },
            blackboard = new List<BehaviorVariable>
            {
                new BehaviorVariable { key = "x", initial = new BehaviorValue {kind = BehaviorValueKind.Fixed,value = "2"} }
            }
        };
    }
    public static void Run(Action<bool,string> check)
    {
        var service = new BehaviorService();
        var binding = new Binding();
        check(service.TryCreate(Make("x * 0.5", BehaviorNodeKind.ExpressionAction,"x"),binding,out var tree,out var errors),"create formula");
        if (tree != null)
        {
            tree.Update(f64.One);
            tree.TryGetValue("x",out var value);
            check(BehaviorService.ParseFixed(value.value) == f64.One,"formula writes fixed blackboard");
        }
        check(!service.TryCreate(Make("Act()",BehaviorNodeKind.ExpressionCondition),binding,out _,out _),"condition forbids command");
        check(binding.calls == 0,"validation never invokes command");
        check(!service.TryCreate(Make("Missing()",BehaviorNodeKind.ExpressionAction),binding,out _,out _),"unknown method rejected");
        check(!service.TryCreate(Make("missing + 1",BehaviorNodeKind.ExpressionAction),binding,out _,out _),"unknown variable rejected");
        check(!service.TryCreate(Make("1",BehaviorNodeKind.ExpressionCondition),binding,out _,out _),"numeric condition rejected");
        check(service.TryCreate(Make("Act()",BehaviorNodeKind.ExpressionAction),binding,out var action,out _),"create command action");
        if (action != null)
        {
            action.Update(f64.One);
            action.Update(f64.One);
            check(binding.calls == 1,"command once per activation");
            action.Reset();
            action.Update(f64.One);
            check(binding.calls == 2,"reset permits next invocation");
        }
    }
}
