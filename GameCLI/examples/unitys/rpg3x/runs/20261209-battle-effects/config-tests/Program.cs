using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;
using Config;

var root = Path.GetFullPath("../../../client/Assets/Data/Jsons/Excels");
var characters = JObject.Parse(File.ReadAllText(Path.Combine(root, "CharacterConfig.bytes")));
var profiles = ((JObject)characters["data"]).Properties().Select(value => (JObject)value.Value)
    .Where(value => (int)value["Type"] == 1).OrderBy(value => (int)value["ID"]).ToArray();
if (profiles.Length != 5 || (int)profiles[4]["ID"] != 10005)
    throw new Exception("Exporter real JSON character profiles mismatch");
foreach (var profile in profiles)
    Console.WriteLine("PASS exporter JObject profile " + profile["ID"] + " skills=" + profile["SkillList"].Values<int>().Count());
var engine = new ExpressionEngine();
engine.Register("Attr", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
    args => new ExpressionValue(f64.FromInt(101)), ExpressionValueKind.Number);
engine.Register("CasterAttr", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
    args => new ExpressionValue(f64.FromInt(250)), ExpressionValueKind.Number);
engine.Register("floor", ExpressionFunctionKind.Query, ExpressionValueKind.Number,
    args => new ExpressionValue(f64.Floor(args[0].AsNumber())), ExpressionValueKind.Number);
foreach (var name in new[] { "Roll", "HpRate", "MpRate" })
    engine.Register(name, ExpressionFunctionKind.Query, ExpressionValueKind.Number,
        args => new ExpressionValue(f64.FromInt(10)));
var context = engine.CreateContext();
int rows = 0, commands = 0;
var kinds = new HashSet<BattleEffectKind>();
void Check(bool condition, string text)
{
    if (!condition) throw new Exception(text);
    Console.WriteLine("PASS " + text);
}
void Inspect(IReadOnlyList<BattleEffectDefinition> effects)
{
    foreach (var e in effects)
    {
        commands++;
        kinds.Add(e.kind);
        engine.Evaluate(e.value, context);
        engine.Evaluate(e.condition, context);
        Inspect(e.effects);
        Inspect(e.attributes);
    }
}
foreach (var name in new[] { "SkillAttr", "Buff", "TalentAttr" })
{
    var data = JObject.Parse(File.ReadAllText(Path.Combine(root, name + "Config.bytes")))["data"];
    foreach (var row in data.Children<JProperty>())
    {
        rows++;
        foreach (var field in new[] { "Effects", "Momentarys", "FrameEffects" })
        {
            var json = (string)row.Value[field];
            Inspect(BattleEffectConfiguration.Parse(json));
        }
    }
}
int skillValues = 0;
foreach (var row in Excel.skillAttrConfig.Values)
{
    var formula = BattleEffectConfiguration.Formula(JToken.FromObject(row.Value ?? "0"));
    Check(engine.Evaluate(formula, context).AsNumber() == f64.Zero,
        "real skill Value " + row.ID + " evaluates absent additive damage as zero");
    skillValues++;
}
Check(skillValues == 293, "all 293 real skill Value fields execute without invalid floor arity");
Check(rows == 325, "all 293 skill, 13 buff, 19 talent rank rows parsed");
Check(kinds.Count == 19, "all 19 actual command kinds parsed");
Check(engine.Evaluate(BattleEffectConfiguration.Formula(new JValue("return <MAXHP> * 0.5")),context).AsNumber() == f64.FromInt(125),
    "legacy unprefixed formula uses caster");
Check(engine.Evaluate(BattleEffectConfiguration.Formula(new JValue("return <caster:MAXHP> * 0.5")),context).AsNumber() == f64.FromInt(50),
    "legacy explicit caster prefix maps recipient and floors");
var mul = BattleEffectConfiguration.Parse("[[\"Attr\",[[\"MUL\",525,30]]]]")[0].attributes[0];
Check(mul.propertyId == 525 && mul.operation == BattleAttributeOperation.Multiply,
    "MUL property and operation retained");
Check(engine.Evaluate(mul.value, context).AsNumber() == ExpressionFixed.Parse("0.3"), "MUL 30 converted to ratio 0.3");
var charge = BattleEffectConfiguration.Parse("[[\"Path\",4,12,8]]")[0];
Check(charge.targetType == BattleEffectTarget.Furthest && charge.speed == f64.FromInt(12) && charge.radius == f64.FromInt(8),
    "charge uses Furthest enum 4 with authored speed and radius");
