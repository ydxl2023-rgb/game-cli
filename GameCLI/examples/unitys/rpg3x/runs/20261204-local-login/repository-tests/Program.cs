using Oathx.Sql;
class Program {
 static int count;
 static void Check(bool condition,string name) {if(!condition)throw new Exception(name);count++;Console.WriteLine("PASS "+name);}
 static void Reject<T>(Action action,string name) where T:Exception {try{action();throw new Exception("Expected failure: "+name);}catch(T){Check(true,name);}}
 static void Main() {
 var folder=Path.Combine(Path.GetTempPath(),"account-test-"+Guid.NewGuid());Directory.CreateDirectory(folder);
 try {
 var id=Config.Excel.characterConfig.Values.First(v=>v.Type==1).ID;
 var entity=new HeroEntity(id,id);entity.Unlock();var hero=entity.Capture();entity.Destroy();
 var path=Path.Combine(folder,"main.db");var legacy=Path.Combine(folder,"missing.json");var account=Guid.NewGuid().ToString("N");
 long created;string equipmentGuid;
 using(var db=SqlDatabase.Open(path)) {
 Reject<InvalidOperationException>(()=>new LocalAccountRepository(db),"account migration requires hero v1");
 var heroes=new LocalHeroRepository(db,hero,legacy);var first=heroes.EnterHome(id);
 equipmentGuid=(string)first.hero.equipment.First().Value["guid"];
 var accounts=new LocalAccountRepository(db);Check(db.schemaVersion==2,"migration advances to v2");
 Reject<ArgumentException>(()=>accounts.Login(Guid.NewGuid().ToString(),1),"reject GUID with separators");
 Reject<ArgumentException>(()=>accounts.Login(" "+account+" ",1),"reject whitespace around GUID");
 Reject<ArgumentOutOfRangeException>(()=>accounts.Login(account,0),"reject invalid server selection");
 Check((long)db.Scalar("SELECT count(*) FROM local_account")==0,"invalid requests create no account");
 var login=accounts.Login(account,1);created=login.tmcreate;
 Check(login.pid==1 && created>0 && login.loginAt==created,"initial local login commits profile");
 db.Execute("UPDATE local_account SET login_at=0 WHERE pid=1");
 var again=accounts.Login(account.ToUpperInvariant(),7);
 Check(again.pid==1 && again.tmcreate==created && again.loginAt>0,"same GUID case insensitive stable identity and refreshed login");
 Check((long)db.Scalar("SELECT server_id FROM local_account")==7,"server is last selection only");
 Reject<InvalidOperationException>(()=>accounts.Login(Guid.NewGuid().ToString("N"),9),"another account cannot access existing hero profile");
 Check((long)db.Scalar("SELECT server_id FROM local_account")==7,"rejected account leaves metadata unchanged");
 var after=new LocalHeroRepository(db,hero,legacy).EnterHome(id);
 Check((string)after.hero.equipment.First().Value["guid"]==equipmentGuid,"hero identity survives account migration");
 }
 using(var db=SqlDatabase.Open(path)) {
 var heroes=new LocalHeroRepository(db,hero,legacy);var accounts=new LocalAccountRepository(db);var login=accounts.Login(account,2);
 Check(login.pid==1 && login.tmcreate==created,"profile reopens with stable creation and player identity");
 Check((string)heroes.EnterHome(id).hero.equipment.First().Value["guid"]==equipmentGuid,"schema2 reopened hero keeps authoritative GUID");
 Check((long)db.Scalar("SELECT count(*) FROM local_account")==1,"different demo server does not create another profile");
 }
 using(var db=SqlDatabase.Open(Path.Combine(folder,"rollback.db"))) {
 new LocalHeroRepository(db,hero,legacy);db.Execute("CREATE TABLE local_account(dummy INTEGER)");
 Reject<SqlException>(()=>new LocalAccountRepository(db),"migration collision fails explicitly");
 Check(db.schemaVersion==1,"failed migration leaves committed schema v1");
 db.Execute("DROP TABLE local_account");new LocalAccountRepository(db);Check(db.schemaVersion==2,"migration can retry after failure");
 }
 Console.WriteLine("TOTAL "+count+" passed");
 } finally {Directory.Delete(folder,true);}
 }
}
