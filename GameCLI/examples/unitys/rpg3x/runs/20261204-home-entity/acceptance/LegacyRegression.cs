using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
class LegacyRegression {
static int count;
static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;Console.WriteLine("PASS "+name);}
static string Snap(HeroEntity h)=>JsonConvert.SerializeObject(h.Capture());
static void Reject(HeroEntity h,Action act,string name){var before=Snap(h);bool rejected=false;try{act();}catch{rejected=true;}Check(rejected&&before==Snap(h),name);}
public static void Run(){
var heroes=Config.Excel.characterConfig.Values.Where(c=>c.Type==1).ToArray();
foreach(var c in heroes){var h=new HeroEntity(c.ID,c.ID);Check(h.level==1&&!h.unlocked,"initialize "+c.ID);}
var row=heroes.First();var hero=new HeroEntity(1,row.ID);var other=new HeroEntity(2,row.ID);
Check(hero.Unlock()&&!hero.Unlock()&&!other.unlocked,"unlock isolation");
var data=hero.Capture();data.level=999;Check(hero.level==1,"snapshot isolation");
Reject(hero,()=>hero.Restore(data),"invalid level atomic");data=hero.Capture();data.heroId=2;Reject(hero,()=>hero.Restore(data),"identity atomic");
Reject(hero,()=>hero.SetSkillLevel(-1,1),"unknown skill atomic");Reject(hero,()=>hero.SetSkillLevel(row.Skills[0],0),"zero skill rank atomic");
Reject(hero,()=>hero.SetTalentLevel(-1,1),"unknown talent atomic");var tid=hero.Capture().talents.Keys.First();Reject(hero,()=>hero.SetTalentLevel(tid,-1),"negative talent atomic");
var eq=hero.Capture().equipment.First();eq.Value["custom"]=new JObject{["nested"]=new JArray(1,2)};hero.SetEquipment(eq.Key,eq.Value);eq.Value["custom"]["nested"][0]=99;Check((int)hero.Capture().equipment[eq.Key]["custom"]["nested"][0]==1,"equipment input deep copy");
var captured=hero.Capture();captured.equipment[eq.Key]["custom"]["nested"][0]=88;Check((int)hero.Capture().equipment[eq.Key]["custom"]["nested"][0]==1,"equipment output deep copy");
Reject(hero,()=>hero.SetEquipment(-1,eq.Value),"wrong equipment slot atomic");
Reject(hero,()=>hero.AddExperience(-1),"negative experience atomic");Check(!hero.AddExperience(0),"zero experience unchanged");
var cost=hero.GetBaseAttributes().MaxExp;Check(hero.AddExperience(cost)&&hero.level==2&&hero.experience==0,"exact experience threshold");
long more=hero.GetBaseAttributes().MaxExp+Config.Excel.attrConfig[row.Attr+3].MaxExp+7;hero.AddExperience(more);Check(hero.level==4&&hero.experience==7,"multiple level threshold");
Reject(hero,()=>hero.AddExperience(long.MaxValue),"experience overflow atomic");
var restored=new HeroEntity(1,row.ID);restored.Restore(hero.Capture());Check(Snap(restored)==Snap(hero),"restore roundtrip");
var path=Path.GetFullPath("hero-test.json");
HeroStore.Save(path,hero);var loaded=HeroStore.Load(path,out var recovery);Check(!recovery&&Snap(loaded)==Snap(hero),"store roundtrip");
hero.AddExperience(1);HeroStore.Save(path,hero);File.WriteAllText(path,"broken");loaded=HeroStore.Load(path,out recovery);Check(recovery&&loaded.experience==7,"corrupt primary backup recovery");
HeroStore.Save(path,hero);Check(HeroStore.Load(path,out recovery).experience==8&&!recovery,"save repairs primary");
File.WriteAllText(path,"broken");loaded=HeroStore.Load(path,out recovery);Check(recovery&&loaded.experience==7,"last-good backup preserved");
File.Delete(path);Check(HeroStore.Load(path,out recovery).experience==7&&recovery,"missing primary recovery");File.Delete(path+".bak");
var top=Config.Excel.attrConfig.Values.Where(a=>a.ID==row.Attr+a.Level).Max(a=>a.Level);var capped=new HeroEntity(9,row.ID,top);Check(!capped.AddExperience(1)&&capped.experience==0,"max level discards experience");
var schema=JObject.FromObject(hero.Capture());schema.Remove("version");File.WriteAllText(path,schema.ToString());bool bad=false;try{HeroStore.Load(path,out _);}catch{bad=true;}Check(bad,"missing version rejected");
schema=JObject.FromObject(hero.Capture());schema["skills"]=null;File.WriteAllText(path,schema.ToString());bad=false;try{HeroStore.Load(path,out _);}catch{bad=true;}Check(bad,"null skills rejected");
schema=JObject.FromObject(hero.Capture());schema["version"]=999;File.WriteAllText(path,schema.ToString());bad=false;try{HeroStore.Load(path,out _);}catch{bad=true;}Check(bad,"future version rejected");File.Delete(path);var skillId=row.Skills.First();var skill=Config.Excel.skillConfig[skillId];var validSkillLevel=Config.Excel.skillAttrConfig.Values.Where(a=>a.ID>skill.Attr*100&&a.ID<skill.Attr*100+100).Select(a=>a.ID-skill.Attr*100).First(l=>l>1);Check(hero.SetSkillLevel(skillId,validSkillLevel)&&!hero.SetSkillLevel(skillId,validSkillLevel),"valid skill rank and no-op");
Check(hero.SetTalentLevel(tid,1)&&!hero.SetTalentLevel(tid,1),"valid talent rank and no-op");
var beforeLevel=hero.Capture();hero.SetLevel(2);var afterLevel=hero.Capture();Check(hero.level==2&&JToken.DeepEquals(JToken.FromObject(beforeLevel.skills),JToken.FromObject(afterLevel.skills))&&JToken.DeepEquals(JToken.FromObject(beforeLevel.equipment),JToken.FromObject(afterLevel.equipment)),"SetLevel preserves skill equipment");Reject(hero,()=>hero.SetLevel(999),"SetLevel invalid atomic");
var fractional=hero.Capture().equipment.First();fractional.Value["level"]=1.5m;Reject(hero,()=>hero.SetEquipment(fractional.Key,fractional.Value),"fractional item level rejected");fractional.Value["level"]="1";Reject(hero,()=>hero.SetEquipment(fractional.Key,fractional.Value),"string item level rejected");Console.WriteLine("Assertions="+count);
}}
namespace Oathx.Entity{public class XEntity : XNumerical {public bool dirty;public XEntity(int id=0){}public virtual void Destroy(){}}}
namespace Config{public sealed partial class Excel{
static Excel(){constConfig=Load<Const>();characterConfig=Load<Character>();attrConfig=Load<Attr>();skillConfig=Load<Skill>();skillAttrConfig=Load<SkillAttr>();talentConfig=Load<Talent>();talentAttrConfig=Load<TalentAttr>();itemConfig=Load<Item>();}
static Dictionary<int,T> Load<T>()=>JObject.Parse(File.ReadAllText("../../../client/Assets/Data/Jsons/Excels/"+typeof(T).Name+"Config.bytes"))["data"].ToObject<Dictionary<int,T>>();
}}





namespace Oathx.Entity { public sealed class InitializeAttribute : System.Attribute {} }
