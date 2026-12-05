using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;

static class Program
{
    static readonly List<string> passed = new List<string>();
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        passed.Add(name);
    }
    static void Reject(Action action, string name)
    {
        try { action(); }
        catch (Exception) { passed.Add(name); return; }
        throw new Exception(name);
    }
    static void Main()
    {
        IFightSystem system = new XFightSystem();
        var runtime = system.CreateFight(1, new[] { 3, 1, 2 }, f64.Half);
        runtime.TryGetActor(1, out var a);
        runtime.TryGetActor(2, out var b);
        runtime.TryGetActor(3, out var c);
        Check(a.friends.Count == 2 && a.friends[0] == b && a.friends[1] == c, "initial sorted friends exclude self");
        runtime.SetActorCamp(3, 1);
        Check(a.enemies.Count == 1 && a.enemies[0] == c && c.enemies.Count == 2, "symmetric camp changes");
        var newcomer = runtime.RegisterActor(4, 1);
        Check(newcomer.friends[0] == c && a.enemies.Count == 2, "registration updates existing actors");
        runtime.RemoveActor(3);
        Check(c.friends.Count == 0 && c.enemies.Count == 0 && newcomer.friends.Count == 0, "removal clears both sides");
        var ai = new Agent(a);
        a.aiAgent = ai;
        Reject(() => b.aiAgent = ai, "reject mismatched AI owner");
        Check(!runtime.TryStep(out _) && ai.calls == 0, "missing input does not update actors");
        runtime.SubmitInputs(1, new[] { new FightInput(1, f64.Ratio(1, 2), default) });
        Reject(() => runtime.RemoveActor(1), "reject roster changes with accepted inputs");
        Check(runtime.TryStep(out var first) && ai.calls == 1 && ai.elapsed == f64.Half, "one fixed update per accepted frame");
        Check(first.commands.Count == 3 && first.commands[0].op == RenderOp.Spawn &&
            first.commands[1].op == RenderOp.Despawn && first.commands[2].x == f64.Half,
            "roster commands precede movement without changing displacement");
        a.AddProperty(100, f64.FromInt(100));
        var flat = new Modifier(1, 10, 100, PropertyModifierOperation.Add, f64.FromInt(20));
        a.AddPropertyModifier(flat);
        flat.amount = f64.Zero;
        a.AddPropertyModifier(new Modifier(2, 11, 100, PropertyModifierOperation.Multiply, f64.Half));
        Check(a.GetPropertyValue(100) == f64.FromInt(180), "modifier capture and additive percentage formula");
        var snapshot = a.CopyProperties();
        b.ApplyProperties(snapshot);
        a.RemovePropertyModifiersBySource(10);
        a.SetPropertyBaseValue(100, f64.FromInt(10));
        Check(b.GetPropertyValue(100) == f64.FromInt(180) && snapshot[0].finalValue == f64.FromInt(180),
            "copy and apply do not share mutable property state");
        b.ApplyProperties(snapshot);
        Check(b.GetPropertyValue(100) == f64.FromInt(180), "apply is idempotent");
        b.AddProperty(200, f64.One);
        Reject(() => b.AddPropertyModifier(new Modifier(1, 12, 200, PropertyModifierOperation.Add, f64.One)),
            "modifier identities are actor-wide");
        var source = new XActor(9, 0);
        source.AddProperty(200, f64.One);
        source.AddPropertyModifier(new Modifier(1, 12, 200, PropertyModifierOperation.Add, f64.One));
        Reject(() => b.ApplyProperties(source.CopyProperties()), "apply rejects cross-property modifier collision");
        Check(b.GetPropertyValue(200) == f64.One, "failed apply leaves old state intact");
        var skill = new Skill(1);
        a.AddSkill(skill);
        var buff = new Buff(1);
        a.AddBuff(buff);
        a.AddPropertyModifier(new Modifier(3, buff.instanceId, 100, PropertyModifierOperation.Add, f64.One));
        a.Update(f64.Half);
        Check(!a.TryGetBuff(buff.instanceId, out _) && skill.remainingCooldown == f64.Zero &&
            a.GetPropertyValue(100) == f64.FromInt(15), "buff expiry revokes only its source and cooldown clamps");
        Check(a.SetSkillLevel(1, 2) && skill.level == 2, "single ActorUtility owns skill operations");
        Reject(() => a.Update(-f64.One), "negative delta rejected");
        var second = system.CreateFight(2, new[] { 1 });
        Check(second.currentTick == 0 && a.friends.Count == 1, "multiple runtimes remain isolated");
        Check(system.DestroyFight(runtime, out var final) && a.friends.Count == 0 && newcomer.enemies.Count == 0,
            "destruction clears retained relationship views");
        Check(!runtime.TryStep(out _) && !system.DestroyFight(runtime, out _), "destroyed runtime cannot advance or destroy twice");
        var failed = system.CreateFight(3, new[] { 1 });
        failed.TryGetActor(1, out var faultActor);
        faultActor.aiAgent = new Agent(faultActor) { fail = true };
        failed.SubmitInputs(1, Array.Empty<FightInput>());
        Reject(() => failed.TryStep(out _), "callback exception faults runtime");
        Check(!failed.TryStep(out _) && system.DestroyFight(failed, out _), "faulted runtime cannot replay partial update and remains releasable");
        var recycled = system.CreateFight(4, new[] { 1 });
        recycled.RemoveActor(1);
        recycled.RegisterActor(1, 2);
        system.DestroyFight(recycled, out var recycledFrame);
        Check(recycledFrame.commands.Count == 3 && recycledFrame.commands[0].op == RenderOp.Despawn &&
            recycledFrame.commands[1].op == RenderOp.Spawn && recycledFrame.commands[2].op == RenderOp.Despawn,
            "remove and re-register before destruction preserves view lifecycle order");
        var precise = system.CreateFight(5, new[] { 1, 2 });
        precise.SubmitInputs(1, new[] { new FightInput(1, f64.Ratio(-1, 4), f64.FromRaw(1)) });
        precise.TryStep(out var preciseFrame);
        Check(preciseFrame.commands[0].x == f64.Ratio(-1, 4) && preciseFrame.commands[0].z.Raw == 1,
            "movement preserves negative coordinates and Q32.32 sub-Q16 precision");
        Check(preciseFrame.commands[0].x.Float == -0.25f && preciseFrame.commands[0].z.Float > 0f,
            "render boundary uses f64 Float conversion including sub-Q16 values");
        precise.SubmitInputs(2, new[] { new FightInput(1, f64.Ratio(1, 4), f64.FromRaw(-1)) });
        precise.TryStep(out preciseFrame);
        Check(preciseFrame.commands[0].x == f64.Zero && preciseFrame.commands[0].z == f64.Zero,
            "opposite displacements restore exact fixed-point origin");
        var overflow = system.CreateFight(6, new[] { 1, 2 });
        overflow.SubmitInputs(1, new[] { new FightInput(1, f64.Zero, f64.Zero),
            new FightInput(2, f64.MaxValue, f64.Zero) });
        overflow.TryStep(out _);
        overflow.SubmitInputs(2, new[] { new FightInput(1, f64.One, f64.Zero),
            new FightInput(2, f64.FromRaw(1), f64.Zero) });
        Reject(() => overflow.TryStep(out _), "Q32.32 movement overflow is rejected instead of wrapping");
        Check(overflow.currentTick == 1, "movement overflow does not consume the frame");
        system.DestroyFight(overflow, out var overflowFinal);
        Check(overflowFinal.commands[0].x == f64.Zero && overflowFinal.commands[1].x == f64.MaxValue,
            "movement overflow does not partially commit another actor position");
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { passed = true, cases = passed }));
    }
}

