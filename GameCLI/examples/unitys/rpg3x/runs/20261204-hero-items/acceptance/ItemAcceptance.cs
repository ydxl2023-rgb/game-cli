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
foreach(var config in Config.Excel.characterConfig.Values.Where(c=>c.Type==1)){
var hero=new HeroEntity(config.ID,config.ID);
foreach(var source in hero.GetEquipment()){
var before=JsonConvert.SerializeObject(hero.Capture());Check(hero.TryGetEquipment(source.partType,out var held),"query");held.SetLevel(2);held.SetNumber(2);Check(before==JsonConvert.SerializeObject(hero.Capture()),"query isolated");
var schema=source.Capture();schema["custom"]=new JObject{["values"]=new JArray(1.25m,9)};schema["skillAttrs"]=new JObject{["12"]=new JArray(3,4)};schema["backAttrs"]=new JArray(new JArray(502,1.25m,0));var item=new ItemEntity(schema);Check(JToken.DeepEquals(item.Capture()["skillAttrs"],schema["skillAttrs"]),"skillAttrs preserved");Check(JToken.DeepEquals(item.Copy().Capture()["backAttrs"],schema["backAttrs"]),"backAttrs copy preserved");schema["custom"]["values"][0]=55;Check((decimal)item.GetRolledData("custom")["values"][0]==1.25m,"input detached");var token=item.GetRolledData("custom");token["values"][0]=88;Check((decimal)item.GetRolledData("custom")["values"][0]==1.25m,"output detached");
Check(hero.SetEquipment(source.partType,item),"install typed");item.SetLevel(3);hero.TryGetEquipment(source.partType,out var installed);Check(installed.level==0,"installed isolated");var after=JsonConvert.SerializeObject(hero.Capture());Reject(()=>hero.SetEquipment(source.partType,held));var invalid=installed.Capture();invalid["level"]=0.5;Reject(()=>hero.SetEquipment(source.partType,invalid));Check(after==JsonConvert.SerializeObject(hero.Capture()),"failed atomic");
var restored=new HeroEntity(config.ID,config.ID);restored.Restore(hero.Capture());Check(after==JsonConvert.SerializeObject(restored.Capture()),"roundtrip");XNumerical numerical=installed;var copy=(ItemEntity)numerical.Clone();copy.SetApparel(true);Check(!installed.apparel&&copy.apparel&&copy.guid==installed.guid,"clone");Reject(()=>installed.SetLevel(-1));Reject(()=>installed.SetNumber(0));Reject(()=>installed.SetQuality(-1));
}
foreach(var skill in hero.GetSkills()){
Check(hero.TryGetSkill(skill.configurationId,out var copy),"skill query");Check(copy.GetAttributes().ID==Config.Excel.skillConfig[copy.configurationId].Attr*100+copy.level,"skill template");Reject(()=>copy.SetLevel(0));var before=JsonConvert.SerializeObject(hero.Capture());if(Config.Excel.skillAttrConfig.ContainsKey(Config.Excel.skillConfig[copy.configurationId].Attr*100+2)){copy.SetLevel(2);Check(before==JsonConvert.SerializeObject(hero.Capture()),"skill isolated");hero.SetSkillLevel(copy.configurationId,2);hero.TryGetSkill(copy.configurationId,out var next);Check(next.level==2,"skill level");}}
foreach(var talent in hero.GetTalents()){
Check(talent.level==0&&talent.GetAttributes()==null,"unlearned");Reject(()=>talent.SetLevel(-1));var before=JsonConvert.SerializeObject(hero.Capture());if(Config.Excel.talentAttrConfig.ContainsKey(Config.Excel.talentConfig[talent.configurationId].AttrId*100+1)){talent.SetLevel(1);Check(before==JsonConvert.SerializeObject(hero.Capture()),"talent isolated");Check(talent.GetAttributes().ID==Config.Excel.talentConfig[talent.configurationId].AttrId*100+1,"talent template");}}
Check(!hero.TryGetEquipment(-1,out _)&&!hero.TryGetSkill(-1,out _)&&!hero.TryGetTalent(-1,out _),"missing");}
Console.WriteLine("Item acceptance assertions="+count);
}}
