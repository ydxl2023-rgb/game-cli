using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Sql;
class Program {
static int count;
static void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("PASS "+n);count++;}
static string Canon(HeroData h){var j=JObject.FromObject(h);foreach(var e in ((JObject)j["equipment"]).Properties())((JObject)e.Value).Remove("guid");return j.ToString();}
static void Main(){
var root=Path.Combine(Path.GetTempPath(),"init-"+Guid.NewGuid());Directory.CreateDirectory(root);
var id=int.Parse(Excel.propConstById(Excel.CONST_INITIAL_HERO_ID).Value);var hero=new HeroEntity(id,id);hero.Unlock();var expected=hero.Capture();hero.Destroy();
var db=Path.Combine(root,"profile.db");string snapshot;int pid;
using(var storage=new DataBaseService(db)){Check(!File.Exists(db),"constructor has no storage side effects");bool failed=false;try{storage.EnterHome();}catch(InvalidOperationException){failed=true;}Check(failed,"EnterHome does not create hero");}
using(var s=new ServerHarness(db,null,null,false)){Check(s.Invoke(id).error==ServerError.Unauthorized,"unauthenticated Home rejected");s.Authenticate();pid=s.login.pid;var r=s.Invoke(id);Check(r.error==ServerError.None,"generated Host Login Home succeeds");Check(JToken.DeepEquals(JToken.Parse(Canon(r.data.hero)),JToken.Parse(Canon(expected))),"server defaults match domain hero skills talents equipment");snapshot=JsonConvert.SerializeObject(r.data);s.Authenticate();Check(snapshot==JsonConvert.SerializeObject(s.Invoke(id).data),"repeat login retains full hero and item GUIDs");}
using(var sql=SqlDatabase.Open(db)){Check((long)sql.Scalar("SELECT count(*) FROM local_account")==1&&(long)sql.Scalar("SELECT count(*) FROM server_hero")==1,"Login commits account and hero");}
var row=Excel.constConfig[Excel.CONST_INITIAL_HERO_ID];((Dictionary<int,Const>)Excel.constConfig)[Excel.CONST_INITIAL_HERO_ID]=JsonConvert.DeserializeObject<Const>("{\"ID\":90002,\"Value\":\"-1\"}");
using(var s=new ServerHarness(db,null,null)){Check(s.login.pid==pid&&snapshot==JsonConvert.SerializeObject(s.Invoke(id).data),"existing profile survives changed initial configuration and reopen");}
var bad=Path.Combine(root,"bad.db");using(var s=new ServerHarness(bad,null,null,false)){var host=s.Host(s.HostRequest());Check(s.Login(s.LoginRequest(host.reply.ticket)).code==(int)ServerError.StorageFailure,"invalid initial configuration fails login");}
using(var sql=SqlDatabase.Open(bad)){Check((long)sql.Scalar("SELECT count(*) FROM local_account")==0&&(long)sql.Scalar("SELECT count(*) FROM server_hero")==0,"creation failure rolls back both account and hero");}
((Dictionary<int,Const>)Excel.constConfig)[Excel.CONST_INITIAL_HERO_ID]=row;using(var s=new ServerHarness(bad,null,null)){Check(s.Invoke(id).error==ServerError.None,"corrected initial configuration retries successfully");}

var legacy=Path.Combine(root,"legacy.json");var imported=Path.Combine(root,"import.db");
var originalHero=new HeroEntity(id,id);originalHero.Unlock();originalHero.SetLevel(2);
var item=originalHero.Capture().equipment.First();
item.Value["custom"]=new JObject { ["decimal"]=123.456789m,["payload"]=new string('x',18000) };
item.Value["viceAttrs"]=new JArray(new JObject { ["attrId"]=999999,["type"]="ADD",["value"]=123.4567890123456789012345678m,["entryId"]=42,["effectType"]=0 });
item.Value["slotAttrs"]=new JArray(new JObject { ["type"]=1,["value"]=123 });
item.Value["skillAttrs"]=new JArray(new JObject { ["entryId"]=12,["effectType"]=1,["skillId"]=999999 });
item.Value["resolvePrice"]=new JArray(1,125);originalHero.SetEquipment(item.Key,item.Value);HeroStore.Save(legacy,originalHero);
var original=File.ReadAllText(legacy);var graph=JObject.FromObject(originalHero.Capture());originalHero.Destroy();
using(var storage=new DataBaseService(imported)){storage.ImportLegacy(legacy);Check(JToken.DeepEquals(graph,JObject.FromObject(storage.EnterHome().hero)),"explicit import preserves entire Hero and precise equipment graph");Check(File.ReadAllText(legacy)==original,"explicit import preserves legacy source");File.WriteAllText(legacy,"broken");storage.ImportLegacy(legacy);Check(JToken.DeepEquals(graph,JObject.FromObject(storage.EnterHome().hero)),"explicit import never overwrites existing SQL hero");}
using(var server=new ServerHarness(imported,null,null)){Check(JToken.DeepEquals(graph,JObject.FromObject(server.Invoke(id).data.hero)),"Login reuses imported hero instead of configured defaults");}
using(var sql=SqlDatabase.Open(imported)){sql.Execute("DROP TABLE local_account");}
var downgrade=new System.Diagnostics.ProcessStartInfo("python"){UseShellExecute=false};downgrade.ArgumentList.Add("-c");downgrade.ArgumentList.Add("import sqlite3,sys; c=sqlite3.connect(sys.argv[1]); c.execute('PRAGMA user_version=1'); c.close()");downgrade.ArgumentList.Add(imported);
using(var process=System.Diagnostics.Process.Start(downgrade)){process.WaitForExit();Check(process.ExitCode==0,"schema-one fixture preparation completes");}
using(var sql=SqlDatabase.Open(imported)){Check(sql.schemaVersion==1,"fixture starts at schema one");}
using(var server=new ServerHarness(imported,null,null)){Check(JToken.DeepEquals(graph,JObject.FromObject(server.Invoke(id).data.hero)),"schema-one upgrade preserves complete hero including equipment precision");}
using(var sql=SqlDatabase.Open(imported)){Check(sql.schemaVersion==2&&(long)sql.Scalar("SELECT count(*) FROM local_account")==1,"schema upgrade creates account once");}

Console.WriteLine("Assertions="+count);
}}


