using Config;
using Oathx.Rpc;
class Program {
static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
static void Main(){
var dir=Path.Combine(Path.GetTempPath(),"skill-"+Guid.NewGuid());Directory.CreateDirectory(dir);var path=Path.Combine(dir,"test.db");int heroId;int sid;long rev;
using(var h=new ServerHarness(path,null,null)){
var hero=h.login.data.heros.Single(x=>x.heroId==h.login.data.mainHeroId);heroId=hero.heroId;sid=Excel.characterConfig[hero.configurationId].SkillList.First(x=>!hero.skills.ContainsKey(x));
Rpc.StudySkill(new ReqStudySkill{heroId=heroId,skillId=sid,sessionToken="bad"});XNetRpc.Update(.1f);Check(h.skillCode==(int)ServerError.Unauthorized,"invalid session rejected");
Rpc.StudySkill(new ReqStudySkill{heroId=heroId,skillId=999999,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.skillCode==(int)ServerError.InvalidRequest,"foreign skill rejected");
Rpc.StudySkill(new ReqStudySkill{heroId=heroId,skillId=sid,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.skillCode==0&&h.skillResponse.level==1,"generated RPC learns skill");rev=h.skillResponse.revision;Check(rev==h.login.data.revision+1,"revision advances once");
Rpc.StudySkill(new ReqStudySkill{heroId=heroId,skillId=sid,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.skillResponse.revision==rev,"repeat learning is idempotent");
var locked=h.login.data.heros.First(x=>!x.unlocked);Rpc.StudySkill(new ReqStudySkill{heroId=locked.heroId,skillId=sid,sessionToken=h.login.sessionToken});XNetRpc.Update(.1f);Check(h.skillCode==(int)ServerError.InvalidRequest,"locked hero rejected");}
using(var db=new DataBaseService(path)){var data=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data;Check(data.heros.Single(x=>x.heroId==heroId).skills[sid]==1&&data.revision==rev,"reopen restores learning");}
using(var sql=Oathx.Sql.SqlDatabase.Open(path)){sql.Execute("UPDATE hero_ranks SET level=2 WHERE hero_id=? AND kind=0 AND id=?",heroId,sid);}
using(var db=new DataBaseService(path)){db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception());Check(db.StudySkill(heroId,sid).level==2,"repeat never downgrades");Check(db.StudySkill(999999,sid)==null,"missing hero rejected");}
Console.WriteLine("PASS ALL");}}
