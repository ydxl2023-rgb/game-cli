using System;
using System.Linq;
using Newtonsoft.Json;
using System.Collections.Generic;
public static partial class FightResolver {
 static void Check(string name, bool ok){Console.WriteLine($"{name} {ok}");if(!ok)throw new Exception(name);}
 static BlacksmithAttributes Make(int id)=>new BlacksmithAttributes{heroId=id,level=1,star=1,ruleVersion=2,baseHealth=5760,baseAttack=300,baseArmor=100,
    skillIds=new[]{Config.Excel.fightModelConfig[id].SkillID},equipmentIds=new[]{9007199254741001L},
    equipment=new[]{new BlacksmithEquipment{id=9007199254741001L,level=9,recipeId=520401,affixes=new List<int>{1,2,3}}}};
 static Combatant Unit(int id,int instance) => new Combatant {health=500,mechanics=new MechanicsState(), model=Config.Excel.fightModelConfig[id],participant=new FightParticipant{attack=100,armor=0,health=500,maxHealth=1000,ownedHeroId=id,modelId=id,instanceId=instance}};
 public static void Main(){
 var first=Make(125); var second=Make(129); var third=Make(133);
 first.modifiers[4129]=1000;
 var inputs=new FightRuleSnapshot(101002,new[]{first,second,third});
 var left=Unit(125,1);var right=Unit(129,2);var other=Unit(133,3);
 var turn=NewMechanicsTurn(new[]{left},new[]{right,other},new FightRound{number=1},new FightLane{number=1},inputs.waves[0].ID,inputs,0);
 var a=inputs.bonuses[125];var b=inputs.bonuses[129]=new Dictionary<int,int>();var c=inputs.bonuses[133]=new Dictionary<int,int>();
 int Damage(FightActionKind kind=FightActionKind.Normal,bool periodic=false){
  left.health=right.health=500;left.mechanics=new MechanicsState();right.mechanics=new MechanicsState();
  var action=MechanicsAction(left,turn,kind);var effect=MechanicsEffect(left,FightEffectKind.Damage);
  return MechanicsDamage(left,right,1000000,effect,action,turn,periodic);
 }
 void Mod(Dictionary<int,int> owner,int id,int v)=>owner[Config.Excel.blacksmithAttributeConfig[id].TypeID]=v;
 Check("damage+10%",Damage()==110);a.Clear();
 Mod(b,4132,1000);Check("damage-10%",Damage()==90);b.Clear();
 Mod(b,4103,5000);Mod(b,4730,5000);Check("evade",Damage()==0);
 Mod(a,4104,1000);Mod(a,4729,1000);Check("hit",Damage()==100);a.Clear();b.Clear();
 Mod(a,4727,5000);Mod(a,4731,10000);Mod(a,4111,5000);Check("crit",Damage()==150);
 Mod(b,4117,1000);Check("crit reduction",Damage()==140);
 Mod(b,4728,100);Mod(b,4732,10000);Check("crit resist",Damage()==100);b.Clear();Mod(b,4116,1000);Check("anti crit",Damage()==100);a.Clear();b.Clear();
 Mod(a,4120,2000);Mod(b,4121,1000);Mod(a,4124,4000);Mod(b,4125,2000);
 Check("counter and combo",Damage(FightActionKind.Counter)==110&&Damage(FightActionKind.Combo)==120);a.Clear();b.Clear();
 Mod(a,4130,4000);Mod(b,4131,1000);Mod(a,4133,2000);Mod(b,4134,1000);Check("skill and basic",Damage()==110&&Damage(FightActionKind.Skill)==130);a.Clear();b.Clear();
 Mod(b,4757,5000);Mod(b,4759,3000);Check("block cap",Damage()==60&&Damage(FightActionKind.Skill)==70);
 Mod(a,4756,4000);Mod(a,4758,3000);Check("penetration",Damage()==90&&Damage(FightActionKind.Skill)==100);a.Clear();b.Clear();
 Mod(a,4790,2000);Mod(b,4791,1000);Check("dot",Damage(periodic:true)==110&&Damage()==100);a.Clear();b.Clear();
 Mod(a,4126,5000);Mod(b,4127,2000);Mod(a,4136,1000);Damage();Check("steal & received heal",left.health==544);a.Clear();b.Clear();
 Mod(b,4118,10000);Damage();Check("counter",turn.counters.Count>0);turn.counters.Clear();Mod(a,4119,5000);Damage();Check("resist counter",turn.counters.Count==0);a.Clear();b.Clear();
 right.participant.ownedHeroId=0;other.participant.ownedHeroId=0;
 inputs.bonuses[0]=b;
 Mod(a,4122,10000);MechanicsBasic(left,turn,FightActionKind.Normal,false);Check("combo",turn.round.actions.Count==2);
 turn.round.actions.Clear();Mod(b,4123,5000);MechanicsBasic(left,turn,FightActionKind.Normal,false);Check("combo resistance",turn.round.actions.Count==1);
 a.Clear();b.Clear();right.participant.ownedHeroId=129;other.participant.ownedHeroId=133;left.participant.ownedHeroId=0;
 turn.enemies=new[]{left};turn.allies=new[]{right,other};turn.round.actions.Clear();
 Mod(c,4106,10000);MechanicsBasic(left,turn,FightActionKind.Normal,false);Check("taunt",turn.round.actions.First().selectorIds.Single()==3);
 right.participant.speed=100;other.participant.speed=90;left.participant.speed=80;Mod(c,4737,2000);
 Check("speed",OrderParticipants(turn.allies,turn.enemies,turn.round,turn.lane,turn.waveId,inputs,0).First()==other);
 var s=new HomeVillageSave{a=first};var hunting=ResolveHunting(s,125,Config.Excel.exploreDispatchEventConfig[1],"freeze077");
 first.equipment[0].affixes.Clear();first.modifiers.Clear();
 var replay=hunting.report.CapturePlayback();
 Check("hunting detached",hunting.attributes.equipment[0].affixes.Count==3 && replay.formation[0].members[0].attributes.equipment[0].id==9007199254741001L);
 var heroes=new[]{first,second,third};
 var party=heroes.Select(item=>new[]{new HeroEntity(new HomeVillageSave{a=item},item.heroId)}).ToArray();
 var simple=Resolve(101002,party,heroes);
 first.modifiers[4129]=0;
 var zero=Resolve(101002,party,heroes);
 simple.attemptId=zero.attemptId;
 foreach(var l in zero.formation)l.members[0].attributes.modifiers.Clear();
 Check("zero compatibility",JsonConvert.SerializeObject(simple)==JsonConvert.SerializeObject(zero));
 first.modifiers[4129]=1000;
 var actual=Resolve(101002,party,heroes);var moved=Resolve(101002,actual.formation.Select(l=>l.GetMembers()).ToArray(),actual.inputs.Capture(),actual.attemptId);
 Check("same attempt",JsonConvert.SerializeObject(actual)==JsonConvert.SerializeObject(moved));
 }
}
