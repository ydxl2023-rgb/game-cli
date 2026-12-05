using Oathx.Rpc;
using Oathx.Sql;

partial class Program
{
    static void AuthChecks(string root, HeroEntity hero, int id)
    {
        var db = Path.Combine(root, "auth.db");
        var legacy = Path.Combine(root, "no-legacy.json");
        var maintenance = Config.Excel.loginServerConfig.Values.First(value => value.State == 2).ID;
        int pid;
        long created;
        using (var server = new ServerHarness(db, hero.Capture(), legacy, false))
        {
            Check(server.Invoke(id).error == ServerError.Unauthorized, "Home rejects unauthenticated player");
            Check(server.Login(server.LoginRequest("no-host-grant")).code == (int)ServerError.Unauthorized,
                "Login rejects missing Host ticket");
            Check(server.Host(server.HostRequest(version: "wrong")).code != 0, "Host rejects mismatched version");
            Check(server.Host(server.HostRequest(selected: maintenance)).code != 0, "Host rejects maintenance server");
            Check(server.Host(server.HostRequest(selected: int.MaxValue)).code != 0, "Host rejects unknown server");
            Check(server.Host(server.HostRequest(account: "invalid-account")).code != 0, "Host rejects invalid account format");
            var grant = server.Host(server.HostRequest());
            Check(grant.code == 0 && grant.reply.serverId == ServerHarness.serverId
                && grant.reply.host == "local://server/" + ServerHarness.serverId
                && !string.IsNullOrWhiteSpace(grant.reply.ticket), "Host returns selected endpoint and grant");
            Check(server.Login(server.LoginRequest(grant.reply.ticket, version: "wrong")).code != 0,
                "Login independently validates version");
            grant = server.Host(server.HostRequest());
            Check(server.Login(server.LoginRequest(grant.reply.ticket, selected: maintenance)).code != 0,
                "Login independently rejects maintenance server");
            grant = server.Host(server.HostRequest());
            Check(server.Login(server.LoginRequest(grant.reply.ticket, account: Guid.NewGuid().ToString("N"))).code
                == (int)ServerError.Unauthorized, "Host ticket cannot authorize another account");
            grant = server.Host(server.HostRequest());
            var login = server.Login(server.LoginRequest(grant.reply.ticket));
            Check(login.code == 0 && login.reply.pid > 0 && login.reply.tmcreate > 0
                && login.reply.loginAt >= login.reply.tmcreate && !string.IsNullOrWhiteSpace(login.reply.sessionToken),
                "Login commits identity and issues session");
            server.login = login.reply;
            pid = login.reply.pid;
            created = login.reply.tmcreate;
            Check(server.Login(server.LoginRequest(grant.reply.ticket)).code == (int)ServerError.Unauthorized,
                "Host ticket is single use");
            Check(server.Invoke(id).error == ServerError.None, "Host Login Home complete authorized chain");
            var expiring = server.Host(server.HostRequest());
            string accountBefore;
            const string accountSql = "SELECT account_id || '|' || pid || '|' || tmcreate || '|' || login_at || '|' || server_id FROM local_account";
            using (var storage = SqlDatabase.Open(db))
                accountBefore = (string)storage.Scalar(accountSql);
            server.ExpireDeliveredGrant(expiring.reply.ticket);
            Check(server.Login(server.LoginRequest(expiring.reply.ticket)).code == (int)ServerError.Unauthorized,
                "expired Host ticket is rejected through actual Login RPC");
            using (var storage = SqlDatabase.Open(db))
                Check((string)storage.Scalar(accountSql) == accountBefore, "expired ticket leaves all persisted account fields unchanged");
            Check(server.Invoke(id).error == ServerError.None, "expired ticket does not invalidate current authorized session");
            var wrong = server.Send(new ReqEnterHome {
                requestId = Guid.NewGuid().ToString("N"), characterId = id, pid = pid,
                serverId = login.reply.serverId, sessionToken = "wrong-token"
            });
            server.Pump(wrong);
            Check(wrong.Result.error == ServerError.Unauthorized, "Home rejects wrong session token");
            var wrongIdentity = server.Send(new ReqEnterHome {
                requestId = Guid.NewGuid().ToString("N"), characterId = id, pid = pid + 1,
                serverId = login.reply.serverId, sessionToken = login.reply.sessionToken
            });
            server.Pump(wrongIdentity);
            Check(wrongIdentity.Result.error == ServerError.Unauthorized, "Home binds token to player identity");
            var wrongServer = server.Send(new ReqEnterHome {
                requestId = Guid.NewGuid().ToString("N"), characterId = id, pid = pid,
                serverId = int.MaxValue, sessionToken = login.reply.sessionToken
            });
            server.Pump(wrongServer);
            Check(wrongServer.Result.error == ServerError.Unauthorized, "Home binds token to selected server");
            var oldToken = login.reply.sessionToken;
            server.Authenticate();
            Check(server.login.pid == pid && server.login.sessionToken != oldToken, "relogin rotates token and keeps pid");
            var stale = server.Send(new ReqEnterHome {
                requestId = Guid.NewGuid().ToString("N"), characterId = id, pid = pid,
                serverId = login.reply.serverId, sessionToken = oldToken
            });
            server.Pump(stale);
            Check(stale.Result.error == ServerError.Unauthorized, "Home rejects previous login token");
            var other = Guid.NewGuid().ToString("N");
            var otherGrant = server.Host(server.HostRequest(account: other));
            Check(otherGrant.code != 0 || server.Login(server.LoginRequest(otherGrant.reply.ticket, account: other)).code != 0,
                "existing profile refuses another account");
            Check(server.Authenticate().pid == pid && server.Invoke(id).error == ServerError.None,
                "failed authorization does not prevent valid retry");
        }
        using (var server = new ServerHarness(db, hero.Capture(), legacy))
        {
            Check(server.login.pid == pid && server.login.tmcreate == created, "reopen preserves pid and creation time");
            Check(server.Invoke(id).error == ServerError.None, "reopened account resumes persisted Home");
        }
        var upgradeDb = Path.Combine(root, "upgrade.db");
        ServerHeroData previous;
        using (var service = new DataBaseService(upgradeDb, hero.Capture(), legacy))
            previous = service.EnterHome(id);
        using (var storage = SqlDatabase.Open(upgradeDb))
        {
            storage.Execute("DROP TABLE local_account");
        }
        var downgrade = new System.Diagnostics.ProcessStartInfo("python");
        downgrade.ArgumentList.Add("-c");
        downgrade.ArgumentList.Add("import sqlite3,sys; c=sqlite3.connect(sys.argv[1]); c.execute('PRAGMA user_version=1'); c.close()");
        downgrade.ArgumentList.Add(upgradeDb);
        using (var process = System.Diagnostics.Process.Start(downgrade)) process.WaitForExit();
        using (var storage = SqlDatabase.Open(upgradeDb))
        {
            Check(storage.schemaVersion == 1, "hero-only fixture begins at schema one");
        }
        using (var server = new ServerHarness(upgradeDb, hero.Capture(), legacy))
        {
            var reply = server.Invoke(id);
            Check(Newtonsoft.Json.Linq.JToken.DeepEquals(
                Newtonsoft.Json.Linq.JObject.FromObject(previous.hero),
                Newtonsoft.Json.Linq.JObject.FromObject(reply.data.hero)), "login migration preserves schema one hero graph");
        }
        using (var storage = SqlDatabase.Open(db))
            Check(storage.schemaVersion == 2 && (long)storage.Scalar("SELECT count(*) FROM local_account") == 1,
                "account schema two stores exactly one profile");
    }
}