Check(BattleEffectConfiguration.Parse("[[\"Timer\",500,1,[]]]")[0].delay == ExpressionFixed.Parse("0.5"),
    "Timer original milliseconds converted to seconds");
Check(BattleEffectConfiguration.GetPropertyId("HP") == 50 && BattleEffectConfiguration.GetPropertyId("MAXMP") == 521,
    "property symbol map matches original IDs");
Check(BattleEffectConfiguration.BuildBuffs().Count == 13, "all buff definitions built with typed effects");
var buff = BattleEffectConfiguration.CreateBuff(10002);
Check(buff.acquireSfx.Count == 2 && buff.combineType == 1 && buff.duration == f64.FromInt(1),
    "buff array resources and time-combine preserved");
var projectileCommands = BattleEffectConfiguration.Parse("[[\"Timer\",0,1,[[\"Bullet\",\"arrow\",43,[0,0,0],3]]]]");
BattleEffectConfiguration.BindProjectileSpeeds(projectileCommands,
    new Dictionary<string,f64> { ["arrow"] = f64.FromInt(16) },
    new Dictionary<string,f64> { ["arrow"] = f64.FromInt(10) });
Check(projectileCommands[0].effects[0].speed == f64.FromInt(16)
    && projectileCommands[0].effects[0].duration == f64.FromInt(10), "nested bullet keeps original speed16 and lifetime10");
var otherWorld = BattleEffectConfiguration.Parse("[[\"Timer\",0,1,[[\"Bullet\",\"arrow\",43,[0,0,0],3]]]]");
BattleEffectConfiguration.BindProjectileSpeeds(otherWorld,
    new Dictionary<string,f64> { ["arrow"] = f64.FromInt(10) },
    new Dictionary<string,f64> { ["arrow"] = f64.FromInt(20) });
Check(projectileCommands[0].effects[0].speed == f64.FromInt(16)
    && projectileCommands[0].effects[0].duration == f64.FromInt(10)
    && otherWorld[0].effects[0].speed == f64.FromInt(10)
    && otherWorld[0].effects[0].duration == f64.FromInt(20),
    "identical parsed commands own independent nested projectile definitions across worlds");
var unsupported = false;
try { BattleEffectConfiguration.Parse("[[\"NotACommand\"]]"); }
catch (ArgumentException) { unsupported = true; }
Check(unsupported, "unsupported command is rejected rather than silently ignored");
var invalid = false;
try { BattleEffectConfiguration.Parse("[[\"Path\",4]]"); }
catch (ArgumentOutOfRangeException) { invalid = true; }
Check(invalid, "missing required arguments are rejected");
var missingResource = false;
try { BattleEffectConfiguration.BindProjectileSpeeds(projectileCommands, new Dictionary<string,f64>()); }
catch (KeyNotFoundException) { missingResource = true; }
Check(missingResource, "missing original projectile speed is rejected without fallback");
var host = new TestHost();
var runtime = new BattleEffectRuntime(host, 50, 520, 52, 521);
var actor = new XActor(1,1);
foreach (var pair in new[] { (50,50),(520,100),(52,40),(521,100),(525,100) })
    actor.AddProperty(pair.Item1,f64.FromInt(pair.Item2));
