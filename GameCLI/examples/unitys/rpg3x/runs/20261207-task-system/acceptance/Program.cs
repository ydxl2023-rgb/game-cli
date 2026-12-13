using Config;
using Newtonsoft.Json;
using Oathx.Rpc;
class Program {
static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
static void Main(){
var dir=Path.Combine(Path.GetTempPath(),"task-"+Guid.NewGuid());Directory.CreateDirectory(dir);var path=Path.Combine(dir,"test.db");MasterData original;
using(var h=new ServerHarness(path,null,null)){
original=h.login.data;Check(original.tasks.Count==18,"login initializes18 tasks");var m=new MasterEntity();m.ApplyData(original);var hero=m.GetHero(m.mainHeroId);Check(m.tasks.GetStatus(60001)==TaskStatus.Active,"initial active");
Rpc.TaskReceive(new ReqTaskReceive{taskId=60001,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.taskCode!=0,"premature reward rejected");
Rpc.TaskFinishTalk(new ReqTaskFinishTalk{taskId=60002,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.taskCode!=0,"future task rejected");
Rpc.TaskFinishTalk(new ReqTaskFinishTalk{taskId=60001,sessionToken="bad"});XNetRpc.Update(.1f);Check(h.taskCode==(int)ServerError.Unauthorized,"authorization checked");
Rpc.TaskFinishTalk(new ReqTaskFinishTalk{taskId=60001,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.taskCode==0&&m.ApplyTasks(h.taskResponse),"real RPC completes task");Check(m.tasks.GetStatus(60001)==TaskStatus.Ready&&m.tasks.GetCurrentTask().taskId==60001,"pending receipt blocks advance");Check(ReferenceEquals(hero,m.GetHero(m.mainHeroId)),"hero identity preserved");var rev=h.taskResponse.revision;
Rpc.TaskFinishTalk(new ReqTaskFinishTalk{taskId=60001,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.taskResponse.revision==rev&&!m.ApplyTasks(h.taskResponse),"duplicate completion ignored");
Rpc.TaskReceive(new ReqTaskReceive{taskId=60001,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);m.ApplyTasks(h.taskResponse);Check(m.tasks.GetCurrentTask().taskId==60002,"receipt advances");rev=h.taskResponse.revision;
Rpc.TaskReceive(new ReqTaskReceive{taskId=60001,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.taskResponse.revision==rev,"duplicate receipt ignored");
}
using(var db=new DataBaseService(path)){
var data=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data;Check(data.tasks.Single(x=>x.taskId==60001).claimed,"reopen restores receipt");Check(JsonConvert.SerializeObject(data.heros)==JsonConvert.SerializeObject(original.heros),"hero graph unchanged");db.FinishTaskTalk(60002);db.ReceiveTask(60002);Check(db.FinishTaskTalk(60003).tasks.Single(x=>x.taskId==60003).claimed,"60003 auto receipt");Check(db.FinishTaskTalk(60004)==null,"FinishTalk cannot complete hero recruitment");Check(db.AdvanceTask(60004,1).tasks.Single(x=>x.taskId==60004).claimed,"trusted recruitment auto receipt");db.AdvanceTask(60101,1);var reward=db.ReceiveTask(60101);var item=Excel.taskConfig[60101].Rewards[0];Check(reward.resources[item.Id]==item.Num,"reward amount correct");var repeat=db.ReceiveTask(60101);Check(repeat.resources[item.Id]==item.Num&&repeat.revision==reward.revision,"reward exactly once");}
using(var db=new DataBaseService(path)){Check(db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data.tasks.Single(x=>x.taskId==60101).claimed,"reward receipt survives restart");}
using(var db=new DataBaseService(path)){
db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception());db.AdvanceTask(60102,1);
var item=Excel.taskConfig[60102].Rewards.Last();
using(var sql=Oathx.Sql.SqlDatabase.Open(path)){sql.Execute("INSERT OR REPLACE INTO master_resources VALUES(?,?)",item.Id,long.MaxValue);}
bool failed=false;try{db.ReceiveTask(60102);}catch(OverflowException){failed=true;}Check(failed,"overflow rejects reward transaction");
var data=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data;Check(!data.tasks.Single(x=>x.taskId==60102).claimed,"failed reward does not claim task");Check(data.resources[item.Id]==long.MaxValue,"failed reward preserves balance");
}
MasterData beforeUpgrade;
using(var db=new DataBaseService(path)){beforeUpgrade=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data;}
var fixture=new System.Diagnostics.ProcessStartInfo("python"){UseShellExecute=false};fixture.ArgumentList.Add("-c");fixture.ArgumentList.Add("import sqlite3,sys; c=sqlite3.connect(sys.argv[1]); c.execute('DROP TABLE master_tasks'); c.execute('PRAGMA user_version=3'); c.commit(); c.close()");fixture.ArgumentList.Add(path);using(var process=System.Diagnostics.Process.Start(fixture)){process.WaitForExit();Check(process.ExitCode==0,"old v3 fixture prepared");}
using(var db=new DataBaseService(path)){
var migrated=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception("v3 must not recreate player")).data;
Check(migrated.tasks.Count==18&&migrated.tasks.All(x=>x.progress==0&&!x.claimed),"v3 migration initializes18 tasks");
Check(JsonConvert.SerializeObject(migrated.heros)==JsonConvert.SerializeObject(beforeUpgrade.heros),"v3 migration preserves full hero graph");
Check(JsonConvert.SerializeObject(migrated.resources)==JsonConvert.SerializeObject(beforeUpgrade.resources),"v3 migration preserves resources");
Check(JsonConvert.SerializeObject(migrated.chapters)==JsonConvert.SerializeObject(beforeUpgrade.chapters),"v3 migration preserves chapters");
Check(migrated.pid==beforeUpgrade.pid&&migrated.mainHeroId==beforeUpgrade.mainHeroId&&migrated.revision==beforeUpgrade.revision,"v3 migration preserves player identity and revision");
}
using(var sql=Oathx.Sql.SqlDatabase.Open(path)){Check(sql.schemaVersion==4,"v3 upgraded to schema4");}
Console.WriteLine("PASS ALL");}}
