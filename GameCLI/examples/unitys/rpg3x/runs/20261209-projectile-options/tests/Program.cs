using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using System.Numerics;
var client=Path.GetFullPath("../../../client");
var catalog=JObject.Parse(File.ReadAllText(client+"/Assets/Data/SkillTimelines/catalog.json"));
var metadata=catalog["battlePresentation"]["projectiles"].ToObject<Dictionary<string,BattleProjectileDefinition>>();
void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
var rows=(JObject)JObject.Parse(File.ReadAllText(client+"/Assets/Data/Jsons/Excels/SkillAttrConfig.bytes"))["data"];
int count=0,bullets=0;
void Inspect(IReadOnlyList<BattleEffectDefinition> effects)
{
 foreach(var e in effects){if(e.kind==BattleEffectKind.Bullet){bullets++;if(e.speed<=f64.Zero||e.duration<=f64.Zero||e.path.StartsWith("prefabs/"))throw new Exception(e.path);}Inspect(e.effects);}
}
foreach(var row in rows.Properties())
{
 foreach(var column in new[]{"Momentarys","FrameEffects","Effects"}){var e=BattleEffectConfiguration.Parse((string)row.Value[column]);BattleEffectConfiguration.BindProjectiles(e,metadata);Inspect(e);}count++;
}
Check(count==293&&bullets>0,$"all {count} rows and {bullets} projectiles bind");
var options=BattleEffectConfiguration.Parse("""[["Bullet","prefabs/bullets/ArrowFire01",6,[0,0,0],6,{"trajectory":"Parabolic","track":false,"gravity":4,"distance":9,"radius":0.2,"speed":7,"lifetime":3}]]""");
BattleEffectConfiguration.BindProjectiles(options,metadata);var e0=options[0];
Check(e0.projectileOverrides==127,"explicit override mask");
Check(e0.trajectory==BattleProjectileTrajectory.Parabolic&&!e0.trackTarget&&e0.gravity==f64.FromInt(4),"trajectory track gravity overrides");
Check(e0.projectileDistance==f64.FromInt(9)&&Math.Abs(e0.projectileRadius.Float-.2f)<.001,"distance radius overrides");
Check(e0.speed==f64.FromInt(7)&&e0.duration==f64.FromInt(3),"speed lifetime override metadata");
BattleEffectConfiguration.BindProjectileSpeeds(options,new Dictionary<string,f64>{{e0.path,f64.FromInt(100)}},new Dictionary<string,f64>{{e0.path,f64.FromInt(100)}});
Check(e0.speed==f64.FromInt(7)&&e0.duration==f64.FromInt(3),"compat binder preserves options");
var real=BattleEffectConfiguration.Parse("""[["Bullet","prefabs/bullets/bullet_magicwand_fireball_fire",6,[0,0,0],6]]""");
BattleEffectConfiguration.BindProjectiles(real,metadata);
Check(real[0].trajectory==BattleProjectileTrajectory.Parabolic&&real[0].gravity==f64.FromInt(10)&&real[0].trackTarget,"original fireball gravity trace");
Check(metadata[real[0].path].minimumHeight==1&&Math.Abs(real[0].projectileRadius.Float-.5f)<.001,"minimumHeight separate from arc; collider radius");
var bad=false;try{BattleEffectConfiguration.Parse("""[["Bullet","bullets/ArrowFire01",6,[0,0,0],6,{"unknown":1}]]""");}catch(InvalidOperationException){bad=true;}
Check(bad,"unknown option rejected");
Vector3 Map(Vector3 p,float t,Vector3 s,Vector3 d){return p+Vector3.Lerp(s,d,t);}
Check(Map(new(5,2,0),.5f,new(0,1.5f,0),new(0,1,0))==new Vector3(5,3.25f,0),"logic progress preserves arc");
Check(Map(new(6,0,0),1,new(0,1.5f,0),new(0,1.5f,0))==new Vector3(6,1.5f,0),"no target needs no bone lookup");
Console.WriteLine("PASS ALL");
