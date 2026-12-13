using System;
using System.IO;
using Newtonsoft.Json.Linq;
using Oathx.UnityCLI.Editor;
UnityEngine.Application.dataPath=args[0];
var ops=JArray.Parse(File.ReadAllText(args[1]));
int count=0;
string stage=Path.Combine(Path.GetDirectoryName(args[1]),"config-staged");
Directory.CreateDirectory(stage);
foreach(string name in new[]{"Character","Item"})
 File.Copy(Path.Combine(args[0],"../../config/prop"+name+".xlsx"),Path.Combine(stage,"prop"+name+".xlsx"),true);
using(var log=new StreamWriter(args[2]))
{
 foreach(var op in ops)
 {
  var request=new UnityCliBridgeRequest { action="set",excelFilePath=Path.Combine(stage,"prop"+(string)op["table"]+".xlsx"),excelHeaderRow=2,excelHeaderRowSet=true,excelKeyField="NumID",excelKey=(string)op["id"],excelField=(string)op["field"],value=(string)op["value"],dryRun=true };
  var preview=UnityCliExcelService.Execute(request);
  request.dryRun=false;
  (ExcelData,string) result=default;
  for(int attempt=0; ; attempt++)
  {
   try { result=UnityCliExcelService.Execute(request); break; }
   catch(IOException) when(attempt<5) { System.Threading.Thread.Sleep(100); }
  }
  log.WriteLine(Newtonsoft.Json.JsonConvert.SerializeObject(result));
  count++;
  if(count%200==0)Console.WriteLine(count+"/"+ops.Count);
 }
}
foreach(string name in new[]{"Character","Item"})
 File.Copy(Path.Combine(stage,"prop"+name+".xlsx"),Path.Combine(args[0],"../../config/prop"+name+".xlsx"),true);
Console.WriteLine("PASS "+count);
