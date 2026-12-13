using Oathx.Rpc;
using Oathx.Sql;
class Program
{
    static void Check(bool ok,string message) { if(!ok) throw new Exception(message); Console.WriteLine("PASS "+message); }
    [System.Runtime.InteropServices.DllImport("sqlite3",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]
    static extern int sqlite3_open(string name,out IntPtr handle);
    [System.Runtime.InteropServices.DllImport("sqlite3",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]
    static extern int sqlite3_exec(IntPtr handle,string sql,IntPtr callback,IntPtr context,IntPtr error);
    [System.Runtime.InteropServices.DllImport("sqlite3",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr handle);
    static void Main()
    {
        var directory=Path.Combine(Path.GetTempPath(),"world-storage-"+Guid.NewGuid());
        Directory.CreateDirectory(directory);
        var path=Path.Combine(directory,"test.db");
        var state=new HomeWorldCheckpoint { worldId=1, elapsedRaw=1234567890123, spawnRandomState=4000000001u, damageRandomState=3456789012u };
        state.buildings.Add(new WorldBuildingCheckpoint { buildingId=1,hpRaw=500L<<32 });
        state.buildings.Add(new WorldBuildingCheckpoint { buildingId=2,hpRaw=0 });
        state.events.Add(new WorldEventCheckpoint {eventId=10,lastMinute=1200,completed=true});
        state.monsters.Add(new WorldMonsterCheckpoint {actorId=9,characterId=2001,campId=2,xRaw=-123,yRaw=456,zRaw=789,hpRaw=54321});
        using(var host=new ServerHarness(path,null,null))
        {
            Check(host.login.data.homeWorld==null,"fresh profile has no checkpoint");
            Rpc.SaveWorld(new ReqSaveWorld {sessionToken="bad",checkpoint=state}); XNetRpc.Update(.1f);
            Check(host.worldCode==(int)ServerError.Unauthorized,"unauthorized checkpoint rejected");
            Rpc.SaveWorld(new ReqSaveWorld {sessionToken=host.login.sessionToken,checkpoint=state}); XNetRpc.Update(.1f);
            Check(host.worldCode==0,"generated local SaveWorld succeeds");
        }
        using(var host=new ServerHarness(path,null,null))
        {
            var actual=host.login.data.homeWorld;
            Check(actual.buildings.Count==2 && actual.buildings.Single(v=>v.buildingId==2).hpRaw==0,"schema8 second open retains destroyed building");
            Check(actual.damageRandomState==3456789012u,"unsigned damage RNG survives RPC and SQL");
            var master=new MasterEntity(); master.homeWorld=actual; actual.damageRandomState=1; Check(master.homeWorld.damageRandomState==3456789012u,"Master checkpoint copies damage RNG"); actual.damageRandomState=3456789012u;
            Check(actual.spawnRandomState==4000000001u,"unsigned random state survives RPC and SQL");
            Check(actual.elapsedRaw==state.elapsedRaw,"relogin restores exact fixed raw time");
            Check(actual.events.Single().lastMinute==1200&&actual.events.Single().completed,"event receipt restored");
            var monster=actual.monsters.Single();
            Check(monster.actorId==9&&monster.characterId==2001&&monster.campId==2&&monster.xRaw==-123&&monster.yRaw==456&&monster.zRaw==789&&monster.hpRaw==54321,"surviving monster fully restored");
            state.elapsedRaw++;
            state.spawnRandomState=123; state.damageRandomState=321;
            state.events.Add(state.events[0]);
            Rpc.SaveWorld(new ReqSaveWorld {sessionToken=host.login.sessionToken,checkpoint=state}); XNetRpc.Update(.1f);
            Check(host.worldCode==(int)ServerError.StorageFailure,"duplicate receipt fails transaction");
        }
        using(var db=new DataBaseService(path))
        {
            var restored=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data.homeWorld;
            Check(restored.damageRandomState==3456789012u&&restored.spawnRandomState==4000000001u&&restored.elapsedRaw==1234567890123&&restored.events.Count==1&&restored.monsters.Count==1,"failed transaction rolls back entire snapshot");
        }
        using(var db=SqlDatabase.Open(path))
        {
            Check(db.schemaVersion==8,"version ceiling and latest migration agree");
            db.Execute("ALTER TABLE world_clock DROP COLUMN damage_random_state");
        }
        sqlite3_open(path,out var handle);
        Check(sqlite3_exec(handle,"PRAGMA user_version=7",IntPtr.Zero,IntPtr.Zero,IntPtr.Zero)==0,"schema7 fixture");
        sqlite3_close(handle);
        using(var db=new DataBaseService(path))
        {
            var restored=db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data.homeWorld;
            Check(restored.elapsedRaw==1234567890123 && restored.buildings.Count==2 && restored.damageRandomState==0,"upgrade schema7 preserves prior world");
            restored.damageRandomState=123456789u;
            db.SaveWorld(restored);
        }
        using(var db=new DataBaseService(path))
            Check(db.Login(ServerHarness.accountId,ServerHarness.serverId,()=>throw new Exception()).data.homeWorld.damageRandomState==123456789u,"upgraded schema8 second open preserves damage RNG");
        Console.WriteLine("PASS ALL");
    }
}


