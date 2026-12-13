"""Compile actual resolver/report sources for isolated development contract checks.

No Unity operation or player-save write occurs. Hero/world adapters are explicit
test inputs; this is not native playback or independent acceptance evidence.
"""
import json
import hashlib
import subprocess
from pathlib import Path
from xml.sax.saxutils import escape


PRODUCT = Path(__file__).resolve().parents[3]
CACHE = PRODUCT / "client/Library/GameCLI/HeroSystem/completion-dev/battle-contracts"
SCRIPTS = PRODUCT / "client/Assets/Scripts"
PROGRAM = r'''
using System.Collections;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Config;

public class HomeVillageSave { public int heroId=125; }
public class ExploreRandomEventSave { public string eventId; public int defId; }
public class HeroEntity {
 public int configurationId; public int healthPercent=100; public long health=576;
 public HeroEntity(HomeVillageSave saved,int id) { configurationId=id; }
 public static long ReadHealth(HomeVillageSave saved,int id) { return 576; }
 public static long ReadMaxHealth(HomeVillageSave saved,int id) { return 576; }
 public void Destroy() { }
}
public class BlacksmithEntity {
 public static BlacksmithAttributes CaptureAttributes(HomeVillageSave saved,int id) {
  throw new NotSupportedException("This development check does not invoke world capture.");
 }
}
public class BlacksmithAttributes {
 public int ruleVersion {get;set;} public int heroId {get;set;} public int level {get;set;}
 public int star {get;set;} public int[] skillIds {get;set;} public long power {get;set;}
 public int baseAttack {get;set;} public int baseHealth {get;set;} public int baseArmor {get;set;}
 public int equipmentAttack {get;set;} public int equipmentHealth {get;set;} public int equipmentArmor {get;set;}
 public long[] equipmentIds {get;set;} = Array.Empty<long>();
}
public class CommonText { public static string Get(int id) { return id.ToString(); } }

class Check {
 static int count;
 static readonly Type actorType=typeof(FightResolver).GetNestedType("Combatant",BindingFlags.NonPublic);
 static readonly Type mechanicsType=typeof(FightResolver).GetNestedType("MechanicsState",BindingFlags.NonPublic);
 static readonly Type buffType=typeof(FightResolver).GetNestedType("MechanicsBuff",BindingFlags.NonPublic);
 static void Assert(bool value,string name) { if(!value) throw new Exception(name);count++;Console.WriteLine(name); }
 static void Set(object target,string name,object value) {
  target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(target,value);
 }
 static object Actor(int id,int speed) {
  var actor=Activator.CreateInstance(actorType,true);
  Set(actor,"participant",new FightParticipant{instanceId=id,ownedHeroId=id>0?id:0,speed=speed,slot=Math.Abs(id),maxHealth=100});
  Set(actor,"health",100);Set(actor,"mechanics",Activator.CreateInstance(mechanicsType,true));
  return actor;
 }
 static Array ArrayOf(params object[] actors) {
  var array=Array.CreateInstance(actorType,actors.Length);for(int i=0;i<actors.Length;i++)array.SetValue(actors[i],i);return array;
 }
 static int[] Order(Array allies,Array enemies,FightRuleSnapshot input) {
  var method=typeof(FightResolver).GetMethod("OrderParticipants",BindingFlags.Static|BindingFlags.NonPublic);
  var result=(Array)method.Invoke(null,new object[]{allies,enemies,new FightRound(),new FightLane(),input.waves[0].ID,input,1u});
  return result.Cast<object>().Select(x=>((FightParticipant)actorType.GetField("participant",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(x)).instanceId).ToArray();
 }
 static void Buff(object owner,int amount) {
  var state=Activator.CreateInstance(buffType,true);
  Set(state,"owner",owner);Set(state,"source",owner);Set(state,"stacks",1);
  Set(state,"definition",JObject.FromObject(new{ID=1,EffectType=7,AttributeID=10027,Value=amount}).ToObject<FightBuff>());
  var mechanics=actorType.GetField("mechanics",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);
  ((IList)mechanicsType.GetField("buffs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(mechanics)).Add(state);
 }
 static bool SameStoredValues(JToken source,JToken actual,string path,List<object> floatSpelling) {
  if(JToken.DeepEquals(source,actual))return true;
  if(source is JObject left && actual is JObject right) {
   if(!left.Properties().Select(p=>p.Name).Order().SequenceEqual(right.Properties().Select(p=>p.Name).Order()))return false;
   return left.Properties().All(p=>SameStoredValues(p.Value,right[p.Name],path+"."+p.Name,floatSpelling));
  }
  if(source is JArray la && actual is JArray ra)
   return la.Count==ra.Count && la.Select((v,i)=>SameStoredValues(v,ra[i],path+"["+i+"]",floatSpelling)).All(v=>v);
  // Report participants store this original geometry as System.Single. Keep raw differences explicit;
  // the .NET10 check host and Unity Mono can spell the same IEEE754 value differently.
  if((path.EndsWith(".displayHeight") || path.EndsWith(".DisplayHeight"))
   && source.Type==JTokenType.Float && actual.Type==JTokenType.Float
   && BitConverter.SingleToInt32Bits(source.Value<float>())==BitConverter.SingleToInt32Bits(actual.Value<float>())) {
   floatSpelling.Add(new {path,source=source.ToString(),actual=actual.ToString()});return true;
  }
  return false;
 }
 static void Main(string[] args) {
  var inputs=new FightRuleSnapshot(101005);
  var rule=typeof(FightRuleSnapshot).GetProperty("rule",BindingFlags.Instance|BindingFlags.NonPublic);
  var policy=JObject.FromObject(inputs.rule);policy["OrderVersion"]=5;rule.SetValue(inputs,policy.ToObject<FightRule>());
  var a=Actor(1,50);var b=Actor(2,55);var e=Actor(-1,50);
  var allies=ArrayOf(a,b);var enemies=ArrayOf(e);
  Assert(Order(allies,enemies,inputs).SequenceEqual(new[]{2,1,-1}),"speed-descending-and-stable-faction-slot-tie");
  Buff(a,2000);
  var frozen=Order(allies,enemies,inputs);
  Assert(frozen.SequenceEqual(new[]{1,2,-1}),"current-speed-bonus-consumed");
  Buff(b,10000);
  Assert(frozen.SequenceEqual(new[]{1,2,-1}),"round-order-detached-from-later-buff-change");
  Assert(Order(allies,enemies,inputs).SequenceEqual(new[]{2,1,-1}),"next-round-sees-changed-speed");
  Buff(a,-12000);
  Assert(Order(allies,enemies,inputs).SequenceEqual(new[]{2,-1,1}),"negative-speed-bonus-clamped-at-zero");
  Set(b,"health",0);
  Assert(Order(allies,enemies,inputs).SequenceEqual(new[]{-1,1}),"dead-participant-excluded-at-round-start");
  policy["OrderVersion"]=0;rule.SetValue(inputs,policy.ToObject<FightRule>());Set(b,"health",100);
  Assert(Order(allies,enemies,inputs).SequenceEqual(new[]{1,2,-1}),"legacy-policy-retains-original-slot-order");
  foreach(var path in args) {
   var source=JObject.Parse(File.ReadAllText(path));
   var type=source["receiptId"]!=null?typeof(ExploreHuntingSave):typeof(FightReport);
   var actual=JObject.Parse(JsonConvert.SerializeObject(source.ToObject(type)));
   bool rawExact=JToken.DeepEquals(source,actual);
   var spelling=new List<object>();
   bool storedValues=SameStoredValues(source,actual,"",spelling);
   if(!rawExact)
    File.WriteAllText(Path.GetFileName(path)+".actual.json",actual.ToString());
   File.WriteAllText(Path.GetFileName(path)+".comparison.json",JsonConvert.SerializeObject(new {rawExact,storedValues,floatSpelling=spelling},Formatting.Indented));
   Console.WriteLine("legacy-raw-json-exact="+rawExact+" float32-spelling-differences="+spelling.Count);
   Assert(storedValues,"legacy-json-fields-and-stored-values-"+Path.GetFileName(path));
  }
  var fresh=new FightReport{orderVersion=5,formation=new List<FightLane>{new FightLane{members=new List<FightParticipant>{new FightParticipant{speed=0}}}}};
  Assert(JObject.Parse(JsonConvert.SerializeObject(fresh))["orderVersion"].Value<int>()==5,"new-policy-version-serialized");
  var play=JObject.FromObject(Excel.fightPlayConfig[2005201]);
  var action=new FightAction(1,1,true,0,0,0,1){playId=2005201,playback=play.ToObject<FightPlay>()};
  var saved=JObject.Parse(JsonConvert.SerializeObject(action));
  Assert(saved["playback"]["HideDuration"].Value<float>()==1.8f,"new-hide-duration-survives-report-freeze");
  Assert(saved["playback"]["AnimationClips"] is JArray,"new-animation-array-survives-report-freeze");
  Assert(saved["playback"]["CastParticleKeys"] is JArray,"new-cast-array-survives-report-freeze");
  Assert(saved["playback"]["SoundKeys"] is JArray,"new-sound-array-survives-report-freeze");
  action.projectile=Excel.fightProjectileConfig[2005301];
  saved=JObject.Parse(JsonConvert.SerializeObject(action));
  Assert(saved["projectile"]["EjectTime"].Value<float>()==.3f,"lightning-eject-time-survives-report-freeze");
  var hunt=new ExploreHuntingSave{heroModel=Excel.fightModelConfig[145],rule=inputs.rule,
   heroId=145,experienceVersion=1,experience=60};
  var huntSaved=JObject.Parse(JsonConvert.SerializeObject(hunt));
  Assert(huntSaved["heroModel"]["Speed"].Value<int>()==Excel.fightModelConfig[145].Speed,"new-model-speed-survives-pending-freeze");
  Assert(huntSaved["experienceVersion"].Value<int>()==1 && huntSaved["experience"].Value<int>()==60,"new-experience-rule-survives-pending-freeze");
  Console.WriteLine("PASSED "+count);
 }
}
'''


