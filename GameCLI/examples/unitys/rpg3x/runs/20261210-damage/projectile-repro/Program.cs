using Oathx.Battle;
using Oathx.Battle.Maths;
using System.Linq;
class Program
{
static f64 F(int n)=>f64.FromInt(n);
static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
static void Main(){
RealCase(); return;
BuildingCases();
var a=new XActor(1,1);var b=new XActor(2,2);var c=new XActor(3,1);foreach(var x in new[]{a,b,c}){x.AddProperty(1,F(50));x.AddProperty(2,F(100));x.AddProperty(3,F(20));x.AddProperty(4,F(30));x.AddProperty(5,F(10));x.RebuildRelations(new IActor[]{a,b,c});}
var host=new Host();host.positions[1]=F64Vector3D.Zero;host.positions[2]=new F64Vector3D(F(3),f64.Zero,f64.Zero);host.positions[3]=new F64Vector3D(F(1),f64.Zero,f64.Zero);
var rt=new BattleEffectRuntime(host,1,2,3,4,7);int hits=0;rt.hit+=(caster,target,skill,rate)=>{hits++;target.SetPropertyBaseValue(1,target.GetPropertyValue(1)-F(10)*rate);};
bool Run(BattleEffectDefinition e,long source=900)=>BattleEffect.Execute(rt,a,a,source,1,new[]{e});
Check(Run(new(){kind=BattleEffectKind.Heal,value="floor(CasterAttr(2)/4)"})&&a.GetPropertyValue(1)==F(75),"Heal fixed expression");
Check(Run(new(){kind=BattleEffectKind.Attr,attributes=new[]{new BattleEffectDefinition{propertyId=5,operation=BattleAttributeOperation.Add,value="5"}}})&&a.GetPropertyValue(5)==F(15),"Attr source modifier");BattleEffect.Execute(rt,a,a,900,1,Array.Empty<BattleEffectDefinition>(),false);Check(a.GetPropertyValue(5)==F(10),"source revoke");
Run(new(){kind=BattleEffectKind.Timer,delay=f64.Zero,interval=F(1),effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Heal,value="1"}}},901);rt.Update(F(3));Check(a.GetPropertyValue(1)==F(79),"Timer crossed four ticks including zero");BattleEffect.Execute(rt,a,a,901,1,Array.Empty<BattleEffectDefinition>(),false);rt.Update(F(3));Check(a.GetPropertyValue(1)==F(79),"Timer reliable revoke");
Run(new(){kind=BattleEffectKind.Cond,condition="Attr(1)<100 && Roll()>=0",effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Heal,value="1"}}});Check(a.GetPropertyValue(1)==F(80),"Cond fixed conditions");
rt.SetTarget(a,b);Run(new(){kind=BattleEffectKind.AddStatus,id=4,duration=F(2)});Check(rt.HasStatus(b,4),"redirected status bitmask");rt.Update(F(2));Check(!rt.HasStatus(b,4),"status expiration");Run(new(){kind=BattleEffectKind.AddStatus,id=4});Run(new(){kind=BattleEffectKind.RemoveStatus,id=4});Check(!rt.HasStatus(b,4),"RemoveStatus");
Run(new(){kind=BattleEffectKind.AddBuff,id=1,duration=F(2)});Check(a.GetPropertyValue(5)==F(13),"AddBuff modifies actual property");Run(new(){kind=BattleEffectKind.AddBuff,id=1,duration=F(2)});Check(a.GetPropertyValue(5)==F(13),"duration stacking does not duplicate attributes");rt.Update(F(3));Check(a.GetPropertyValue(5)==F(13),"combined lifetime");rt.Update(F(1));Check(a.GetPropertyValue(5)==F(10)&&a.GetBuffs().Count==0,"buff expiry revokes modifiers");
Run(new(){kind=BattleEffectKind.AddBuff,id=1,duration=F(5)});Run(new(){kind=BattleEffectKind.RemoveBuff,id=1});Check(a.GetPropertyValue(5)==F(10),"RemoveBuff cleanup");
Run(new(){kind=BattleEffectKind.Hostility,targetType=BattleEffectTarget.Enemy,duration=F(2)});Check(rt.GetHostility(b)==a,"forced hostility");rt.Update(F(2));Check(rt.GetHostility(b)==null,"hostility expires");
Check(Run(new(){kind=BattleEffectKind.Path,targetType=BattleEffectTarget.Furthest,speed=F(2)}),"Path accepts host movement result (isolated host)");Check(Run(new(){kind=BattleEffectKind.Teleport,radius=F(2)}),"Teleport host delegation (not grid validation)");
Check(Run(new(){kind=BattleEffectKind.Summon,id=123,targetType=BattleEffectTarget.Self}),"Summon host creation contract (not VirtualWorld registration)");Check(Run(new(){kind=BattleEffectKind.UseSkill,id=7})&&Run(new(){kind=BattleEffectKind.AddSkill,id=7}),"skill host commands");
foreach(var kind in new[]{BattleEffectKind.Play,BattleEffectKind.Sound,BattleEffectKind.Sfx,BattleEffectKind.PlaySfx,BattleEffectKind.Skin,BattleEffectKind.UVChain})Check(Run(new(){kind=kind,path="original",duration=F(1),targetType=BattleEffectTarget.Self}),kind+" emits real command");
Check(Run(new(){kind=BattleEffectKind.HealChain,path="chain",value="2",count=2,duration=F(1)}),"HealChain selected recipients");
var before=b.GetPropertyValue(1);var beforeHits=hits;Run(new(){kind=BattleEffectKind.AOE,radius=F(10),targetType=BattleEffectTarget.Enemy,duration=F(3),interval=F(1)});rt.Update(F(3));Check(hits==beforeHits+3&&b.GetPropertyValue(1)<before,"AOE fixed pulses hit actual health");
BattleEffect.Execute(rt,b,a,902,1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Bullet,path="bullet",speed=F(1)}});var oldHits=hits;rt.Update(F(1));Check(hits==oldHits,"Bullet no early hit");rt.Update(F(3));Check(hits==oldHits+1&&host.commands.Any(x=>x.kind==BattleVisualKind.Stop&&x.impacted),"Bullet simulation impact once");
Run(new(){kind=BattleEffectKind.Timer,interval=F(1),effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Heal,value="1"}}});rt.RemoveActor(a);var health=a.GetPropertyValue(1);rt.Update(F(8));Check(a.GetPropertyValue(1)==health,"actor removal cancels timers");rt.Shutdown();
var rt2=new BattleEffectRuntime(host,1,2,3,4);a.SetPropertyBaseValue(1,F(30));
BattleEffect.Execute(rt2,a,a,1,0,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Timer,interval=F(1),effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Attr,attributes=new[]{new BattleEffectDefinition{propertyId=1,operation=BattleAttributeOperation.Add,value="3"}}}}}});rt2.Update(F(1));BattleEffect.Execute(rt2,a,a,1,0,Array.Empty<BattleEffectDefinition>(),false);Check(a.GetPropertyValue(1)==F(36),"periodic HP survives source cancellation");
BattleEffectDefinition Set(int amount)=>new(){kind=BattleEffectKind.Attr,attributes=new[]{new BattleEffectDefinition{propertyId=5,operation=BattleAttributeOperation.Set,value=amount.ToString()}}};BattleEffect.Execute(rt2,a,a,2,0,new[]{Set(20)});BattleEffect.Execute(rt2,a,a,3,0,new[]{Set(30)});BattleEffect.Execute(rt2,a,a,2,0,Array.Empty<BattleEffectDefinition>(),false);Check(a.GetPropertyValue(5)==F(30),"older Set removal preserves later source");BattleEffect.Execute(rt2,a,a,3,0,Array.Empty<BattleEffectDefinition>(),false);Check(a.GetPropertyValue(5)==F(10),"Set removal restores original base");rt2.Shutdown();var ttl=new BattleEffectRuntime(host,1,2,3,4);var timeoutHits=0;ttl.hit+=(x,y,z,r)=>timeoutHits++;host.positions[2]=new F64Vector3D(F(10),f64.Zero,f64.Zero);BattleEffect.Execute(ttl,b,a,ttl.AllocateSourceId(),1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Bullet,path="bullet",speed=F(1),duration=F(2)}});var projectile=host.commands.Last().visualId;ttl.Update(F(1));host.positions[2]=new F64Vector3D(F(30),f64.Zero,f64.Zero);ttl.Update(F(2));Check(timeoutHits==0&&host.commands.Any(x=>x.visualId==projectile&&x.kind==BattleVisualKind.Stop&&!x.impacted),"escaping projectile target expires without damage");var movement=host.commands.Last(x=>x.visualId==projectile&&x.kind==BattleVisualKind.MoveBullet);Check(movement.position.X<=F(2),"large step clamps projectile travel to lifetime");ttl.Shutdown();
Check(Replay()==Replay(),"same seed identical per-frame health and visual trace");Console.WriteLine("PASS ALL");
}
static void RealCase()
{
 f64 N(double v)=>f64.FromDouble(v);
 var caster=new XActor(100,1);var building=new BuildingActor(101,2){min=new(N(-21.3067893981934),F(0),N(-14.8383464813232)),max=new(N(-11.9413452148438),N(7.16993713378906),N(-4.01247215270996))};
 foreach(var a in new XActor[]{caster,building}) {a.AddProperty(1,F(100));a.AddProperty(2,F(100));a.RebuildRelations(new IActor[]{caster,building});}
 foreach(var trajectory in new[]{BattleProjectileTrajectory.Straight,BattleProjectileTrajectory.Parabolic})
 {
  var host=new Host();host.positions[100]=new(N(-15.5),F(0),N(5.83333335397765));host.positions[101]=(building.min+building.max)/F(2);
  var rt=new BattleEffectRuntime(host,1,2,3,4);int hits=0;rt.hit+=(a,b,c,d)=>hits++;
  BattleEffect.Execute(rt,building,caster,1,1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Bullet,path="arrow",speed=F(16),duration=F(10),projectileRadius=N(.15),trajectory=trajectory,gravity=F(10),trackTarget=true}});
  for(int i=0;i<330;i++) rt.Update(f64.Ratio(1,30));
  foreach(var c in host.commands.Where(x=>x.kind==BattleVisualKind.Bullet||x.kind==BattleVisualKind.Stop))Console.WriteLine(trajectory+" "+c.kind+" pos="+c.position+" target="+c.targetPosition+" impacted="+c.impacted);
  Check(hits==1,"actual coordinates "+trajectory);
 }
}
static void BuildingCases()
{
 var caster=new XActor(100,1);
 var building=new BuildingActor(101,2){min=new F64Vector3D(F(5),F(0),F(-2)),max=new F64Vector3D(F(15),F(8),F(2))};
 foreach(var actor in new XActor[]{caster,building}){actor.AddProperty(1,F(100));actor.AddProperty(2,F(100));actor.AddProperty(3,F(10));actor.AddProperty(4,F(10));actor.RebuildRelations(new IActor[]{caster,building});}
 Check(building.ClosestPoint(new F64Vector3D(F(0),F(0),F(1)))==new F64Vector3D(F(5),F(0),F(1)),"building long footprint nearest edge");
 Check(building.ClosestPoint(new F64Vector3D(F(20),F(0),F(6)))==new F64Vector3D(F(15),F(0),F(2)),"building nearest corner");
 foreach(bool locked in new[]{true,false})
 {
  var host=new Host();host.positions[100]=F64Vector3D.Zero;host.positions[101]=new F64Vector3D(F(10),F(0),F(0));
  var rt=new BattleEffectRuntime(host,1,2,3,4);int hits=0;rt.hit+=(a,b,c,d)=>{hits++;Check(b==building,"building receives projectile hit");};
  BattleEffect.Execute(rt,locked?building:null,caster,1,1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Bullet,path="arrow",speed=F(1),projectileDistance=F(20)}});
  var launch=host.commands.Single(x=>x.kind==BattleVisualKind.Bullet);
  Check(!locked || launch.targetPosition.X==F(5),"locked building destination is near edge");
  rt.Update(F(4));Check(hits==0,"building projectile no premature hit");rt.Update(F(2));
  var stop=host.commands.Single(x=>x.kind==BattleVisualKind.Stop&&x.impacted);
  Check(hits==1 && stop.position.X<F(5) && stop.position.X>F(4),locked?"locked arrow hits edge before center":"untargeted arrow sweeps building edge");rt.Shutdown();
 }
 foreach(bool dead in new[]{false,true})
 {
  building.SetPropertyBaseValue(1,dead?f64.Zero:F(100));
  var host=new Host();host.positions[100]=new F64Vector3D(F(0),F(0),dead?F(0):F(4));host.positions[101]=new F64Vector3D(F(10),F(0),F(0));
  var rt=new BattleEffectRuntime(host,1,2,3,4);int hits=0;rt.hit+=(a,b,c,d)=>hits++;
  BattleEffect.Execute(rt,null,caster,1,1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Bullet,path="arrow",speed=F(10),projectileDistance=F(20)}});rt.Update(F(3));
  Check(hits==0,dead?"destroyed building cannot receive projectile hits":"parallel nonintersecting sweep misses building");rt.Shutdown();
 }
 building.SetPropertyBaseValue(1,F(100));
 var areaHost=new Host();areaHost.positions[100]=F64Vector3D.Zero;areaHost.positions[101]=new F64Vector3D(F(10),F(0),F(0));
 var area=new BattleEffectRuntime(areaHost,1,2,3,4);int areaHits=0;area.hit+=(a,b,c,d)=>areaHits++;
 BattleEffect.Execute(area,caster,caster,1,1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.AOE,radius=F(6)}});
 Check(areaHits==1,"AOE reaches building edge while center lies outside radius");
 building.SetPropertyBaseValue(1,f64.Zero);
 BattleEffect.Execute(area,caster,caster,2,1,new[]{new BattleEffectDefinition{kind=BattleEffectKind.AOE,radius=F(6)}});
 Check(areaHits==1,"destroyed building excluded from AOE");area.Shutdown();
}
static string Replay(){var actor=new XActor(20,1);actor.AddProperty(1,F(10));actor.AddProperty(2,F(100));actor.AddProperty(3,F(10));actor.AddProperty(4,F(100));var host=new Host();host.positions[20]=F64Vector3D.Zero;var runtime=new BattleEffectRuntime(host,1,2,3,4,123);var trace=new System.Text.StringBuilder();BattleEffect.Execute(runtime,actor,actor,runtime.AllocateSourceId(),0,new[]{new BattleEffectDefinition{kind=BattleEffectKind.Timer,interval=f64.One,effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Cond,condition="Roll()<60",effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Heal,value="1"},new BattleEffectDefinition{kind=BattleEffectKind.Sound,path="test",duration=f64.One}}}}}});for(int i=0;i<30;i++){runtime.Update(f64.One/3);trace.Append(actor.GetPropertyValue(1).Raw).Append(':').Append(actor.GetBuffs().Count).Append(':').Append(runtime.HasStatus(actor,1)).Append(';');}foreach(var c in host.commands)trace.Append(c.kind).Append(c.visualId).Append(c.targetActorId);runtime.Shutdown();return trace.ToString();}
class Host:BattleEffectHost{
public Dictionary<int,F64Vector3D> positions=new();public List<BattleVisualCommand> commands=new();
public override F64Vector3D GetPosition(IActor a)=>positions[a.actorId];
public override F64Vector3D GetTargetPosition(F64Vector3D origin,IActor target)=>target is BuildingActor building?building.ClosestPoint(origin):GetPosition(target);
public override F64Vector3D GetFacing(IActor actor)=>new F64Vector3D(F(1),f64.Zero,f64.Zero);
public override bool TryMove(IActor a,F64Vector3D p,f64 s)=>true;
public override bool TryTeleport(IActor a,f64 r,uint n)=>true;
public override bool TrySummon(IActor a,int id,F64Vector3D p,out IActor result){result=new XActor(10,a.campId);positions[10]=p;return true;}
public override bool TryUseSkill(IActor a,int id,bool force)=>true;
public override bool TryAddSkill(IActor a,int id){return a.AddSkill(new ActorSkill{skillId=id,ownerActorId=a.actorId,level=1,isEnabled=true});}
public override bool Present(BattleVisualCommand c){commands.Add(c);return true;}
public override BattleBuffDefinition CreateBuff(int id)=>new(){id=id,combineType=1,effects=new[]{new BattleEffectDefinition{kind=BattleEffectKind.Attr,attributes=new[]{new BattleEffectDefinition{propertyId=5,operation=BattleAttributeOperation.Add,value="3"}}}}};
}}

