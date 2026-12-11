using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
public static class Program
{
 static readonly List<object> results = new();
 static void Check(bool passed, string name, object details=null)
 {
  results.Add(new { name, passed, details });
  if (!passed) throw new Exception(name);
 }
 static T[] Load<T>(string name) { return JsonConvert.DeserializeObject<T[]>(File.ReadAllText(name+".json")); }
 static string Canonical(FightReport report)
 {
  var json=JObject.Parse(JsonConvert.SerializeObject(report));json.Remove("attemptId");
  return json.ToString(Formatting.None);
 }
 public static void Main()
 {
  Config.Excel.fightRuleConfig=Load<Config.FightRule>("FightRule").ToDictionary(x=>x.ID);
  Config.Excel.fightModelConfig=Load<Config.FightModel>("FightModel").ToDictionary(x=>x.ID);
  Config.Excel.fightLaneConfig=Load<Config.FightLane>("FightLane").ToDictionary(x=>x.ID);
  Config.Excel.fightWaveConfig=Load<Config.FightWave>("FightWave").ToDictionary(x=>x.ID);
  Config.Excel.fightPlayConfig=Load<Config.FightPlay>("FightPlay").ToDictionary(x=>x.ID);
  var attributes=JArray.Parse(File.ReadAllText("HeroAttributes.json")).Where(x=>x["BaseAttack"]!=null).Select(x=>new BlacksmithAttributes {heroId=(int)x["ID"],baseAttack=(int)x["BaseAttack"],baseHealth=(int)x["BaseHealth"],baseArmor=(int)x["BaseArmor"]}).ToArray();
  foreach (int stage in new[]{101003,101004})
  {
   var party=new[]{new[]{125,143},new[]{127,139},new[]{129,133}}.Select(l=>l.Select(id=>new HeroEntity{configurationId=id,healthPercent=100}).ToArray()).ToArray();
   var report=FightResolver.Resolve(stage,party,attributes);
   Check(report.stageId==stage&&report.formation.Sum(l=>l.GetMembers().Length)==6,"stage-and-real-six-input-"+stage,new{report.won,report.wins});
   Check(report.firstClearRewards[0].itemId==(stage==101003?83008:83003)&&report.firstClearRewards[1].itemId==70008,"original-first-rewards-"+stage);
   Check(report.formation.All(l=>l.encounters.Last().enemies.All(e=>e.modelId==(stage==101003?50003:50004))),"actual-original-boss-"+stage);
   Check(report.formation.All(l=>l.encounters[0].enemies.All(e=>e.modelId>= (stage==101003?30015:30022))),"stage-enemies-not-copied-report-"+stage);
   Check(Canonical(report)==Canonical(FightResolver.Resolve(stage,party,attributes)),"nonrandom-fixed-determinism-"+stage);
   var bossCasts=report.formation.SelectMany(l=>l.encounters.Last().rounds).SelectMany(x=>x.actions).Where(a=>a.playId==8000001).ToArray();
   Check(bossCasts.Length>0&&bossCasts.All(a=>a.effects.Take(3).All(e=>e.targets.All(t=>t.delta<0))&&a.effects.Last().targets.Single().delta==0),"actual-boss-three-hits-then-lifesteal-state-"+stage);
   var bossModel=Config.Excel.fightModelConfig[stage==101003?50003:50004];
   Check(bossModel.SkillID==8000001&&bossModel.SkillRounds==2&&bossModel.SkillTargetCount==0&&bossModel.SkillDamageBps==6300&&bossModel.SkillHits==3&&bossModel.LifeStealBps==10000&&bossModel.LifeStealRounds==2,"complete-source-boss-skill-fields-"+stage);
   bool coefficientMatches=true;
   foreach (var lane in report.formation)
   {
    var boss=lane.encounters.Last().enemies.Single();
    var targets=lane.GetMembers().ToDictionary(m=>m.instanceId,m=>m);
    foreach(var action in lane.encounters.Last().rounds.SelectMany(x=>x.actions).Where(a=>a.playId==8000001))
    foreach(var effect in action.effects.Take(3))
    foreach(var target in effect.targets)
    {
     int damage=Math.Max(1,(int)((long)boss.attack*6300*100/(10000L*(100+targets[target.instanceId].armor)*3)));
     coefficientMatches&=-target.delta==Math.Min(target.health-target.delta,damage);
    }
   }
   Check(coefficientMatches,"actual-boss-hit-delta-uses-63percent-"+stage);
   File.WriteAllText("report-"+stage+".json",JsonConvert.SerializeObject(report,Formatting.Indented));
   var weak=party.Select(l=>l.Select(h=>new HeroEntity{configurationId=h.configurationId,healthPercent=5}).ToArray()).ToArray();
   Check(!FightResolver.Resolve(stage,weak,attributes).won,"actual-low-health-failure-"+stage);
   var frozen=report.formation.Select(l=>l.GetMembers()).ToArray();
   Check(Canonical(report)==Canonical(FightResolver.Resolve(stage,frozen,report.inputs.Capture(),report.attemptId)),"same-attempt-capture-"+stage);
  }
  var sourceParty=new[]{new[]{125,139},new[]{129},new[]{133}}.Select(l=>l.Select(id=>new HeroEntity{configurationId=id,healthPercent=100}).ToArray()).ToArray();
  var old=FightResolver.Resolve(101002,sourceParty,attributes);
  Check(old.stageId==101002&&old.firstClearRewards[0].itemId==81001,"fixed-stage-isolation-original101002");
  foreach (int stage in new[]{101001,101002})
  {
   foreach (int hp in new[]{100,45})
   {
    var party=sourceParty.Select(l=>l.Select(h=>new HeroEntity{configurationId=h.configurationId,healthPercent=hp}).ToArray()).ToArray();
    Check(Canonical(FightResolver.Resolve(stage,party,attributes))==Canonical(BaselineFightResolver.Resolve(stage,party,attributes)),"unchanged-stage-exact-actions-"+stage+"-"+hp);
   }
  }
  var mage=Config.Excel.fightModelConfig[139];mage.SkillRandomTargets=true;
  var random=FightResolver.Resolve(101002,sourceParty,attributes);
  var input=random.formation.Select(l=>l.GetMembers()).ToArray();
  Check(Canonical(random)==Canonical(FightResolver.Resolve(101002,input,random.inputs.Capture(),random.attemptId)),"random-targets-freeze-existing-attempt");
  var casts=random.formation.SelectMany(l=>l.encounters).SelectMany(e=>e.rounds).SelectMany(x=>x.actions).Where(a=>a.playId==2003901).ToArray();
  Check(casts.Length>0&&casts.All(a=>a.effects.All(e=>e.targets.Select(t=>t.instanceId).Distinct().Count()==e.targets.Count)),"random-targets-distinct-without-replacement");
  var orders=new HashSet<string>();
  for(int i=0;i<24;i++)
  {
   var one=FightResolver.Resolve(101002,input,random.inputs,"random-parameter-"+i);
   var cast=one.formation.SelectMany(l=>l.encounters).SelectMany(e=>e.rounds).SelectMany(x=>x.actions).First(a=>a.playId==2003901);
   orders.Add(string.Join(",",cast.effects.First().targets.Select(t=>t.instanceId)));
  }
  Check(orders.Count>1,"different-attempts-produce-random-target-order",orders);
  var firstWave=Config.Excel.fightWaveConfig.Values.First(w=>w.StageID==101002&&w.Wave==1);
  firstWave.Monsters=new List<int>{30008,30009,30010,30008,30009};
  firstWave.MiddleMonsters=firstWave.Monsters.ToList();
  firstWave.LowerMonsters=firstWave.Monsters.ToList();
  var fullParty=new[]{new[]{139,125},new[]{129},new[]{133}}.Select(l=>l.Select(id=>new HeroEntity{configurationId=id,healthPercent=100}).ToArray()).ToArray();
  foreach (int count in new[]{1,3})
  {
   mage.SkillTargetCount=count;
   var five=FightResolver.Resolve(101002,fullParty,attributes);
   var frozen=five.formation.Select(l=>l.GetMembers()).ToArray();
   var subsets=new HashSet<string>();
   for (int i=0;i<24;i++)
   {
    var sample=FightResolver.Resolve(101002,frozen,five.inputs,"sample-"+i);
    var cast=sample.formation.First().encounters.First().rounds.First().actions.First();
    Check(cast.effects.First().targets.Count==count,"random-selection-cardinality-"+count+"-"+i);
    subsets.Add(string.Join(",",cast.effects.First().targets.Select(t=>t.instanceId).OrderBy(x=>x)));
   }
   Check(subsets.Count>1,"random-selection-distinct-subsets-count-"+count,subsets);
  }
  File.WriteAllText("results.json",JsonConvert.SerializeObject(results,Formatting.Indented));
  Console.WriteLine(JsonConvert.SerializeObject(new{passed=results.Count,results},Formatting.Indented));
 }
}