def main():
    CACHE.mkdir(parents=True, exist_ok=True)
    (CACHE / "Check.cs").write_text(PROGRAM, encoding="utf-8")
    config_paths = sorted((SCRIPTS / "Config/client").glob("*.cs"))
    config_paths += sorted((SCRIPTS / "Config/common").glob("*.cs"))
    includes = config_paths + [SCRIPTS / "Systems/Battle" / name for name in
                              ["FightReport.cs", "FightResolver.cs", "FightResolver.Hunting.cs",
                               "FightResolver.Legacy.cs", "FightResolver.Mechanics.cs", "FightRuleSnapshot.cs",
                               "FightSkillEffectType.cs", "FightSnapshotConverter.cs"]]
    includes.append(SCRIPTS / "Systems/Explore/ExploreHuntingSave.cs")
    references = list((PRODUCT / "client/Library/PackageCache").glob(
        "com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll"))
    assert len(references) == 1, "The actual installed Unity Newtonsoft reference must be unambiguous."
    reference = references[0]
    xml = ('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
           '<TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings>'
           '</PropertyGroup><ItemGroup><Reference Include="Newtonsoft.Json">'
           f'<HintPath>{escape(str(reference))}</HintPath></Reference>')
    xml += "".join(f'<Compile Include="{escape(str(path))}" />' for path in includes)
    xml += "</ItemGroup></Project>"
    (CACHE / "Check.csproj").write_text(xml, encoding="utf-8")
    assignments = []
    for path in sorted((SCRIPTS / "Config/client").glob("*Config.cs")):
        name = path.stem
        field = name[0].lower() + name[1:]
        data = str(BYTES / (name + ".bytes"))
        assignments.append(f'{field}=Newtonsoft.Json.JsonConvert.DeserializeObject<{name}>(File.ReadAllText(@"{data}")).data;')
    (CACHE / "Inputs.cs").write_text("namespace Config {public partial class Excel {static Excel(){\n"
                                     + "\n".join(assignments) + "\n}}}", encoding="utf-8")
    source = PRODUCT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-093821-party-hero-batch"
    samples = [source / "065-settled-report.json", source / "227-settled-report.json", source / "048-detached-hunt.json"]
    inputs = includes + sorted(BYTES.glob("*Config.bytes")) + samples + [reference, Path(__file__)]
    before_hashes = {str(path): hashlib.sha256(path.read_bytes()).hexdigest() for path in inputs}
    command = ["dotnet", "run", "--project", str(CACHE / "Check.csproj"), "--", *map(str, samples)]
    process = subprocess.run(command, cwd=CACHE, capture_output=True, text=True, encoding="utf-8")
    (CACHE / "result.json").write_text(json.dumps({"command": command, "exit": process.returncode,
                                                "stdout": process.stdout, "stderr": process.stderr,
                                                "scope": "Development contract check, explicit world adapters; no Unity/native/independent acceptance claim",
                                                "inputSha256": before_hashes,
                                                "changedDuringRun": [str(path) for path in inputs
                                                    if hashlib.sha256(path.read_bytes()).hexdigest() != before_hashes[str(path)]]}, indent=2), encoding="utf-8")
    print(process.stdout)
    print(process.stderr)
    process.check_returncode()


BYTES = PRODUCT / "client/Assets/Data/Jsons/Excels"
if __name__ == "__main__":
    main()
