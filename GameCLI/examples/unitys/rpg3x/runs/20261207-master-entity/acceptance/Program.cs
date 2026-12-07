using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Sql;
class Program {
static void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("PASS "+n);}
static string Snap(object v){return JsonConvert.SerializeObject(v);}
static void Main(){
int roster=Excel.characterConfig.Values.Count(x=>x.Type==1);
var root=Path.Combine(Path.GetTempPath(),"master-"+Guid.NewGuid());Directory.CreateDirectory(root);var db=Path.Combine(root,"new.db");MasterData defaults;string expected;
using(var s=new ServerHarness(db,null,null)){defaults=s.login.data;Console.WriteLine("roster="+defaults.heros.Count+" configured="+Excel.characterConfig.Values.Count(x=>x.Type==1));Check(defaults.heros.Count==roster,"all configured heroes delivered");Check(defaults.heros.Count(x=>x.unlocked)==1,"only starter unlocked");Check(defaults.heros.Select(x=>x.heroId).Distinct().Count()==roster,"unique hero identities");var items=defaults.heros.SelectMany(x=>x.equipment.Values).ToArray();Check(items.Select(x=>x.guid).Distinct().Count()==items.Length,"equipment GUIDs unique across heroes");Check(defaults.heros.All(x=>x.skills.Count>0&&x.talents.Count>0&&x.equipment.Count>0),"each hero complete");var m=new MasterEntity();Check(m.ApplyData(defaults),"MasterEntity initializes");Check(m.GetHeros().Length==roster&&m.GetUnlockHeros().Length==1&&m.GetLockHeros().Length==roster-1,"master queries partition roster");Check(m.GetHero(m.mainHeroId).unlocked,"main hero owned and unlocked");expected=Snap(m.Capture());defaults.heros[0].equipment.First().Value.number=999;Check(Snap(m.Capture())==expected,"entity detached from received graph");m.Destroy();s.Authenticate();defaults=s.login.data;expected=Snap(defaults);}
using(var s=new ServerHarness(db,null,null)){Check(Snap(s.login.data)==expected,"reopen preserves complete configured hero graph");}
using(var sql=SqlDatabase.Open(db)){sql.Execute("INSERT INTO master_resources VALUES(123,9007199254740993)");sql.Execute("UPDATE master_chapters SET cur_layer=5,max_layer=8,cur_level=3");}
using(var s=new ServerHarness(db,null,null)){Check(s.login.data.resources[123]==9007199254740993L,"large resource integer preserved via RPC");Check(s.login.data.chapters.Count>0&&s.login.data.chapters.Values.All(x=>x.curLayer==5&&x.maxLayer==8&&x.curLevel==3),"all chapter fields read");var m=new MasterEntity();m.ApplyData(s.login.data);var before=Snap(m.Capture());s.login.data.resources[123]=0;s.login.data.chapters.First().Value.curLayer=100;Check(Snap(m.Capture())==before,"resource chapter graph detached");m.Destroy();}
using(var sql=SqlDatabase.Open(db)){
var donor=(long)sql.Scalar("SELECT min(id) FROM server_hero");
for(int n=roster+1;n<=40;n++){
sql.Execute("INSERT INTO server_hero SELECT ?,config,level,experience,unlocked FROM server_hero WHERE id=?",n,donor);
sql.Execute("INSERT INTO hero_ranks SELECT ?,kind,id,level FROM hero_ranks WHERE hero_id=?",n,donor);
foreach(var row in sql.Query("SELECT guid FROM hero_items WHERE hero_id=?",donor)){
var oldGuid=row.GetString("guid");var newGuid=Guid.NewGuid().ToString("N");
sql.Execute("INSERT INTO hero_items SELECT ?,?,part,config,number,level,quality,apparel,reward_id,reward_number FROM hero_items WHERE guid=?",newGuid,n,oldGuid);
foreach(var table in new[]{"item_attributes","item_sockets","item_skills","item_extensions"}){
var columns=sql.Query("PRAGMA table_info("+table+")").Select(r=>r.GetString("name")).Where(x=>x!="guid");var tail=string.Join(",",columns);
sql.Execute("INSERT INTO "+table+" SELECT ?,"+tail+" FROM "+table+" WHERE guid=?",newGuid,oldGuid);
}}}}
using(var s=new ServerHarness(db,null,null)){Check(s.login.data.heros.Count==40,"synthetic 40 hero SQL roster delivered through RPC");var m=new MasterEntity();m.ApplyData(s.login.data);Check(m.GetHeros().Length==40,"40 distinct client entities");var snapshots=m.Capture().heros;var first=snapshots[0];var last=snapshots.Last();Check(first.equipment.Values.First().guid!=last.equipment.Values.First().guid,"same-template heroes own independent equipment");first.skills.Clear();first.talents.Clear();first.equipment.Clear();Check(m.Capture().heros.All(x=>x.skills.Count>0&&x.talents.Count>0&&x.equipment.Count>0),"40-hero skill talent equipment copy isolation");m.Destroy();}
var legacy=Path.Combine(root,"legacy.db");File.Copy("legacy-v2.db",legacy);var baseline=JObject.Parse(File.ReadAllText("legacy-v2.json"));var account=(string)baseline["local_account"][0]["account_id"];var heroId=(int)baseline["server_hero"][0]["id"];
using(var storage=new DataBaseService(legacy)){var data=storage.Login(account,1,()=>defaults).data;Check(data.heros.Count==roster&&data.mainHeroId==heroId,"v2 migration preserves identity and expands roster");var old=data.heros.Single(x=>x.heroId==heroId);Check(old.unlocked&&data.heros.Count(x=>x.unlocked)==1,"migration keeps unlock state only");foreach(var entry in baseline["hero_items"]){var item=old.equipment[(int)entry["part"]];Check(item.guid==(string)entry["guid"]&&item.propId==(int)entry["config"],"legacy equipment identity preserved");}expected=Snap(data);}
using(var storage=new DataBaseService(legacy)){Check(Snap(storage.Login(account,1,()=>throw new Exception("initializer called again")).data)==expected,"v3 reopen does not regenerate graph");}
using(var sql=SqlDatabase.Open(legacy)){Check(sql.schemaVersion==3,"migration version 3");foreach(var table in new[]{"item_attributes","item_sockets","item_skills","item_extensions"}){foreach(var r in baseline[table]){var guid=(string)r["guid"];var rows=sql.Query("SELECT * FROM "+table+" WHERE guid=?",guid);Check(rows.Count>0,"legacy child retained "+table);foreach(var field in ((JObject)r).Properties()){var row=rows[0];var actual=row.IsNull(field.Name)?null:(field.Value.Type==JTokenType.Integer?row.GetInt64(field.Name).ToString():row.GetString(field.Name));Check(actual==(field.Value.Type==JTokenType.Null?null:field.Value.ToString()),"legacy child exact value "+table+"."+field.Name);}}}Check(sql.Query("PRAGMA foreign_key_check").Count==0,"foreign key integrity");}
var rollback=Path.Combine(root,"rollback.db");File.Copy("legacy-v2.db",rollback);try{using var storage=new DataBaseService(rollback);storage.Login(account,1,()=>throw new InvalidOperationException("fixture failure"));throw new Exception("Expected failure");}catch(InvalidOperationException){}using(var sql=SqlDatabase.Open(rollback)){Check(sql.schemaVersion==2&&(long)sql.Scalar("SELECT count(*) FROM server_hero")==1,"failed upgrade rolls back schema and hero");}
Console.WriteLine("PASS ALL");}}



