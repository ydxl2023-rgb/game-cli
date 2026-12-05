using System;
using System.Collections.Generic;
using System.Diagnostics;
using Oathx.Behavior;
using Oathx.Battle.Maths;
class GroupAcceptance
{
    class World
    {
        public SortedSet<int> members = new SortedSet<int>(); public Dictionary<int, int> command = new Dictionary<int, int>(); public Dictionary<int, int> consumed = new Dictionary<int, int>(); public int revision; public int target = 7;
    }
    class Binding : IBehaviorBinding
    {
        public World world; public int actor; public bool throwExit; public int exits;
        public IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard board)
        {
            return new Action(this);
        }
        public IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard board)
        {
            throw new NotSupportedException();
        }
    }
    class Action : IBehaviorAction
    {
        Binding owner; public Action(Binding owner)
        {
            this.owner = owner;
        }
        public void Enter()
        {
        }
        public BehaviorStatus Update(f64 dt)
        {
            var w = owner.world;
            if (owner.actor == 0)
            {
                bool changed = false;
                foreach (int id in w.members)
                {
                    if (!w.command.TryGetValue(id, out var old) || old != w.target)
                    {
                        w.command[id] = w.target;
                        changed = true;
                    }
                }
                if (changed)
                    w.revision++;
            }
            else if (w.command.TryGetValue(owner.actor, out var target))
                w.consumed[owner.actor] = target;
            return BehaviorStatus.Running;
        }
        public void Exit(BehaviorExitReason reason)
        {
            owner.exits++;
            if (owner.throwExit)
                throw new Exception("cleanup fault");
        }
    }
    static void Check(bool value, string message)
    {
        if (!value)
            throw new Exception(message);
        Console.WriteLine("PASS " + message);
    }
    static BehaviorDefinition Definition(bool group)
    {
        return new BehaviorDefinition { treeId = group ? "group" : "actor", domain = group ? BehaviorDomain.Group : BehaviorDomain.Actor, rootId = "root", nodes = new List<BehaviorNodeDefinition> { new BehaviorNodeDefinition { id = "root", kind = BehaviorNodeKind.Action, type = group ? "publish" : "consume" } } };
    }
    static IBehaviorTree Create(BehaviorService service, bool group, Binding binding)
    {
        if (!service.TryCreate(Definition(group), binding, out var tree, out var errors))
            throw new Exception(errors[0].message);
        return tree;
    }
    public static void Run()
    {
        var service = new BehaviorService();
        service.RegisterLeaf(new BehaviorLeafDescriptor { type = "publish", kind = BehaviorNodeKind.Action, domain = BehaviorDomain.Group });
        service.RegisterLeaf(new BehaviorLeafDescriptor { type = "consume", kind = BehaviorNodeKind.Action, domain = BehaviorDomain.Actor });
        var world = new World();
        world.members.UnionWith(new[] { 1, 2, 3 });
        var group = Create(service, true, new Binding { world = world });
        var actors = new List<IBehaviorTree>();
        for (int id = 1; id <= 3; id++)
            actors.Add(Create(service, false, new Binding { world = world, actor = id }));
        group.Update(f64.One);
        foreach (var actor in actors)
            actor.Update(f64.One);
        Check(world.consumed.Count == 3 && world.consumed[3] == 7, "group publishes before all actors consume");
        group.Update(f64.One);
        Check(world.revision == 1, "unchanged command idempotent revision");
        world.members.Remove(2);
        world.command.Remove(2);
        actors[1].Stop();
        world.target = 9;
        group.Update(f64.One);
        foreach (var actor in actors)
            actor.Update(f64.One);
        Check(world.consumed[1] == 9 && world.consumed[3] == 9 && world.consumed[2] == 7 && !world.command.ContainsKey(2), "member removal revokes command and stops actor");
        var other = new World();
        other.target = 42;
        other.members.Add(4);
        Create(service, true, new Binding { world = other }).Update(f64.One);
        Check(other.command[4] == 42 && world.command[1] == 9, "two groups remain isolated");
        foreach (bool reset in new[] { false, true })
        {
            var binding = new Binding { world = world, actor = 1, throwExit = true };
            var tree = Create(service, false, binding);
            tree.Update(f64.One);
            if (reset)
                tree.Reset();
            else
                tree.Stop();
            Check(tree.status == BehaviorStatus.Error && tree.GetSnapshot().error.Contains("cleanup fault"), (reset ? "Reset" : "Stop") + " cleanup exception remains Error");
            tree.Stop();
            Check(binding.exits == 1, "cleanup exception does not repeat Exit");
        }
        foreach (int count in new[] { 100, 1000 })
        {
            var trees = new IBehaviorTree[count];
            for (int i = 0; i < count; i++)
                trees[i] = Create(service, false, new Binding { world = world, actor = 1 });
            for (int t = 0; t < 100; t++)
                foreach (var tree in trees)
                    tree.Update(f64.One);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            var timer = new Stopwatch();
            timer.Start();
            for (int t = 0; t < 1000; t++)
                foreach (var tree in trees)
                    tree.Update(f64.One);
            timer.Stop();
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Console.WriteLine($"PERF instances={count}, frames=1000, meanFrameMs={timer.Elapsed.TotalMilliseconds / 1000:F6}, allocatedBytes={allocated}");
        }
    }
}
