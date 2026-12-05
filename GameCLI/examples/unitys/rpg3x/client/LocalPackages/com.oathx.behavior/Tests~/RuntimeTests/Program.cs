using System;
using System.Collections.Generic;
using Oathx.Behavior;
using Oathx.Battle.Maths;
class Program
{
    static void Main()
    {
        var definition = new BehaviorDefinition { treeId = "test", rootId = "root", domain = BehaviorDomain.Actor };
        definition.nodes.Add(Node("root", BehaviorNodeKind.ReactiveSelector, "high", "low"));
        definition.nodes.Add(Node("high", BehaviorNodeKind.Sequence, "guard", "urgent"));
        definition.nodes.Add(Node("guard", BehaviorNodeKind.Condition));
        definition.nodes.Add(Node("urgent", BehaviorNodeKind.Action));
        definition.nodes.Add(Node("low", BehaviorNodeKind.Action));
        var binding = new Binding();
        // This executable compiles with Runtime sources to exercise the internal executor directly;
        // public service validation and codecs are covered by independent acceptance.
        IBehaviorTree tree = new BehaviorTree(definition, binding);
        tree.Update(f64.One);
        Check(binding.low.updates == 1, "low enters");
        binding.guard = true;
        tree.Update(f64.One);
        Check(binding.low.exits == 1 && binding.high.updates == 1, "preemption cleanup");
        tree.Stop();
        tree.Stop();
        Check(binding.high.exits == 1, "stop idempotence");
        tree.Reset();
        tree.Update(f64.One);
        binding.high.throwExit = true;
        binding.guard = false;
        Check(tree.Update(f64.One) == BehaviorStatus.Error, "exit failure stops tree");
        Check(binding.high.exits == 2, "throwing exit exactly once");
        tree.Stop();
        Check(binding.high.exits == 2, "no duplicate exit after failure");
        Check(tree.status == BehaviorStatus.Error, "stop preserves error");
        binding.high.throwExit = false;
        binding.guard = true;
        tree.Reset();
        tree.Update(f64.One);
        binding.high.throwExit = true;
        tree.Reset();
        Check(tree.status == BehaviorStatus.Error, "reset cleanup error preserved");
        binding.high.throwExit = false;
        tree.Reset();
        tree.Update(f64.One);
        binding.high.throwExit = true;
        tree.Stop();
        Check(tree.status == BehaviorStatus.Error, "stop cleanup error preserved");
        Console.WriteLine("PASS reactive preemption, Stop idempotence, throwing Exit cleanup");
    }
    static BehaviorNodeDefinition Node(string id, BehaviorNodeKind kind, params string[] children)
    {
        return new BehaviorNodeDefinition { id = id, kind = kind, type = id, children = new List<string>(children) };
    }
    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
    class Binding : IBehaviorBinding, IBehaviorCondition
    {
        public bool guard;
        public Action low = new Action();
        public Action high = new Action();
        public bool Evaluate()
        {
            return guard;
        }
        public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard board)
        {
            return this;
        }
        public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard board)
        {
            return node.id == "low" ? low : high;
        }
    }
    class Action : IBehaviorAction
    {
        public int updates;
        public int exits;
        public bool throwExit;
        public void Enter()
        {
        }
        public BehaviorStatus Update(f64 delta)
        {
            updates++;
            return BehaviorStatus.Running;
        }
        public void Exit(BehaviorExitReason reason)
        {
            exits++;
            if (throwExit)
                throw new Exception("exit test");
        }
    }
}
