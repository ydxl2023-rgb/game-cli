using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using System.Reflection;
var w=new HomeVirtualWorld();w.Test();
public class WorldSkillConfigure { public ActorSkill skill; public JArray passives; public int targetType; public int skillType; public Stages effects=new(); }
public class Stages { public BattleEffectDefinition[] momentarys=Array.Empty<BattleEffectDefinition>(); }
public sealed partial class HomeVirtualWorld {
BattleDamageRandom damageRandom=new(12); BattleEffectRuntime effects=new(null,1,2,3,4); WorldSkillConfigure definition;
WorldSkillConfigure GetCombatSkill(IActor owner,int id)=>definition;
F64Vector3D GetActorPosition(int id)=>F64Vector3D.Zero;
F64Vector3D GetTargetPoint(F64Vector3D p,IActor a)=>p;
void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("PASS "+n);}
public void Test(){var a=new XActor(1,1);a.AddProperty((int)UnitProperty.Hp,f64.FromInt(50));a.AddProperty((int)UnitProperty.MaxHp,f64.FromInt(100));
Check(CheckPassive(a,JArray.Parse("[\"HpRate\",6,1]")),"old fractional HP threshold");
for(int op=1;op<=6;op++) Check(CheckPassive(a,JArray.Parse($"[\"Attr\",{(int)UnitProperty.Hp},{op},50]"))==new[]{true,false,false,true,false,true}[op-1],"comparison "+op);
var skill=new ActorSkill{skillId=1,ownerActorId=1,level=1,isPassive=true,isEnabled=true,cooldown=f64.FromInt(3),maxDistance=f64.FromInt(8)};a.AddSkill(skill);
definition=new(){skill=skill,targetType=0,passives=JArray.Parse("[[\"Hit\",0,[[\"Rate\",6,100]]]]")};
DispatchPassive(a,"Hit");Check(skill.remainingCooldown==skill.cooldown,"self passive immediate cooldown");
var state=damageRandom.state;DispatchPassive(a,"Hit");Check(state==damageRandom.state,"cooldown skips random");
skill.remainingCooldown=f64.Zero;skill.timeline=new SkillTimeline(f64.One,Array.Empty<SkillFrameEvent>());DispatchPassive(a,"Hit");Check(a.currentSkillExecution!=null && skill.isPassive,"animated passive execution");
var json=JObject.Parse(File.ReadAllText("GameCLI/examples/unitys/rpg3x/client/Assets/Data/Jsons/Excels/SkillAttrConfig.bytes"));int count=0;foreach(var row in ((JObject)json["data"]).Properties()){var raw=(string)row.Value["Passives"];if(string.IsNullOrEmpty(raw))continue;var parsed=JArray.Parse(raw);Check(parsed.Count>0,"configuration "+row.Name);count++;}Check(count==23,"all passive rows");Console.WriteLine("PASS ALL");}
}