sealed class Agent : IAIAgent
{
    public IActor owner { get; }
    public bool enabled { get; set; } = true;
    public int calls;
    public f64 elapsed;
    public bool fail;
    public Agent(IActor actor) { owner = actor; }
    public void Reset() { calls = 0; elapsed = f64.Zero; }
    public void Update(f64 deltaTime) { if (fail) throw new Exception("test failure"); calls++; elapsed += deltaTime; }
}
sealed class Modifier : IPropertyModifier
{
    public long modifierId { get; }
    public long sourceInstanceId { get; }
    public int propertyId { get; }
    public PropertyModifierOperation operation { get; }
    public f64 amount;
    public f64 value { get { return amount; } }
    public Modifier(long id, long source, int property, PropertyModifierOperation op, f64 number)
    { modifierId = id; sourceInstanceId = source; propertyId = property; operation = op; amount = number; }
}
sealed class Skill : ISkill
{
    public long instanceId { get; } = 20;
    public int skillId { get; } = 1;
    public int ownerActorId { get; }
    public int level { get; set; } = 1;
    public bool isPassive { get; } = false;
    public bool isEnabled { get; set; } = true;
    public f64 remainingCooldown { get; set; } = f64.Half;
    public Skill(int owner) { ownerActorId = owner; }
}
sealed class Buff : IBuff
{
    public long instanceId { get; } = 30;
    public int buffId { get; } = 1;
    public int ownerActorId { get; }
    public int casterActorId { get; } = 2;
    public long sourceInstanceId { get; } = 20;
    public int stackCount { get; set; } = 1;
    public int maxStackCount { get; } = 3;
    public bool isPermanent { get; } = false;
    public bool isDispellable { get; } = true;
    public f64 remainingDuration { get; set; } = f64.Half;
    public Buff(int owner) { ownerActorId = owner; }
}
