using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Independent version-five ordering fixtures against the copied current private resolver.</summary>
public static partial class FightResolver
{
    /// <summary>Checks ordering at one exact round boundary with original attribute-bonus consumption.</summary>
    /// <returns>All independent decisions, including failures without suppressing other groups.</returns>
    public static object SpeedReview()
    {
        var results = new List<object>();
        Action<bool, string, object> check = (passed, id, details) =>
        {
            results.Add(new { id, passed, details });
        };
        var input = new FightRuleSnapshot(101005);
        input.rule.OrderVersion = 5;
        var a = ReviewUnit(1, 125);
        var b = ReviewUnit(2, 129, 129);
        var e = ReviewUnit(-1, 0, 50002);
        a.participant.speed = 50;
        b.participant.speed = 55;
        e.participant.speed = 50;
        var allies = new[] { a, b };
        var enemies = new[] { e };
        var round = new FightRound { number = 1 };
        var lane = new FightLane { id = 1, members = new List<FightParticipant> { a.participant, b.participant } };
        var order = OrderParticipants(allies, enemies, round, lane, input.waves[0].ID, input, 123);
        check(order.Select(actor => actor.participant.instanceId).SequenceEqual(new[] { 2, 1, -1 }),
            "SPEED01-original-base-and-stable-ties", order.Select(actor => actor.participant.instanceId));
        var original = input.buffs.Values.First(buff => buff.AttributeID == 10027 && buff.EffectType == 7);
        var positive = JsonConvert.DeserializeObject<Config.FightBuff>(JsonConvert.SerializeObject(original));
        positive.Value = 5000;
        positive.MaxStack = 1;
        positive.AddType = 1;
        ((Dictionary<int, Config.FightBuff>)input.buffs)[positive.ID] = positive;
        var turn = NewMechanicsTurn(allies, enemies, round, lane, input.waves[0].ID, input, 123);
        var action = MechanicsAction(a, turn, FightActionKind.Buff);
        AddMechanicsBuff(a, a, positive.ID, 3, 1, action, turn);
        check(order[0] == b, "SPEED02-mid-round-change-does-not-mutate-frozen-order", null);
        var next = OrderParticipants(allies, enemies, new FightRound { number = 2 }, lane,
            input.waves[0].ID, input, 123);
        check(next[0] == a, "SPEED03-positive-bonus-next-round", next.Select(actor => actor.participant.instanceId));
        foreach (var buff in a.mechanics.buffs.ToArray())
            RemoveMechanicsBuff(buff, action, turn);
        var negative = JsonConvert.DeserializeObject<Config.FightBuff>(JsonConvert.SerializeObject(positive));
        negative.Value = -5000;
        ((Dictionary<int, Config.FightBuff>)input.buffs)[negative.ID] = negative;
        AddMechanicsBuff(b, b, negative.ID, 3, 1, action, turn);
        next = OrderParticipants(allies, enemies, round, lane, input.waves[0].ID, input, 123);
        check(next.Select(actor => actor.participant.instanceId).SequenceEqual(new[] { 1, -1, 2 }),
            "SPEED04-negative-bonus-integer-order", next.Select(actor => actor.participant.instanceId));
        b.health = 0;
        next = OrderParticipants(allies, enemies, round, lane, input.waves[0].ID, input, 123);
        check(next.Length == 2 && !next.Contains(b), "SPEED05-dead-no-normal-opportunity", null);
        b.health = 40;
        next = OrderParticipants(allies, enemies, round, lane, input.waves[0].ID, input, 123);
        check(next.Count(actor => actor == b) == 1, "SPEED06-revived-one-normal-opportunity", null);
        input.rule.OrderVersion = 0;
        next = OrderParticipants(allies, enemies, round, lane, input.waves[0].ID, input, 123);
        check(next.SequenceEqual(allies.Concat(enemies)), "SPEED07-order-zero-retains-old-slot-order", null);
        check(turn.random == 123, "SPEED08-ordering-does-not-consume-random-stream", null);

        return results;
    }
}

/// <summary>Runs the retained independent semantic assertions and new speed boundaries.</summary>
public static class CompletionNumericProgram
{
    /// <summary>Loads copied exported tables into diagnostic-only mutable schema objects.</summary>
    public static void Main()
    {
        foreach (var field in typeof(Config.Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            Type type = field.FieldType.GetGenericArguments()[1];
            var rows = (System.Collections.IEnumerable)JsonConvert.DeserializeObject(
                File.ReadAllText(type.Name + ".json"), type.MakeArrayType());
            var dictionary = (System.Collections.IDictionary)Activator.CreateInstance(
                typeof(Dictionary<,>).MakeGenericType(typeof(int), type));
            foreach (object row in rows)
                dictionary.Add(type.GetProperty("ID").GetValue(row), row);
            field.SetValue(null, dictionary);
        }

        var results = new JArray();
        foreach (var method in new[] { "RunIndependentSemanticReview", "SpeedReview", "ClosureReview" })
        {
            try
            {
                var items = (System.Collections.IEnumerable)typeof(FightResolver).GetMethod(method).Invoke(null, null);
                foreach (var row in items)
                    results.Add(JObject.FromObject(row));
            }
            catch (Exception error)
            {
                results.Add(new JObject { ["id"] = method, ["passed"] = false, ["exception"] = error.ToString() });
            }
        }

        File.WriteAllText("results.json", results.ToString(Formatting.Indented));
        Console.WriteLine(results.Count + " independently recorded decisions");
        Environment.ExitCode = results.All(row => (bool)row["passed"]) ? 0 : 1;
    }
}
