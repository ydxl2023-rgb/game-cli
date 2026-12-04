using System;
using System.Collections.Generic;
using System.IO;
using Oathx.Rpc;

/// <summary>
/// Implements local protocols and posts replies through the shared RPC entry.
/// </summary>
public sealed class LocalServer : IDisposable
{
    /// <summary>
    /// Server-owned persistence service.
    /// </summary>
    private readonly DataBaseService database;

    /// <summary>
    /// Expected client build.
    /// </summary>
    private readonly string version;

    /// <summary>
    /// Outstanding one-time host grants.
    /// </summary>
    private readonly Dictionary<string, HostGrant> grants = new Dictionary<string, HostGrant>();

    /// <summary>
    /// Latest authorized session.
    /// </summary>
    private string sessionToken;

    /// <summary>
    /// Authorized player identity.
    /// </summary>
    private int playerId;

    /// <summary>
    /// Authorized server selection.
    /// </summary>
    private int serverId;

    /// <summary>
    /// Whether this protocol implementation has closed.
    /// </summary>
    private bool disposed;

    /// <summary>
    /// Create owned storage using the configured database filename.
    /// </summary>
    /// <param name="storageRoot">Platform-provided persistent storage directory.</param>
    /// <param name="clientVersion">Trusted client build.</param>
    public LocalServer(string storageRoot, string clientVersion = "1.0")
    {
        var filename = Config.Excel.propConstById(Config.Excel.CONST_LOCAL_DATABASE_FILE).Value;
        database = new DataBaseService(Path.Combine(storageRoot, filename));
        version = clientVersion;
    }

    /// <summary>
    /// Close protocol admission, discard authorization and release owned storage.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        grants.Clear();
        sessionToken = null;
        playerId = 0;
        serverId = 0;

