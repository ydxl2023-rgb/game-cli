using Oathx.Sql;
class Program {
static int count;
static void Check(bool b,string n){if(!b)throw new Exception(n);count++;Console.WriteLine("PASS "+n);}
static void Reject(Action a,string n){bool b=false;try{a();}catch{b=true;}Check(b,n);}
static async Task Main(){
var path=Path.Combine(Path.GetTempPath(),"sql-"+Guid.NewGuid()+".db");
try{
using(var db=SqlDatabase.Open(path)){
Check(db.schemaVersion==0,"initial version");
ISqlDatabase api=db;
Check(api.Transaction(s=>42)==42,"generic interface result");
Check(api.Transaction<string>(s=>null)==null,"generic null result");
api.Execute("CREATE TABLE typed_result(id INTEGER PRIMARY KEY)");
Check(api.Transaction(s=>{s.Execute("INSERT INTO typed_result VALUES(1)");return "committed";})=="committed" && (long)api.Scalar("SELECT count(*) FROM typed_result")==1,"typed result after commit");
bool escaped=false;try{var value=api.Transaction<int>(s=>{s.Execute("INSERT INTO typed_result VALUES(2)");throw new InvalidOperationException("failure");});escaped=true;}catch(InvalidOperationException){}
Check(!escaped && (long)api.Scalar("SELECT count(*) FROM typed_result")==1,"typed failure rolls back without result");
api.Execute("CREATE TABLE deferred_result(id INTEGER REFERENCES typed_result(id) DEFERRABLE INITIALLY DEFERRED)");
escaped=false;try{var value=api.Transaction(s=>{s.Execute("INSERT INTO deferred_result VALUES(999)");return 7;});escaped=true;}catch(SqlException){}
Check(!escaped && (long)api.Scalar("SELECT count(*) FROM deferred_result")==0,"commit failure rolls back and withholds result");
Check(api.Transaction(s=>3)==3,"usable after commit failure");

Check(db.Migrate(1,s=>s.Execute("CREATE TABLE items(id INTEGER PRIMARY KEY,name TEXT,n INTEGER,r REAL,b BLOB,empty BLOB,opt TEXT)")),"migration");
Check(db.Query("PRAGMA table_info(items)").Count==7,"read metadata pragma");
Check(!db.Migrate(1,s=>throw new Exception()),"migration once");Reject(()=>db.Migrate(3,s=>{}),"migration gap");
var text="\u9a91\u58eb\ud83d\ude00' OR 1=1;--\0end";var bytes=new byte[]{0,1,255};
Check(db.Execute("INSERT INTO items VALUES(?,?,?,?,?,?,?)",1,text,long.MaxValue,1.25,bytes,Array.Empty<byte>(),null)==1,"insert");bytes[0]=99;
var row=db.Query("SELECT * FROM items")[0];Check(row.GetString("name")==text,"unicode injection NUL");Check(row.GetInt64("n")==long.MaxValue&&row.GetDouble("r")==1.25,"numeric precision");Check(row.GetBlob("b")[0]==0&&row.GetBlob("empty").Length==0&&row.IsNull("opt"),"blob null");var copy=row.GetBlob("b");copy[0]=99;Check(row.GetBlob("b")[0]==0,"blob copy");
Check((long)db.Scalar("SELECT ?",true)==1,"bool");
Reject(()=>db.Query("SELECT ?"),"missing parameter");Reject(()=>db.Query("SELECT 1",2),"extra parameter");Reject(()=>db.Query("SELECT ?",1.2m),"decimal");Reject(()=>db.Query("SELECT ?",double.NaN),"NaN");Reject(()=>db.Query("SELECT ?",ulong.MaxValue),"unsigned overflow");
Reject(()=>db.Execute("INSERT INTO items(id) VALUES(2); DELETE FROM items"),"multiple statements");Check((long)db.Scalar("SELECT count(*) FROM items")==1,"tail no writes");
Reject(()=>db.Query("DELETE FROM items"),"query mutation");Reject(()=>db.Execute("BEGIN"),"manual transaction");Reject(()=>db.Execute("PRAGMA user_version=99"),"manual version");
Reject(()=>db.Transaction(s=>{s.Execute("INSERT INTO items(id) VALUES(2)");throw new Exception();}),"rollback");Check((long)db.Scalar("SELECT count(*) FROM items")==1,"rollback count");Reject(()=>db.Transaction(s=>db.Transaction(t=>{})),"nested transaction");
Reject(()=>db.Migrate(2,s=>{s.Execute("CREATE TABLE doomed(id INTEGER)");throw new Exception();}),"migration rollback");Check(db.schemaVersion==1&&(long)db.Scalar("SELECT count(*) FROM sqlite_master WHERE name='doomed'")==0,"atomic schema version");
Reject(()=>db.Transaction(s=>{try{s.Execute("INSERT OR ROLLBACK INTO items(id) VALUES(1)");}catch{}s.Execute("INSERT INTO items(id) VALUES(77)");}),"engine rollback aborts transaction");Check((long)db.Scalar("SELECT count(*) FROM items WHERE id=77")==0,"no autocommit after engine rollback");
Reject(()=>db.Transaction(s=>db.Dispose()),"dispose callback rejected");
db.Execute("CREATE TABLE child(id INTEGER REFERENCES items(id))");Reject(()=>db.Execute("INSERT INTO child VALUES(99)"),"FK");
var entered=new ManualResetEventSlim();var release=new ManualResetEventSlim();var writer=Task.Run(()=>db.Transaction(s=>{s.Execute("INSERT INTO items(id) VALUES(3)");entered.Set();release.Wait(5000);}));Check(entered.Wait(5000),"writer");var reader=Task.Run(()=>db.Scalar("SELECT count(*) FROM items"));await Task.Delay(100);Check(!reader.IsCompleted,"concurrent isolation");release.Set();await writer;Check((long)await reader==2,"committed read");
}
using(var db=SqlDatabase.Open(path)){Check((long)db.Scalar("SELECT count(*) FROM items")==2&&db.schemaVersion==1,"disk reopen");}
var closed=SqlDatabase.Open(path);closed.Dispose();closed.Dispose();Reject(()=>closed.Query("SELECT 1"),"disposed");File.Delete(path);Check(!File.Exists(path),"released handles");Console.WriteLine("Assertions="+count);
}finally{foreach(var s in new[]{"","-wal","-shm"})if(File.Exists(path+s))File.Delete(path+s);}
}}
