using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Reflection;
using Oathx.Entity;
static class ItemAcceptance {
static int count;
static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;}
static void Reject(Action a){bool failed=false;try{a();}catch{failed=true;}Check(failed,"reject");}
public static void Run(){
var fields=typeof(HeroEntity).GetFields(BindingFlags.NonPublic|BindingFlags.Instance);
foreach(var type in new[]{typeof(ItemEntity),typeof(SkillEntity),typeof(TalentEntity)}){
Check(type.BaseType==typeof(XEntity),"inheritance");Check(fields.Any(f=>f.FieldType==typeof(Dictionary<,>).MakeGenericType(typeof(int),type)),"typed ownership");}
Check(!fields.Any(f=>f.FieldType==typeof(HeroData)),"no duplicate DTO");
Check(!typeof(ItemEntity).GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Any(f=>typeof(JToken).IsAssignableFrom(f.FieldType)),"no runtime JSON fields");
foreach(var config in Config.Excel.characterConfig.Values.Where(c=>c.Type==1)){
var hero=new HeroEntity(config.ID,config.ID);
foreach(var source in hero.GetEquipment()){
var before=JsonConvert.SerializeObject(hero.Capture());Check(hero.TryGetEquipment(source.partType,out var held),"query");held.SetLevel(2);held.SetNumber(2);Check(before==JsonConvert.SerializeObject(hero.Capture()),"query isolated");
var schema=ItemSchema.Write(source.Capture());
schema["custom"]=new JObject{["values"]=new JArray(1.25m,9)};
schema["resolvePrice"]=new JArray(1000001,5);
schema["coreAttrs"]=new JArray(new JObject{["attrId"]=524,["type"]="ADD",["value"]=12.5m});
schema["mainAttrs"]=new JArray(new JObject{["attrId"]=504,["type"]="MUL",["value"]=2m});
schema["viceAttrs"]=new JArray(new JObject{["attrId"]=507,["type"]="SET",["value"]=1m,["entryId"]=5,["effectType"]=0});
schema["backAttrs"]=new JArray(new JObject{["attrId"]=502,["type"]="ADD",["value"]=1.25m});
schema["slotAttrs"]=new JArray(new JObject{["type"]=1,["value"]=0});
schema["skillAttrs"]=new JArray(new JObject{["effectType"]=1,["entryId"]=7,["skillId"]=config.Skills[0]});
var data=ItemSchema.Read(schema);var item=new ItemEntity(data);
data.coreAttrs[0].value=999;schema["custom"]["values"][0]=55;
Check(item.GetCoreAttributes()[0].value==12.5m,"typed input detached");
var price=item.GetResolvePrice();price.number=99;Check(item.GetResolvePrice().number==5,"price detached");
var badTyped=item.Capture();badTyped.coreAttrs[0].type=(ItemAttributeOperation)999;Reject(()=>new ItemEntity(badTyped));
var collision=item.Capture();collision.legacyFields["level"]="9";Reject(()=>ItemSchema.Write(collision));
var blank=ItemSchema.Write(source.Capture());blank["backAttrs"]=new JObject();Check(ItemSchema.Read(blank).backAttrs.Length==0,"legacy empty table");
var unexpected=ItemSchema.Write(item.Capture());unexpected["coreAttrs"][0]["unknown"]=1;Reject(()=>ItemSchema.Read(unexpected));
Check(item.GetMainAttributes()[0].type==ItemAttributeOperation.Multiply,"multiply mapped");
Check(item.GetViceAttributes()[0].type==ItemAttributeOperation.Set,"set mapped");
Check(item.GetBackAttributes()[0].value==1.25m,"back preserved");
Check(item.GetSkillAttributes()[0].skillId==config.Skills[0],"skill attr preserved");
var attrCopy=item.GetCoreAttributes();attrCopy[0].value=77;
Check(item.GetCoreAttributes()[0].value==12.5m,"typed output detached");
var sockets=item.GetSockets();sockets[0].value=88;Check(item.GetSockets()[0].value==0,"socket detached");
var export=ItemSchema.Write(item.Capture());Check((decimal)export["custom"]["values"][0]==1.25m,"extension preserved");
Check(hero.SetEquipment(source.partType,item),"install typed");item.SetLevel(3);hero.TryGetEquipment(source.partType,out var installed);Check(installed.level==0,"installed isolated");
var after=JsonConvert.SerializeObject(hero.Capture());Reject(()=>hero.SetEquipment(source.partType,held));
var invalid=ItemSchema.Write(installed.Capture());invalid["level"]=0.5;Reject(()=>hero.SetEquipment(source.partType,invalid));Check(after==JsonConvert.SerializeObject(hero.Capture()),"failed atomic");
var restored=new HeroEntity(config.ID,config.ID);restored.Restore(hero.Capture());Check(after==JsonConvert.SerializeObject(restored.Capture()),"roundtrip");
XNumerical numerical=installed;var copy=(ItemEntity)numerical.Clone();copy.SetApparel(true);Check(!installed.apparel&&copy.apparel&&copy.guid==installed.guid,"clone");Reject(()=>installed.SetLevel(-1));Reject(()=>installed.SetNumber(0));Reject(()=>installed.SetQuality(-1));
invalid=ItemSchema.Write(installed.Capture());invalid["coreAttrs"][0]["type"]="BOGUS";Reject(()=>ItemSchema.Read(invalid));
invalid=ItemSchema.Write(installed.Capture());invalid["coreAttrs"][0]["attrId"]=504.5;Reject(()=>ItemSchema.Read(invalid));
var changed=installed.Capture();changed.backAttrs[0].value=99;Check(installed.GetBackAttributes()[0].value==1.25m,"Capture detached");

}
foreach(var skill in hero.GetSkills()){
Check(hero.TryGetSkill(skill.configurationId,out var copy),"skill query");Check(copy.GetAttributes().ID==Config.Excel.skillConfig[copy.configurationId].Attr*100+copy.level,"skill template");Reject(()=>copy.SetLevel(0));var before=JsonConvert.SerializeObject(hero.Capture());if(Config.Excel.skillAttrConfig.ContainsKey(Config.Excel.skillConfig[copy.configurationId].Attr*100+2)){copy.SetLevel(2);Check(before==JsonConvert.SerializeObject(hero.Capture()),"skill isolated");hero.SetSkillLevel(copy.configurationId,2);hero.TryGetSkill(copy.configurationId,out var next);Check(next.level==2,"skill level");}}
foreach(var talent in hero.GetTalents()){
Check(talent.level==0&&talent.GetAttributes()==null,"unlearned");Reject(()=>talent.SetLevel(-1));var before=JsonConvert.SerializeObject(hero.Capture());if(Config.Excel.talentAttrConfig.ContainsKey(Config.Excel.talentConfig[talent.configurationId].AttrId*100+1)){talent.SetLevel(1);Check(before==JsonConvert.SerializeObject(hero.Capture()),"talent isolated");Check(talent.GetAttributes().ID==Config.Excel.talentConfig[talent.configurationId].AttrId*100+1,"talent template");}}
Check(!hero.TryGetEquipment(-1,out _)&&!hero.TryGetSkill(-1,out _)&&!hero.TryGetTalent(-1,out _),"missing");}
Console.WriteLine("Item acceptance assertions="+count);
}}
