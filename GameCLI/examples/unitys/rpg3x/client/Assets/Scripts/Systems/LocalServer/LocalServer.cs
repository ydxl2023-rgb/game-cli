using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.IO;
using System.Linq;
using Oathx.Rpc;

/// <summary>
/// Implements local protocols and posts replies through the shared RPC entry.
/// </summary>
public sealed partial class LocalServer : IDisposable
{
    /// <summary>
    /// Server-owned persistence service.
    /// </summary>
    private readonly DataBaseService database;

    /// <summary>HTTP and TCP requests share a single FIFO and SQLite connection.</summary>
    private readonly BlockingCollection<Action> requests = new BlockingCollection<Action>();

    /// <summary>Client dispatcher that owns RPC registration and response serialization.</summary>
    private readonly SynchronizationContext client = SynchronizationContext.Current;

    /// <summary>Serial executor for the local session and its data.</summary>
    private readonly Thread worker;

    /// <summary>Session authorized to mutate the local player.</summary>
    private string sessionToken;

    /// <summary>
    /// Expected client build.
    /// </summary>
    private readonly string version;

    /// <summary>
    /// Outstanding one-time host grants.
    /// </summary>
    private readonly Dictionary<string, HostGrant> grants = new Dictionary<string, HostGrant>();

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
        if (client != null)
        {
            worker = new Thread(Run) { IsBackground = true, Name = "Oathx.LocalServer" };
            worker.Start();
        }
    }

    /// <summary>
    /// Close protocol admission, discard authorization and release owned storage.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        requests.CompleteAdding();
        worker?.Join();
        requests.Dispose();
        grants.Clear();
        sessionToken = null;

        database.Dispose();
    }

    /// <summary>Resolve talent changes on the local server worker.</summary>
    /// <param name="request">Requested action and target hero.</param>
    [RpcOfflineCallLocal]
    public void ChangeTalent(ReqChangeTalent request)
    {
        Enqueue(() =>
        {
            var error = ServerError.Unauthorized;
            TalentResponse result = null;
            if (!string.IsNullOrEmpty(sessionToken) && sessionToken == request.sessionToken)
            {
                try
                {
                    result = database.ChangeTalent(request);
                    error = result != null ? ServerError.None : ServerError.InvalidRequest;
                }
                catch (Exception exception)
                {
                    ReportError(exception);
                    error = ServerError.StorageFailure;
                }
            }

            Reply(XRpcType.Tcp, nameof(ChangeTalent), (int)error, result ?? new TalentResponse());
        });
    }

    /// <summary>
    /// Resolve a local endpoint and issue a short-lived discovery grant.
    /// </summary>
    /// <param name="request">Decoded host discovery request.</param>
    [RpcOfflineCallLocal]
    public void Host(ReqHost request)
    {
        Enqueue(() => HandleHost(request));
    }

    /// <summary>Process the detached request in submission order.</summary>
    /// <param name="request">Decoded protocol data.</param>
    private void HandleHost(ReqHost request)
    {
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

        Reply(XRpcType.Http, nameof(Host), (int)error, response);
    }

    /// <summary>
    /// Persist login identity and authorize subsequent game requests.
    /// </summary>
    /// <param name="request">Decoded login request and discovery grant.</param>
    [RpcOfflineCallLocal]
    public void Login(ReqLogin request)
    {
        Enqueue(() => HandleLogin(request));
    }

    /// <summary>Process the detached request in submission order.</summary>
    /// <param name="request">Decoded protocol data.</param>
    private void HandleLogin(ReqLogin request)
    {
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
                    var account = database.Login(request.accountId, request.serverId, CreateInitialMaster);
                    grants.Remove(request.ticket);
                    response.pid = account.pid;
                    response.tmcreate = account.tmcreate;
                    response.loginAt = account.loginAt;
                    response.sessionToken = Guid.NewGuid().ToString("N");
                    response.data = account.data;
                    sessionToken = response.sessionToken;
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

        Reply(XRpcType.Http, nameof(Login), (int)error, response);
    }

    /// <summary>Commit an authorized local simulation checkpoint.</summary>
    /// <param name="request">Session and completed world state.</param>
    [RpcOfflineCallLocal]
    public void SaveWorld(ReqSaveWorld request)
    {
        Enqueue(() => HandleSaveWorld(request));
    }

    /// <summary>Process the detached request in submission order.</summary>
    /// <param name="request">Decoded protocol data.</param>
    private void HandleSaveWorld(ReqSaveWorld request)
    {
        var error = ServerError.Unauthorized;
        var response = new SaveWorldResponse();
        if (!string.IsNullOrEmpty(sessionToken) && request.sessionToken == sessionToken)
        {
            try
            {
                response = database.SaveWorld(request.checkpoint);
                error = ServerError.None;
            }
            catch (Exception exception)
            {
                ReportError(exception);
                error = ServerError.StorageFailure;
            }
        }

        Reply(XRpcType.Tcp, nameof(SaveWorld), (int)error, response);
    }

    /// <summary>Commit skill learning before notifying the client.</summary>
    /// <param name="request">Hero, skill and login session.</param>
    [RpcOfflineCallLocal]
    public void StudySkill(ReqStudySkill request)
    {
        Enqueue(() => HandleStudySkill(request));
    }

    /// <summary>Process the detached request in submission order.</summary>
    /// <param name="request">Decoded protocol data.</param>
    private void HandleStudySkill(ReqStudySkill request)
    {
        var response = new SkillResponse { heroId = request.heroId, skillId = request.skillId };
        var error = ServerError.Unauthorized;
        if (!string.IsNullOrEmpty(sessionToken) && request.sessionToken == sessionToken)
        {
            try
            {
                var result = database.StudySkill(request.heroId, request.skillId);
                error = result == null ? ServerError.InvalidRequest : ServerError.None;
                if (result != null)
                    response = result;
            }
            catch (Exception exception)
            {
                ReportError(exception);
                error = ServerError.StorageFailure;
            }
        }

        Reply(XRpcType.Tcp, nameof(StudySkill), (int)error, response);
    }

    /// <summary>Complete a scripted interaction through the original task condition.</summary>
    /// <param name="request">Current task and login session.</param>
    [RpcOfflineCallLocal]
    public void TaskFinishTalk(ReqTaskFinishTalk request)
    {
        Enqueue(() => ReplyTask(nameof(TaskFinishTalk), request.sessionToken,
            () => database.FinishTaskTalk(request.taskId, request.villageMinute)));
    }

    /// <summary>Validate and commit a configured facility interaction.</summary>
    /// <param name="request">Authenticated interaction.</param>
    [RpcOfflineCallLocal]
    public void TaskInteract(ReqTaskInteract request)
    {
        Enqueue(() => ReplyTask(nameof(TaskInteract), request.sessionToken, () => database.InteractTask(request), request.operation));
    }

    /// <summary>Serialize fuel changes together with inventory and task updates.</summary>
    /// <param name="request">Chief position and campfire command.</param>
    [RpcOfflineCallLocal]
    public void Campfire(ReqCampfire request)
    {
        Enqueue(() => ReplyTask(nameof(Campfire), request.sessionToken, () => database.Campfire(request)));
    }

    /// <summary>Process authenticated mail on the local server worker.</summary>
    /// <param name="request">Mailbox operation and session token.</param>
    [RpcOfflineCallLocal]
    public void VillageMail(ReqVillageMail request)
    {
        Enqueue(() =>
        {
            var error = ServerError.Unauthorized;
            VillageMailResponse result = null;
            if (!string.IsNullOrEmpty(sessionToken) && sessionToken == request.sessionToken)
            {
                try
                {
                    result = database.VillageMail(request);
                    error = result != null ? ServerError.None : ServerError.InvalidRequest;
                }
                catch (Exception exception)
                {
                    ReportError(exception);
                    error = ServerError.StorageFailure;
                }
            }

            Reply(XRpcType.Tcp, nameof(VillageMail), (int)error, result ?? new VillageMailResponse());
        });
    }

    /// <summary>Resolve inventory changes on the local server worker.</summary>
    [RpcOfflineCallLocal]
    public void ChangeBag(ReqChangeBag request)
    {
        Enqueue(() =>
        {
            var error = ServerError.Unauthorized;
            BagResponse result = null;
            if (!string.IsNullOrEmpty(sessionToken) && sessionToken == request.sessionToken)
            {
                try
                {
                    result = database.ChangeBag(request);
                    error = result != null ? ServerError.None : ServerError.InvalidRequest;
                }
                catch (Exception exception)
                {
                    ReportError(exception);
                    error = ServerError.StorageFailure;
                }
            }

            Reply(XRpcType.Tcp, nameof(ChangeBag), (int)error, result ?? new BagResponse());
        });
    }

    /// <summary>Receive a task reward after its condition has completed.</summary>
    /// <param name="request">Completed task and login session.</param>
    [RpcOfflineCallLocal]
    public void TaskReceive(ReqTaskReceive request)
    {
        Enqueue(() => ReplyTask(nameof(TaskReceive), request.sessionToken, () => database.ReceiveTask(request.taskId)));
    }

    /// <summary>
    /// Create detached hero defaults without constructing client entities.
    /// </summary>
    /// <param name="identity">Persistent roster identity.</param>
    /// <param name="configurationId">Character configuration identity.</param>
    /// <param name="level">Initial progression level.</param>
    /// <returns>Typed hero progression and equipment.</returns>
    internal static HeroData CreateHero(int identity, int configurationId, int level)
    {
        var character = Config.Excel.characterConfig[configurationId];

        var hero = new HeroData
        {
            heroId = identity,
            configurationId = configurationId,
            level = level
        };

        foreach (var skill in character.Skills)
            hero.skills.Add(skill, 1);

        foreach (var equipment in character.Equips)
        {
            var item = new ItemData
            {
                propId = equipment,
                guid = Guid.NewGuid().ToString("N")
            };

            hero.equipment.Add(Config.Excel.itemConfig[equipment].PartType, item);
        }

        var talents = Newtonsoft.Json.Linq.JToken.Parse(character.Talents);
        var slots = talents is Newtonsoft.Json.Linq.JArray
            ? talents.ToObject<int[]>()
            : new List<int>(talents.ToObject<Dictionary<int, int>>().Values).ToArray();
        foreach (var talent in slots)
            hero.talents.Add(talent, 0);

        TalentRules.LearnStarter(hero);

        return hero;
    }

    /// <summary>Validate login, commit the operation and queue its result.</summary>
    /// <param name="method">Registered request and reply method.</param>
    /// <param name="token">Caller session.</param>
    /// <param name="operation">Synchronous database operation.</param>
    /// <param name="kind">Identify the rejected interaction even without a database snapshot.</param>
    private void ReplyTask(string method, string token, Func<TaskResponse> operation,
        TaskOperation kind = TaskOperation.Objective)
    {
        if (string.IsNullOrEmpty(sessionToken) || token != sessionToken)
        {
            Reply(XRpcType.Tcp, method, (int)ServerError.Unauthorized, new TaskResponse { operation = kind });
        }
        else
        {
            try
            {
                var response = operation();
                var error = response == null ? ServerError.InvalidRequest : ServerError.None;
                Reply(XRpcType.Tcp, method, (int)error, response ?? new TaskResponse { operation = kind });
            }
            catch (Exception exception)
            {
                ReportError(exception);
                Reply(XRpcType.Tcp, method, (int)ServerError.StorageFailure, new TaskResponse { operation = kind });
            }
        }
    }

    /// <summary>
    /// Initialize the complete locked roster and chapter list, unlocking the configured starter.
    /// </summary>
    /// <returns>Detached initial player data for the login transaction.</returns>
    private static MasterData CreateInitialMaster()
    {
        var starter = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_ID).Value,
            System.Globalization.CultureInfo.InvariantCulture);
        var level = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_LEVEL).Value,
            System.Globalization.CultureInfo.InvariantCulture);

        var data = new MasterData
        {
            pid = 1,
            revision = 1
        };

        foreach (var character in Config.Excel.characterConfig.Values.Where(value => value.Type == 1
            && TalentRules.Appearance(value.ID) == value.ID)
            .OrderBy(value => value.ID))
        {
            var hero = CreateHero(data.heros.Count + 1, character.ID, character.ID == starter ? level : 1);
            hero.unlocked = character.ID == starter;
            data.heros.Add(hero);
            if (hero.unlocked)
                data.mainHeroId = hero.heroId;
        }

        var gifts = Config.Excel.propConstById(Config.Excel.CONST_STARTER_BAG).Value;
        var resource = int.Parse(Config.Excel.propConstById(Config.Excel.CONST_DISMANTLE_RESOURCE).Value);
        foreach (var gift in Newtonsoft.Json.JsonConvert.DeserializeObject<int[][]>(gifts))
        {
            var config = Config.Excel.itemConfig[gift[0]];
            var item = new ItemData
            {
                guid = Guid.NewGuid().ToString("N"),
                propId = config.ID,
                level = config.PartType == 0 ? config.Level : 0,
                quality = config.Quality
            };

            if (config.PartType > 0)
            {
                if (gift[1] > 0)
                {
                    item.mainAttrs = new[]
                    {
                        new ItemAttribute { attrId = (int)UnitProperty.Defense, value = gift[1] }
                    };
                }

                item.resolvePrice = new ItemResource { resourceId = resource, number = config.Quality };
            }

            if (gift.Length > 2 && gift[2] == 1)
                data.heros.First(hero => hero.heroId == data.mainHeroId).equipment[config.PartType] = item;
            else
                data.bag.items.Add(item);
        }

        if (data.mainHeroId == 0)
            throw new InvalidOperationException("The configured starter is not in the hero roster.");

        foreach (var chapter in Config.Excel.chapterConfig.Values.OrderBy(value => value.ID))
            data.chapters.Add(chapter.ID, new ChapterData { chapterId = chapter.ID });

        return data;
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

    /// <summary>Accept decoded requests on the session owner. Headless callers without a dispatcher run inline.</summary>
    /// <param name="operation">Database or session operation.</param>
    private void Enqueue(Action operation)
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(LocalServer));

        if (worker == null)
            operation();
        else
            requests.Add(operation);
    }

    /// <summary>Drain accepted work before closing the database.</summary>
    private void Run()
    {
        foreach (var operation in requests.GetConsumingEnumerable())
        {
            try
            {
                operation();
            }
            catch (Exception error)
            {
                ReportError(error);
            }
        }
    }

    /// <summary>Forward storage exceptions to the application thread.</summary>
    /// <param name="error">Original failure.</param>
    private void ReportError(Exception error)
    {
        if (client == null)
            UnityEngine.Debug.LogWarning(error.Message);
        else
            client.Post(_ => UnityEngine.Debug.LogWarning(error.Message), null);
    }

    /// <summary>Serialize replies only on the client thread while its session is live.</summary>
    /// <param name="route">Registered transport.</param>
    /// <param name="method">Client handler.</param>
    /// <param name="code">Protocol result.</param>
    /// <param name="response">Detached response payload.</param>
    private void Reply(XRpcType route, string method, int code, object response)
    {
        if (worker == null)
            Rpc.Post(route, method, code, response);
        else
            client.Post(_ =>
            {
                if (!disposed)
                    Rpc.Post(route, method, code, response);
            }, null);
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