var timerBuff = BattleEffectConfiguration.Parse("[[\"AddBuff\",10002,2]]");
BattleEffect.Execute(runtime,actor,actor,runtime.AllocateSourceId(),30002,timerBuff);
runtime.Update(ExpressionFixed.Parse("0.01"));
Console.WriteLine("observedHP="+actor.GetPropertyValue(50));
Check(actor.GetPropertyValue(50) == f64.FromInt(52), "real Buff10002 first tick heals 2 percent caster maxHP");
runtime.Update(f64.FromInt(3));
var healed = actor.GetPropertyValue(50);
Check(healed == f64.FromInt(54), "large delta stops periodic ticks at buff expiry and keeps accumulated HP");
runtime.Update(f64.FromInt(3));
Check(actor.GetPropertyValue(50) == healed, "expired periodic buff cannot keep ticking");
var shield = BattleEffectConfiguration.Parse("[[\"AddBuff\",10007,2]]");
BattleEffect.Execute(runtime,actor,actor,runtime.AllocateSourceId(),11010,shield);
Check(actor.GetPropertyValue(525) == f64.FromInt(150), "real defense buff adds 50 percent");
BattleEffect.Execute(runtime,actor,actor,runtime.AllocateSourceId(),11010,shield);
Check(actor.GetPropertyValue(525) == f64.FromInt(150), "time-combine buff does not duplicate multiplier");
runtime.Update(f64.FromInt(5));
Check(actor.GetPropertyValue(525) == f64.FromInt(100), "defense buff restores baseline on expiration");
var enemy = new XActor(2,2); enemy.AddProperty(50,f64.FromInt(100)); enemy.AddProperty(520,f64.FromInt(100));
var enemy2 = new XActor(3,2); enemy2.AddProperty(50,f64.FromInt(100)); enemy2.AddProperty(520,f64.FromInt(100));
actor.RebuildRelations(new IActor[] {actor,enemy,enemy2});
var hits = new List<int>();
runtime.hit += (caster,target,skill,rate) => hits.Add(target.actorId);
BattleEffect.Execute(runtime,enemy,actor,runtime.AllocateSourceId(),14006,
    BattleEffectConfiguration.Parse("[[\"AOE\",1,5,0,1,\"\"]]"));
Check(hits.Contains(2) && hits.Contains(3), "AOE target enum1 still hits enemy group around original anchor");
hits.Clear();
BattleEffect.Execute(runtime,actor,actor,runtime.AllocateSourceId(),15003,
    BattleEffectConfiguration.Parse("[[\"HealChain\",0,[0,0,0],1,6,0,10059,\"chain\",\"hit\"]]"));
Check(hits.Contains(1), "zero-value healing chain emits authoritative hit callback");
long firstSource = runtime.AllocateSourceId(), secondSource = runtime.AllocateSourceId();
var firstModifier = BattleEffectConfiguration.Parse("[[\"Attr\",[[\"ADD\",525,10]]]]");
var secondModifier = BattleEffectConfiguration.Parse("[[\"Attr\",[[\"ADD\",525,20]]]]");
BattleEffect.Execute(runtime,actor,actor,firstSource,1,firstModifier);
BattleEffect.Execute(runtime,actor,actor,secondSource,1,secondModifier);
BattleEffect.Execute(runtime,actor,actor,firstSource,1,firstModifier,false);
Check(actor.GetPropertyValue(525) == f64.FromInt(120), "source revoke leaves unrelated modifiers intact");
var independent = new BattleEffectRuntime(host,50,520,52,521);
BattleEffect.Execute(runtime,actor,actor,runtime.AllocateSourceId(),1,
    BattleEffectConfiguration.Parse("[[\"AddStatus\",128,10]]"));
Check(runtime.HasStatus(actor,128) && !independent.HasStatus(actor,128), "effect runtime state is not static across worlds");
runtime.RemoveActor(actor);
Check(actor.GetPropertyValue(525) == f64.FromInt(100) && !runtime.HasStatus(actor,128),
    "actor removal revokes remaining modifier and status");
runtime.Shutdown();
Console.WriteLine($"PASS ALL rows={rows} commands={commands} kinds={kinds.Count}");
namespace Config
{
    public sealed partial class Excel
    {
        static Excel()
        {
            var root = Path.GetFullPath("../../../client/Assets/Data/Jsons/Excels");
            buffConfig = JsonConvert.DeserializeObject<BuffConfig>(File.ReadAllText(Path.Combine(root,"BuffConfig.bytes"))).data;
            skillAttrConfig = JsonConvert.DeserializeObject<SkillAttrConfig>(File.ReadAllText(Path.Combine(root,"SkillAttrConfig.bytes"))).data;
        }
    }
}

sealed class TestHost : BattleEffectHost
{
    public override F64Vector3D GetPosition(IActor actor) => F64Vector3D.Zero;
    public override bool TryMove(IActor actor,F64Vector3D point,f64 speed) => true;
    public override bool TryTeleport(IActor actor,f64 radius,uint random) => true;
    public override bool TrySummon(IActor caster,int id,F64Vector3D point,out IActor actor) {actor=null;return false;}
    public override bool TryUseSkill(IActor actor,int id,bool force) => true;
    public override bool TryAddSkill(IActor actor,int id) => true;
    public override bool Present(BattleVisualCommand command) => true;
    public override BattleBuffDefinition CreateBuff(int id) => BattleEffectConfiguration.CreateBuff(id);
}