        database.Dispose();
    }

    /// <summary>
    /// Resolve a local endpoint and issue a short-lived discovery grant.
    /// </summary>
    /// <param name="request">Decoded host discovery request.</param>
    [RpcOfflineCallLocal]
    public void Host(ReqHost request)
    {
        RequireAvailable();
        var error = ValidateLogin(request.requestId, request.accountId, request.serverId, request.version);
        var response = new HostResponse { requestId = request.requestId, serverId = request.serverId };
        if (error == ServerError.None)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var expired = new List<string>();
            foreach (var pair in grants)
            {
                if (pair.Value.expiresAt <= now)
                    expired.Add(pair.Key);
            }

            foreach (var key in expired)
                grants.Remove(key);

            if (grants.Count >= 64)
            {
                error = ServerError.Unavailable;
            }
            else
            {
                response.host = "local://server/" + request.serverId;
                response.ticket = Guid.NewGuid().ToString("N");
                grants.Add(response.ticket, new HostGrant {
                    accountId = request.accountId.ToLowerInvariant(),
                    serverId = request.serverId,
                    expiresAt = now + 120
                });
            }
        }

        if (error != ServerError.None)
            response.message = "The account, client version or selected server is not available.";

        Rpc.Post(XRpcType.Http, nameof(Host), (int)error, response);
    }

    /// <summary>
    /// Persist login identity and authorize subsequent game requests.
    /// </summary>
    /// <param name="request">Decoded login request and discovery grant.</param>
    [RpcOfflineCallLocal]
    public void Login(ReqLogin request)
    {
        RequireAvailable();
        var error = ValidateLogin(request.requestId, request.accountId, request.serverId, request.version);
        var response = new LoginResponse { requestId = request.requestId, serverId = request.serverId };
        if (error == ServerError.None)
        {
            if (string.IsNullOrEmpty(request.ticket) || !grants.TryGetValue(request.ticket, out var grant)
                || grant.accountId != request.accountId.ToLowerInvariant() || grant.serverId != request.serverId
                || grant.expiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            {
                error = ServerError.Unauthorized;
            }
            else
            {
                try
                {
                    var account = database.Login(request.accountId, request.serverId, CreateInitialHero);
                    grants.Remove(request.ticket);
                    sessionToken = Guid.NewGuid().ToString("N");
                    playerId = account.pid;
                    serverId = request.serverId;
                    response.pid = account.pid;
                    response.tmcreate = account.tmcreate;
                    response.loginAt = account.loginAt;
                    response.sessionToken = sessionToken;
                }
                catch (Exception exception)
                {
                    error = ServerError.StorageFailure;
                    response.message = exception.Message;
                }
            }
        }

        if (error != ServerError.None && response.message == null)
            response.message = "The discovery grant or selected server is no longer valid.";

        Rpc.Post(XRpcType.Http, nameof(Login), (int)error, response);
    }

    /// <summary>
    /// Read the authorized hero and post its committed state to the client.
    /// </summary>
    /// <param name="request">Decoded identity and hero selection.</param>
    [RpcOfflineCallLocal]
    public void EnterHome(ReqEnterHome request)
    {
        RequireAvailable();
        var response = new HomeServerReply { requestId = request.requestId };
        if (string.IsNullOrWhiteSpace(request.requestId))
        {
            response.error = ServerError.InvalidRequest;
            response.message = "A request identity is required.";
        }
        else if (string.IsNullOrEmpty(sessionToken) || request.sessionToken != sessionToken
            || request.pid != playerId || request.serverId != serverId)
        {
            response.error = ServerError.Unauthorized;
            response.message = "Login is required before entering Home.";
        }
        else
        {
            try
            {
                response.data = database.EnterHome();
            }
            catch (Exception error)
            {
                response.error = ServerError.StorageFailure;
                response.message = error.Message;
            }
        }

        Rpc.Post(XRpcType.Tcp, nameof(EnterHome), response);
    }

    /// <summary>
    /// Create the first authoritative hero from server initialization constants.
    /// </summary>
    /// <returns>Detached initial progression for the login transaction.</returns>
    private static HeroData CreateInitialHero()
    {
        var identity = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_ID).Value,
            System.Globalization.CultureInfo.InvariantCulture);
        var level = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_LEVEL).Value,
            System.Globalization.CultureInfo.InvariantCulture);
        if (identity <= 0 || !Config.Excel.characterConfig.TryGetValue(identity, out var character)
            || character.Type != 1)
            throw new InvalidOperationException("Invalid initial hero configuration.");

        if (level <= 0 || !Config.Excel.attrConfig.TryGetValue(checked(character.Attr + level), out var attributes)
            || attributes.Level != level)
            throw new InvalidOperationException("Invalid initial hero level.");

        var hero = new HeroData {
            heroId = identity,
            configurationId = identity,
            level = level,
            unlocked = true
        };

        foreach (var skill in character.Skills)
            hero.skills.Add(skill, 1);

        foreach (var equipment in character.Equips)
        {
            var item = new ItemEntity(equipment);
            hero.equipment.Add(item.partType, ItemSchema.Write(item.Capture()));
        }

        var talents = Newtonsoft.Json.Linq.JToken.Parse(character.Talents);
        var slots = talents is Newtonsoft.Json.Linq.JArray
            ? talents.ToObject<int[]>()
            : new List<int>(talents.ToObject<Dictionary<int, int>>().Values).ToArray();
        foreach (var talent in slots)
            hero.talents.Add(talent, 0);

        return hero;
    }

    /// <summary>
    /// Validate a local guest request against the trusted build and server catalog.
    /// </summary>
    /// <param name="identity">Request correlation identity.</param>
    /// <param name="account">Local guest account.</param>
    /// <param name="selected">Selected server.</param>
    /// <param name="build">Client build.</param>
    /// <returns>A stable error category.</returns>
    private ServerError ValidateLogin(string identity, string account, int selected, string build)
    {
        if (string.IsNullOrWhiteSpace(identity) || !Guid.TryParseExact(account, "N", out _)
            || !string.Equals(build, version, StringComparison.Ordinal))
            return ServerError.InvalidRequest;
        if (!Config.Excel.loginServerConfig.TryGetValue(selected, out var server) || server.State == 2)
            return ServerError.Unavailable;

        return ServerError.None;
    }

    /// <summary>
    /// Reject calls after the server has closed.
    /// </summary>
    private void RequireAvailable()
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(LocalServer));
    }

    /// <summary>
    /// Short-lived host discovery authorization.
    /// </summary>
    private sealed class HostGrant
    {
        /// <summary>
        /// Canonical local account identity.
        /// </summary>
        public string accountId
        { get; set; }

        /// <summary>
        /// Authorized server selection.
        /// </summary>
        public int serverId
        { get; set; }

        /// <summary>
        /// UTC expiry timestamp.
        /// </summary>
        public long expiresAt
        { get; set; }
    }

}
