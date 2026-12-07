using Config;
using Newtonsoft.Json;
using Oathx.Sql;
class Program {
static void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("PASS "+n);}
static string Snap(object v){return JsonConvert.SerializeObject(v);}
static void Main(){
var root=Path.Combine(Path.GetTempPath(),"full-login-"+Guid.NewGuid());Directory.CreateDirectory(root);var db=Path.Combine(root,"p.db");string original;
using(var s=new ServerHarness(db,null,null)){
var data=s.login.data;Check(data?.hero!=null,"login delivers hero without Home request");var h=data.hero;
Check(h.equipment.Count>0&&h.skills.Count>0&&h.talents.Count>0,"equipment skills talents present");original=Snap(data);s.Authenticate();Check(original==Snap(s.login.data),"repeat login stable");
var home=new HomeEntity();home.ApplyHero(data);Check(Snap(home.hero.Capture())==Snap(h),"client snapshot equals login graph");h.equipment.First().Value.number=99;Check(home.hero.Capture().equipment.First().Value.number!=99,"client detached from incoming item");home.Destroy();}
const decimal precise=123.4567890123456789012345678m;string id;
using(var sql=SqlDatabase.Open(db)){id=sql.Query("SELECT guid FROM hero_items ORDER BY part")[0].GetString("guid");sql.Execute("INSERT INTO item_attributes VALUES(?,2,0,999999,0,?,42,0)",id,precise.ToString(System.Globalization.CultureInfo.InvariantCulture));sql.Execute("INSERT INTO item_sockets VALUES(?,0,1,123)",id);sql.Execute("INSERT INTO item_skills VALUES(?,0,12,1,999999)",id);sql.Execute("UPDATE hero_items SET reward_id=1,reward_number=125 WHERE guid=?",id);sql.Execute("INSERT INTO item_extensions VALUES(?,?,?)",id,"preserved",new string('x',18000));}
string full;
using(var s=new ServerHarness(db,null,null)){var item=s.login.data.hero.equipment.Values.Single(x=>x.guid==id);Check(item.viceAttrs[0].value==precise,"SQL and RPC preserve precise decimal");Check(item.slotAttrs[0].value==123&&item.skillAttrs[0].skillId==999999&&item.resolvePrice.number==125,"nested item collections survive");Check(item.legacyFields["preserved"].Length==18000,"large extension survives");full=Snap(s.login.data);var home=new HomeEntity();home.ApplyHero(s.login.data);Check(Snap(home.hero.Capture())==Snap(s.login.data.hero),"full client graph matches reply");item.viceAttrs[0].value=0;Check(home.hero.Capture().equipment.Values.Single(x=>x.guid==id).viceAttrs[0].value==precise,"nested values are detached");home.Destroy();}
using(var s=new ServerHarness(db,null,null)){Check(Snap(s.login.data)==full,"restart rereads full graph");var bad=s.Login(s.LoginRequest("bad"));Check(bad.code!=0&&bad.reply.data==null,"failed login carries no data");}
Console.WriteLine("PASS ALL");}}
