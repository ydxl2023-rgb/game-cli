using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
public static class Program
{
 public static void Main(string[] args)
 {
  var root=args[0];
  var path=Path.Combine(root,"client/Assets/Data/Jsons/Excels/FightPlayConfig.bytes");
  Config.Excel.fightPlayConfig=JObject.Parse(File.ReadAllText(path))["data"].ToObject<Dictionary<int,Config.FightPlay>>();
  path=Path.Combine(root,"client/Assets/Data/Jsons/Excels/FightModelConfig.bytes");
  Config.Excel.fightModelConfig=JObject.Parse(File.ReadAllText(path))["data"].ToObject<Dictionary<int,Config.FightModel>>();
  var entries=JObject.Parse(File.ReadAllText(Path.Combine(root,"client/Assets/Data/Jsons/Excels/BattleEntryConfig.bytes")))["data"];
  var common=JObject.Parse(File.ReadAllText(Path.Combine(root,"client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes")))["data"];
  var language=JObject.Parse(File.ReadAllText(Path.Combine(root,"client/Assets/Data/Jsons/Excels/LanguageConfig.bytes")))["data"];
  var output=new List<object>();
  foreach(var input in args.Skip(1))
  {
   var raw=File.ReadAllText(input);var json=JObject.Parse(raw);
   if(json["stageId"]==null) throw new Exception("Actual archive has no stageId");
   var before=JsonConvert.DeserializeObject<FightReport>(raw);var canonical=JsonConvert.SerializeObject(before);
   var after=before.CapturePlayback();
   var afterJson=JObject.FromObject(after);
   var actionCount=after.formation.SelectMany(l=>l.encounters).SelectMany(e=>e.rounds).SelectMany(q=>q.actions).Count();
   if(after.stageId!=before.stageId || canonical!=JsonConvert.SerializeObject(before))throw new Exception("Identity/source mutated");
   if(!after.formation.SelectMany(l=>l.encounters).SelectMany(e=>e.rounds).SelectMany(q=>q.actions).All(x=>x.playback!=null))throw new Exception("Missing playback");
   var nameTextId=(int)entries[after.stageId.ToString()]["NameTextID"];
   var context=(string)common[nameTextId.ToString()]["Context"];
   var title=int.TryParse(context,out var languageId)?(string)language[context]:context;
   output.Add(new{input,stageIdPresent=true,before.stageId,before.ruleVersion,before.formatVersion,capturedStageId=after.stageId,sourceUnmodified=true,actionCount,playbackDefinitionsPresent=true,nameTextId,title});
  }
  File.WriteAllText("results.json",JsonConvert.SerializeObject(output,Formatting.Indented));
  Console.WriteLine(JsonConvert.SerializeObject(new{passed=output.Count,scope="Actual current FightReport/FightResolver with real archives and formal model/play/text data; infrastructure/config facade stubs; no Unity/UI execution",results=output},Formatting.Indented));
 }
}
