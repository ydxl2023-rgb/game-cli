using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Rpc;

/// <summary>
/// Outgoing server messages implemented by the existing send-only generator.
/// </summary>
[RpcInterface]
public interface IRpcInterface
{
    /// <summary>Synchronize or interact with the village campfire and wood supply.</summary>
    /// <param name="request">Current simulation sample and requested interaction.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void Campfire(ReqCampfire request);

    /// <summary>Sync, collect or approve village letters.</summary>
    /// <param name="request">Authenticated mailbox operation.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void VillageMail(ReqVillageMail request);

    /// <summary>Persist the completed local world frame.</summary>
    /// <param name="request">Authorized complete checkpoint.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void SaveWorld(ReqSaveWorld request);

    /// <summary>
    /// Resolve the selected login service before authenticating.
    /// </summary>
    /// <param name="request">Local guest and selected server.</param>
    /// <param name="complete">Remote HTTP callback; pass null for local queued replies.</param>
    [RpcClientCallServer(XRpcType.Http)]
    void Host(ReqHost request, Action<int, HostResponse> complete);

    /// <summary>
    /// Establish the player session after host discovery.
    /// </summary>
    /// <param name="request">Discovered host ticket and account.</param>
    /// <param name="complete">Remote HTTP callback; pass null for local queued replies.</param>
    [RpcClientCallServer(XRpcType.Http)]
    void Login(ReqLogin request, Action<int, LoginResponse> complete);

    /// <summary>Report completion of a scripted FinishTalk task.</summary>
    /// <param name="request">Current task and authenticated session.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void TaskFinishTalk(ReqTaskFinishTalk request);

    /// <summary>Interact with the configured task facility.</summary>
    /// <param name="request">Task, target and logical position.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void TaskInteract(ReqTaskInteract request);

    /// <summary>Receive a completed task reward and advance the configured flow.</summary>
    /// <param name="request">Completed task and authenticated session.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void TaskReceive(ReqTaskReceive request);

    /// <summary>Learn a configured skill for an unlocked hero.</summary>
    /// <param name="request">Hero, skill and authenticated session.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void StudySkill(ReqStudySkill request);

    /// <summary>Commit one inventory operation.</summary>
    [RpcClientCallServer(XRpcType.Tcp)]
    void ChangeBag(ReqChangeBag request);

    /// <summary>Spend one rank or refund the selected hero's tree.</summary>
    /// <param name="request">Requested action and target hero.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void ChangeTalent(ReqChangeTalent request);



}

/// <summary>
/// Local replies share the generated sending entry and the existing receive queue.
/// </summary>
public partial class Rpc
{
    /// <summary>
    /// Serialize a local server reply for deferred client dispatch.
    /// </summary>
    /// <param name="route">Logical protocol channel.</param>
    /// <param name="name">Registered client receiver name.</param>
    /// <param name="arguments">Serializable response arguments.</param>
    /// <returns>True after the reply enters the RPC receive queue.</returns>
    public static bool Post(XRpcType route, string name, params object[] arguments)
    {
        return XNetRpc.CallLocal(route, name, arguments);
    }
}

/// <summary>
/// Stable business response categories independent of transport exceptions.
/// </summary>
public enum ServerError
{
    /// <summary>
    /// The request completed successfully.
    /// </summary>
    None,

    /// <summary>
    /// The requested hero is not valid for this local profile.
    /// </summary>
    InvalidRequest,

    /// <summary>
    /// Persistent data could not be created or read.
    /// </summary>
    StorageFailure,

    /// <summary>
    /// The transport is closed or cannot accept the request.
    /// </summary>
    Unavailable,

    /// <summary>
    /// The supplied login session or host grant is invalid.
    /// </summary>
    Unauthorized
}

/// <summary>
/// HTTP host discovery for the configured local guest.
/// </summary>
public sealed class ReqHost
{
    /// <summary>
    /// Client correlation identity.
    /// </summary>
    public string requestId
    { get; set; }

    /// <summary>
    /// Locally persisted guest account identity.
    /// </summary>
    public string accountId
    { get; set; }

    /// <summary>
    /// Selected configured server.
    /// </summary>
    public int serverId
    { get; set; }

    /// <summary>
    /// Client build version.
    /// </summary>
    public string version
    { get; set; }
}

/// <summary>
/// HTTP login request authorized by a host discovery ticket.
/// </summary>
public sealed class ReqLogin
{
    /// <summary>
    /// Client correlation identity.
    /// </summary>
    public string requestId
    { get; set; }

    /// <summary>
    /// Locally persisted guest account identity.
    /// </summary>
    public string accountId
    { get; set; }

    /// <summary>
    /// Selected configured server.
    /// </summary>
    public int serverId
    { get; set; }

    /// <summary>
    /// Client build version.
    /// </summary>
    public string version
    { get; set; }

    /// <summary>
    /// Short-lived discovery grant.
    /// </summary>
    public string ticket
    { get; set; }
}

/// <summary>
/// Host discovery outcome with a short-lived login grant.
/// </summary>
public sealed class HostResponse
{
    /// <summary>
    /// Original client correlation identity.
    /// </summary>
    public string requestId
    { get; set; }

    /// <summary>
    /// Resolved login endpoint.
    /// </summary>
    public string host
    { get; set; }

    /// <summary>
    /// Resolved configured server.
    /// </summary>
    public int serverId
    { get; set; }

    /// <summary>
    /// Grant required by the login request.
    /// </summary>
    public string ticket
    { get; set; }

    /// <summary>
    /// Failure diagnostic for developer logs.
    /// </summary>
    public string message
    { get; set; }
}

/// <summary>
/// Committed player identity and current local login session.
/// </summary>
public sealed class LoginResponse
{
    /// <summary>
    /// Original client correlation identity.
    /// </summary>
    public string requestId
    { get; set; }

    /// <summary>
    /// Persistent player identity.
    /// </summary>
    public int pid
    { get; set; }

    /// <summary>
    /// Authorized configured server.
    /// </summary>
    public int serverId
    { get; set; }

    /// <summary>
    /// Account creation UTC timestamp.
    /// </summary>
    public long tmcreate
    { get; set; }

    /// <summary>
    /// Successful login UTC timestamp.
    /// </summary>
    public long loginAt
    { get; set; }

    /// <summary>
    /// Opaque in-memory session required for Home access.
    /// </summary>
    public string sessionToken
    { get; set; }

    /// <summary>
    /// Failure diagnostic for developer logs.
    /// </summary>
    public string message
    { get; set; }

    /// <summary>
    /// Complete authoritative player data included on successful login.
    /// </summary>
    public MasterData data
    { get; set; }

}

/// <summary>
/// Player data root matching the original master entity ownership.
/// </summary>
public sealed class MasterData
{
    /// <summary>Repaired plots with soil state or harvest minute on the village clock.</summary>
    public Dictionary<int, long> crops { get; set; }

    /// <summary>Shared inventory and installed packs.</summary>
    public BagData bag
    { get; set; } = new BagData();

    /// <summary>Pending orders in completion order.</summary>
    public List<ProductionData> production
    { get; set; } = new List<ProductionData>();

    /// <summary>Last committed Home simulation checkpoint.</summary>
    public HomeWorldCheckpoint homeWorld
    { get; set; }

    /// <summary>Facilities permanently unlocked by committed task rewards.</summary>
    public List<int> unlockedFacilities
    { get; set; } = new List<int>();

    /// <summary>Committed task progress records.</summary>
    public List<TaskData> tasks
    { get; set; } = new List<TaskData>();

    /// <summary>
    /// Persistent player identity.
    /// </summary>
    public int pid
    { get; set; }

    /// <summary>
    /// Current player VIP level.
    /// </summary>
    public int vip
    { get; set; }

    /// <summary>
    /// Persistent hero identity selected for manual control in Home.
    /// </summary>
    public int mainHeroId
    { get; set; }

    /// <summary>
    /// Complete hero roster including locked entries.
    /// </summary>
    public List<HeroData> heros
    { get; set; } = new List<HeroData>();

    /// <summary>
    /// Player resource quantities indexed by configuration identity.
    /// </summary>
    public Dictionary<int, long> resources
    { get; set; } = new Dictionary<int, long>();

    /// <summary>
    /// Chapter progress indexed by chapter configuration identity.
    /// </summary>
    public Dictionary<int, ChapterData> chapters
    { get; set; } = new Dictionary<int, ChapterData>();

    /// <summary>
    /// Committed revision.
    /// </summary>
    public long revision
    { get; set; }

    /// <summary>
    /// Whether initialization imported a legacy file.
    /// </summary>
    public bool importedLegacy
    { get; set; }

    /// <summary>
    /// Whether import recovered the backup file.
    /// </summary>
    public bool recoveredFromBackup
    { get; set; }
}

/// <summary>
/// Complete progression snapshot with typed equipment, skills and talents.
/// </summary>
public sealed class HeroData
{
    /// <summary>
    /// Supported persistence schema.
    /// </summary>
    public const int currentVersion = 1;

    /// <summary>Task that granted this individual hero, or zero for the initial roster.</summary>
    public int recruitTaskId
    { get; set; }

    /// <summary>Whether this hero still needs treatment.</summary>
    public bool injured
    { get; set; }

    /// <summary>
    /// Snapshot schema version.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int version
    { get; set; } = currentVersion;

    /// <summary>
    /// Persistent roster identity.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int heroId
    { get; set; }

    /// <summary>
    /// Character configuration identity.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int configurationId
    { get; set; }

    /// <summary>
    /// Progression level.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public int level
    { get; set; }

    /// <summary>
    /// Unspent experience at this level.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public long experience
    { get; set; }

    /// <summary>
    /// Persistent unlock state.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public bool unlocked
    { get; set; }

    /// <summary>
    /// Learned skill IDs and ranks, without runtime cooldowns.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, int> skills
    { get; set; } = new Dictionary<int, int>();

    /// <summary>
    /// Talent IDs and ranks; sparse display slots come from configuration.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, int> talents
    { get; set; } = new Dictionary<int, int>();

    /// <summary>
    /// Equipment snapshots indexed by part type.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public Dictionary<int, ItemData> equipment
    { get; set; } = new Dictionary<int, ItemData>();
}

/// <summary>
/// Supported legacy equipment modifier operations.
/// </summary>
public enum ItemAttributeOperation
{
    /// <summary>
    /// Add an absolute attribute contribution.
    /// </summary>
    Add,

    /// <summary>
    /// Add a percentage multiplier contribution.
    /// </summary>
    Multiply,

    /// <summary>
    /// Set the base attribute value.
    /// </summary>
    Set
}

/// <summary>
/// Typed item snapshot exchanged with the persistence adapter.
/// </summary>
public sealed class ItemData
{
    /// <summary>Remaining durability as a percentage of maximum.</summary>
    public int durability { get; set; } = 100;

    /// <summary>
    /// Item configuration identifier.
    /// </summary>
    public int propId
    { get; set; }

    /// <summary>
    /// Persistent item GUID.
    /// </summary>
    public string guid
    { get; set; }

    /// <summary>
    /// Positive quantity.
    /// </summary>
    public int number
    { get; set; } = 1;

    /// <summary>
    /// Enhancement level.
    /// </summary>
    public int level
    { get; set; }

    /// <summary>
    /// Rolled quality.
    /// </summary>
    public int quality
    { get; set; }

    /// <summary>
    /// Legacy apparel flag.
    /// </summary>
    public bool apparel
    { get; set; }

    /// <summary>
    /// Ordered attribute modifiers.
    /// </summary>
    public ItemAttribute[] coreAttrs
    { get; set; } = Array.Empty<ItemAttribute>();

    /// <summary>
    /// Ordered attribute modifiers.
    /// </summary>
    public ItemAttribute[] mainAttrs
    { get; set; } = Array.Empty<ItemAttribute>();

    /// <summary>
    /// Ordered attribute modifiers.
    /// </summary>
    public ItemAttribute[] viceAttrs
    { get; set; } = Array.Empty<ItemAttribute>();

    /// <summary>
    /// Ordered attribute modifiers.
    /// </summary>
    public ItemAttribute[] backAttrs
    { get; set; } = Array.Empty<ItemAttribute>();

    /// <summary>
    /// Rolled sockets.
    /// </summary>
    public ItemSocket[] slotAttrs
    { get; set; } = Array.Empty<ItemSocket>();

    /// <summary>
    /// Rolled skill grants.
    /// </summary>
    public ItemSkillAttribute[] skillAttrs
    { get; set; } = Array.Empty<ItemSkillAttribute>();

    /// <summary>
    /// Optional dismantling reward.
    /// </summary>
    public ItemResource resolvePrice
    { get; set; }

    /// <summary>
    /// Unknown save fields as opaque serialized text, never business attributes.
    /// </summary>
    public Dictionary<string, string> legacyFields
    { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
}

/// <summary>
/// Typed equipment attribute contribution.
/// </summary>
public sealed class ItemAttribute
{
    /// <summary>
    /// Legacy attribute identifier.
    /// </summary>
    public int attrId
    { get; set; }

    /// <summary>
    /// Modifier operation.
    /// </summary>
    public ItemAttributeOperation type
    { get; set; } = ItemAttributeOperation.Add;

    /// <summary>
    /// Exact rolled numerical value.
    /// </summary>
    public decimal value
    { get; set; }

    /// <summary>
    /// Optional source entry identifier.
    /// </summary>
    public int? entryId
    { get; set; }

    /// <summary>
    /// Optional legacy effect discriminator; zero is an attribute effect.
    /// </summary>
    public int? effectType
    { get; set; }
}

/// <summary>
/// Typed equipment socket.
/// </summary>
public sealed class ItemSocket
{
    /// <summary>
    /// Legacy socket category.
    /// </summary>
    public int type
    { get; set; }

    /// <summary>
    /// Inserted item identity, or zero when empty.
    /// </summary>
    public int value
    { get; set; }
}

/// <summary>
/// Typed skill grant rolled on equipment.
/// </summary>
public sealed class ItemSkillAttribute
{
    /// <summary>
    /// Legacy skill effect discriminator.
    /// </summary>
    public int effectType
    { get; set; } = 1;

    /// <summary>
    /// Source entry identifier.
    /// </summary>
    public int entryId
    { get; set; }

    /// <summary>
    /// Granted skill configuration identifier.
    /// </summary>
    public int skillId
    { get; set; }
}

/// <summary>
/// Typed dismantling reward.
/// </summary>
public sealed class ItemResource
{
    /// <summary>
    /// Resource configuration identifier.
    /// </summary>
    public int resourceId
    { get; set; }

    /// <summary>
    /// Reward quantity.
    /// </summary>
    public int number
    { get; set; }
}

/// <summary>Actions validated against the server's inventory.</summary>
public enum BagAction
{
    Wear,
    WearBest,
    Remove,
    Resolve,
    Expand
}

/// <summary>One authenticated talent operation.</summary>
public sealed class ReqChangeTalent
{
    /// <summary>Current login token.</summary>
    public string sessionToken
    { get; set; }

    /// <summary>Expected roster version.</summary>
    public long revision
    { get; set; }

    /// <summary>Persistent hero identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Configured talent to advance.</summary>
    public int talentId
    { get; set; }

    /// <summary>Allocation action validated against the saved ranks.</summary>
    public TalentAction action
    { get; set; }

    /// <summary>Explicit refund of every allocated rank.</summary>
    public bool reset
    { get; set; }
}

/// <summary>Committed hero and roster version.</summary>
public sealed class TalentResponse
{
    /// <summary>Updated roster version.</summary>
    public long revision
    { get; set; }

    /// <summary>Complete updated hero.</summary>
    public HeroData hero
    { get; set; }
}

/// <summary>Instance identities only. The server determines prices and attributes.</summary>
public sealed class ReqChangeBag
{
    /// <summary>Authenticated local session.</summary>
    public string sessionToken
    { get; set; }

    /// <summary>Inventory transaction revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Persistent hero identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Requested inventory operation.</summary>
    public BagAction action
    { get; set; }

    /// <summary>Selected item identities.</summary>
    public string[] items
    { get; set; } = Array.Empty<string>();
}

/// <summary>Unworn items and installed capacity upgrades.</summary>
public sealed class BagData
{
    /// <summary>Loose item instances.</summary>
    public List<ItemData> items
    { get; set; } = new List<ItemData>();

    /// <summary>Installed capacity upgrades.</summary>
    public List<ItemData> packs
    { get; set; } = new List<ItemData>();
}

/// <summary>Atomic inventory and hero update.</summary>
public sealed class BagResponse
{
    /// <summary>Whether Home needs to refresh the outfit.</summary>
    public bool equipmentChanged
    { get; set; }

    /// <summary>Inventory transaction revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Selected hero snapshot.</summary>
    public HeroData hero
    { get; set; }

    /// <summary>Shared inventory snapshot.</summary>
    public BagData bag
    { get; set; }

    /// <summary>Committed resource balances.</summary>
    public Dictionary<int, long> resources
    { get; set; } = new Dictionary<int, long>();
}

/// <summary>
/// Chapter progress using the original server chapter fields.
/// </summary>
public sealed class ChapterData
{
    /// <summary>Seed of the exported route that owns the checkpoint.</summary>
    public int routeSeed { get; set; }

    /// <summary>
    /// Chapter configuration identity.
    /// </summary>
    public int chapterId
    { get; set; }

    /// <summary>
    /// Current layer in this chapter.
    /// </summary>
    public int curLayer
    { get; set; } = 1;

    /// <summary>
    /// Highest reached layer.
    /// </summary>
    public int maxLayer
    { get; set; } = 1;

    /// <summary>
    /// Current level within the layer.
    /// </summary>
    public int curLevel
    { get; set; } = 1;
}

/// <summary>One permanent letter per introductory village request.</summary>
public enum VillageLetter
{
    Welcome = 1,
    Timber,
    Furnace,
    Fence
}

/// <summary>Interaction offered by a village letter, independent of its delivery stage.</summary>
public enum VillageMailType
{
    Notice,
    Business,
    Task,
    Approval,
    Salary
}

/// <summary>Mailbox lifecycle controlled by the server.</summary>
public enum MailStage
{
    Delivered,
    Pending,
    Working,
    Receipt
}

/// <summary>One explicit action per request.</summary>
public enum MailAction
{
    Sync,
    Collect,
    Approve,
    PostLetter,
    HandOver,
    PostOrder,
    TakeOrder,
    PayOrder,
    LeaveVillage,
    ShopPayment,
    RequestSalary,
    PaySalary,

    /// <summary>Transfer outstanding timber receipts to the chief at the mill.</summary>
    CollectMillGold
}

/// <summary>Committed checkpoints for a single visiting buyer.</summary>
public enum CustomerStage
{
    Away,
    Arriving,
    Waiting,
    Stocked,
    Carrying,
    Paid,
    Declined
}

/// <summary>Persistent receipt and destination for the current sale.</summary>
public sealed class VillageOrder
{
    /// <summary>Visit identity used to reject late actions.</summary>
    public int serial { get; set; }

    /// <summary>Last confirmed milestone.</summary>
    public CustomerStage stage { get; set; }

    /// <summary>Letter associated with this visit.</summary>
    public VillageLetter letter { get; set; }

    /// <summary>Units reserved in the yard.</summary>
    public int units { get; set; }

    /// <summary>Payment destination chosen at pickup.</summary>
    public bool counter { get; set; }

    /// <summary>Unclaimed timber receipts, retained between customer visits.</summary>
    public long millGold { get; set; }

    /// <summary>Next visit in village minutes.</summary>
    public long nextVisit { get; set; }
}

/// <summary>Authenticated village correspondence.</summary>
public sealed class ReqVillageMail
{
    /// <summary>Current visit for customer operations.</summary>
    public int serial { get; set; }

    /// <summary>Current login authorization.</summary>
    public string sessionToken
    { get; set; }

    /// <summary>Village calendar minute used for the delivery stamp.</summary>
    public long villageMinute
    { get; set; }

    /// <summary>Operation requested by the village chief.</summary>
    public MailAction action
    { get; set; }

    /// <summary>Unique introductory letter identity.</summary>
    public VillageLetter id
    { get; set; }

    /// <summary>One-based decision or zero before approval.</summary>
    public int option
    { get; set; }

    /// <summary>Exact signed timber change shown to the player.</summary>
    public long quantity
    { get; set; }
}

/// <summary>Committed request and settlement record.</summary>
public sealed class VillageMailData
{
    /// <summary>Recruit name for a personal wage request.</summary>
    public string sender { get; set; }

    /// <summary>Negative mail identities belong to individual recruits.</summary>
    public static VillageLetter SalaryLetter(int heroId) => (VillageLetter)(-heroId);
    /// <summary>Letter category assigned by the sender.</summary>
    public VillageMailType type
    { get; set; }

    /// <summary>Active collection objective for an available task offer.</summary>
    public int taskId
    { get; set; }

    /// <summary>Unique introductory letter identity.</summary>
    public VillageLetter id
    { get; set; }

    /// <summary>Last committed workflow stage.</summary>
    public MailStage stage
    { get; set; }

    /// <summary>Village minute at delivery.</summary>
    public long sent
    { get; set; }

    /// <summary>Scheduled real completion time in Unix seconds.</summary>
    public long due
    { get; set; }

    /// <summary>One-based decision or zero before approval.</summary>
    public int option
    { get; set; }

    /// <summary>Committed timber change.</summary>
    public long wood
    { get; set; }

    /// <summary>Committed coin change.</summary>
    public long gold
    { get; set; }
}

/// <summary>Mailbox and resource snapshot from a single transaction.</summary>
public sealed class VillageMailResponse
{
    /// <summary>Committed sales and expenses for the current calendar day.</summary>
    public TownAccounts accounts { get; set; }

    /// <summary>Coins actually transferred from the mill in this transaction.</summary>
    public long collectedMillGold { get; set; }

    /// <summary>Letters taken from the physical mailbox by this request.</summary>
    public long collectedCount { get; set; }

    /// <summary>Personal balances by recruit, independent of village currency.</summary>
    public Dictionary<int, long> wallets { get; set; } = new Dictionary<int, long>();

    /// <summary>Earliest salary collection day for each working hero.</summary>
    public Dictionary<int, long> payDays { get; set; } = new Dictionary<int, long>();

    /// <summary>Game minute when each shop can serve its next customer.</summary>
    public List<TaskResource> openings { get; set; } = new List<TaskResource>();

    /// <summary>Shop whose visitor has finished checkout, including a rejected payment.</summary>
    public int checkoutShop { get; set; }

    /// <summary>Shop that accepted the current payment.</summary>
    public int paidShop { get; set; }

    /// <summary>Shop floor visible at the time of this transaction.</summary>
    public VillageOrder order { get; set; }

    /// <summary>Task snapshot after a customer posts a request or makes a payment.</summary>
    public TaskResponse payment { get; set; }

    /// <summary>Correspondence in delivery order.</summary>
    public List<VillageMailData> letters
    { get; set; } = new List<VillageMailData>();

    /// <summary>Absolute resource balances.</summary>
    public List<TaskResource> balances
    { get; set; } = new List<TaskResource>();

    /// <summary>Reason for a rejected decision.</summary>
    public string error
    { get; set; }
}

/// <summary>Persistent timber consumption and uncollected drops.</summary>
public sealed class TreeStock
{
    public int id { get; set; }
    public int cuts { get; set; }
    public int worker { get; set; }
    public bool picked { get; set; }
}

/// <summary>Village fuel operations. Only the server decides the actual quantities.</summary>
public enum CampfireAction
{
    Sync,
    Pickup,
    Ignite,
    AddFuel,
    Destroyed,
    ChopWood,
    PickSeed
}

/// <summary>Campfire command sampled on a completed battle step.</summary>
public sealed class ReqCampfire
{
    /// <summary>Authenticated player session.</summary>
    public string sessionToken { get; set; }

    /// <summary>Operation to commit.</summary>
    public CampfireAction action { get; set; }

    /// <summary>Last observed server version.</summary>
    public long version { get; set; }

    /// <summary>Absolute village clock minute.</summary>
    public long minute { get; set; }

    /// <summary>Hero who completed the companion swing cycle, or zero for a solo log.</summary>
    public int helperId { get; set; }
    public int helperSlot { get; set; } = -1;

    /// <summary>Candidate point in the lumber clearing.</summary>
    public int slot { get; set; }

    /// <summary>Chief ground position on the completed simulation frame.</summary>
    public float x { get; set; }

    /// <summary>Chief ground depth on the completed simulation frame.</summary>
    public float z { get; set; }
}

/// <summary>Server-owned fuel in sixtieths of a unit and uncollected board slots.</summary>
public sealed class CampfireData
{
    public List<TreeStock> trees { get; set; }
    public int helperSlot { get; set; } = -1;

    /// <summary>Revision for idempotent interactions.</summary>
    public long version { get; set; }

    /// <summary>Clock origin of this snapshot.</summary>
    public long minute { get; set; }

    /// <summary>Remaining fuel multiplied by sixty.</summary>
    public int fuel { get; set; }

    /// <summary>Whether the hearth is burning.</summary>
    public bool lit { get; set; }

    /// <summary>Remaining pickup locations, one bit per point.</summary>
    public int boards { get; set; }

    /// <summary>Operation actually committed.</summary>
    public CampfireAction action { get; set; }

    /// <summary>Resolved pickup location.</summary>
    public int slot { get; set; }

    /// <summary>Rejection message for a stale or invalid operation.</summary>
    public string error { get; set; }
}

/// <summary>Task progress persisted independently from its presentation.</summary>
public sealed class TaskData
{
    /// <summary>Only the missing part is due for a previously rewarded expedition.</summary>
    public bool cargoOnly { get; set; }

    /// <summary>Uncollected construction cargo persisted at the end of an encounter.</summary>
    public string cargoVisit { get; set; }

    /// <summary>Route seed in which the pending drop was placed.</summary>
    public int cargoSeed { get; set; }

    /// <summary>Drop position along the level X axis in fixed point.</summary>
    public long cargoXRaw { get; set; }

    /// <summary>Drop position along the level Z axis in fixed point.</summary>
    public long cargoZRaw { get; set; }

    /// <summary>Configuration identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Committed condition progress.</summary>
    public long progress
    { get; set; }

    /// <summary>Whether the reward transaction completed.</summary>
    public bool claimed
    { get; set; }

    /// <summary>Already collected slots in the current gathering patch.</summary>
    public int[] harvestedSlots { get; set; }

    /// <summary>Previously displaced by another objective, including across login.</summary>
    public bool interrupted { get; set; }

    /// <summary>Failed this run without earning a receipt.</summary>
    public bool failed { get; set; }

    /// <summary>Server-sampled availability. Progress survives the shift change.</summary>
    public bool waitingForNpc
    { get; set; }
}

/// <summary>Scripted interaction completion request.</summary>
public sealed class ReqTaskFinishTalk
{
    /// <summary>Completed world minute for a time gated objective.</summary>
    public long villageMinute
    { get; set; }

    /// <summary>Current task identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Session issued by login.</summary>
    public string sessionToken
    { get; set; }
}

/// <summary>Pending task reward request.</summary>
public sealed class ReqTaskReceive
{
    /// <summary>Completed task identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Session issued by login.</summary>
    public string sessionToken
    { get; set; }
}

/// <summary>Committed task progress and resource balances without replacing hero entities.</summary>
public sealed class TaskResponse
{
    /// <summary>The prior version already paid for this mission's regular rewards.</summary>
    public bool cargoOnly { get; set; }

    /// <summary>Committed sales and expenses for the current calendar day.</summary>
    public TownAccounts accounts { get; set; }

    /// <summary>Committed monster drops grouped by inventory ID for this room.</summary>
    public Dictionary<int, int> levelLoot { get; set; }

    /// <summary>Equipment deposited by this room clear, in roll order.</summary>
    public List<int> levelDrops { get; set; }

    /// <summary>Gold credited for equipment that did not fit.</summary>
    public int levelOverflow { get; set; }

    /// <summary>Committed chapter checkpoint for a room clear.</summary>
    public ChapterData chapter { get; set; }

    /// <summary>Complete recipes paid for by this interaction.</summary>
    public long deliveredPortions { get; set; }

    /// <summary>Committed counter product or ingredient.</summary>
    public int productId { get; set; }

    public BagData bag { get; set; }

    /// <summary>Repaired plots with soil state or harvest minute on the village clock.</summary>
    public Dictionary<int, long> crops { get; set; }

    /// <summary>Damaged world building for a paid reconstruction.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Committed wood supply and fuel snapshot for campfire operations.</summary>
    public CampfireData campfire
    { get; set; }


    /// <summary>Interaction requested by the player.</summary>
    public TaskOperation operation
    { get; set; }

    /// <summary>Facility processing the order.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Recipe task identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Pending orders in completion order.</summary>
    public List<ProductionData> production
    { get; set; } = new List<ProductionData>();

    /// <summary>Hero recruited or treated by this interaction.</summary>
    public HeroData hero
    { get; set; }

    /// <summary>Player revision after the transaction.</summary>
    public long revision
    { get; set; }

    /// <summary>Facilities permanently unlocked by committed task rewards.</summary>
    public List<int> unlockedFacilities
    { get; set; } = new List<int>();

    /// <summary>Committed task progress records.</summary>
    public List<TaskData> tasks
    { get; set; } = new List<TaskData>();

    /// <summary>Authoritative balances after any task rewards.</summary>
    public Dictionary<int, long> resources
    { get; set; } = new Dictionary<int, long>();
}

/// <summary>Authenticated skill learning request.</summary>
public sealed class ReqStudySkill
{
    /// <summary>Persistent roster identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Skill configuration identity.</summary>
    public int skillId
    { get; set; }

    /// <summary>Session issued by login.</summary>
    public string sessionToken
    { get; set; }
}

/// <summary>Committed skill rank without replacing the hero entity.</summary>
public sealed class SkillResponse
{
    /// <summary>Persistent roster identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Learned skill configuration identity.</summary>
    public int skillId
    { get; set; }

    /// <summary>Authoritative learned rank.</summary>
    public int level
    { get; set; }

    /// <summary>Player revision after the transaction.</summary>
    public long revision
    { get; set; }
}

/// <summary>Request to persist a completed local world frame.</summary>
public sealed class ReqSaveWorld
{
    /// <summary>Authenticated session allowed to save local world state.</summary>
    public string sessionToken
    { get; set; }

    /// <summary>Complete world state captured after a logical frame.</summary>
    public HomeWorldCheckpoint checkpoint
    { get; set; }

}

/// <summary>Acknowledgment identifying the committed world.</summary>
public sealed class SaveWorldResponse
{
    /// <summary>Committed sales and expenses for the current calendar day.</summary>
    public TownAccounts accounts { get; set; }

    /// <summary>The kitchen can send mail before the director offers the task.</summary>
    public bool kitchenRequest { get; set; }

    /// <summary>Synchronize the buyer even when the active task stays unchanged.</summary>
    public bool customerStarted { get; set; }

    /// <summary>Settlement for one confirmed spirit healer transaction.</summary>
    public RevivalResult revival { get; set; }

    /// <summary>Durability of worn items affected by revival, indexed by item GUID.</summary>
    public Dictionary<string, int> durability { get; set; } = new Dictionary<string, int>();

    /// <summary>Product actually issued to each visitor.</summary>
    public Dictionary<int, int> servings { get; set; } = new Dictionary<int, int>();

    /// <summary>Final stock by output after every visitor has been served.</summary>
    public List<TaskResource> stock { get; set; } = new List<TaskResource>();

    /// <summary>Food remaining after settling new arrivals.</summary>
    public TaskResource food { get; set; }

    /// <summary>Village balance after the confirmed meal payments.</summary>
    public TaskResource mealIncome { get; set; }

    /// <summary>Only heroes who received a serving from available stock.</summary>
    public List<int> diners { get; set; }

    /// <summary>Purchases committed together with the recovery checkpoint.</summary>
    public ClinicSale clinic { get; set; }

    /// <summary>Complete task state when the director changed the schedule.</summary>
    public List<TaskData> scheduledTasks { get; set; }

    /// <summary>Newly settled kills, omitted on ordinary and repeated saves.</summary>
    public KillRewards rewards { get; set; }

    /// <summary>Committed currency total when a worker made a delivery.</summary>
    public TaskResource balance
    { get; set; }

    /// <summary>Committed state returned only after the database transaction succeeds.</summary>
    public HomeWorldCheckpoint checkpoint
    { get; set; }

    /// <summary>World configuration identity.</summary>
    public int worldId
    { get; set; }

}

/// <summary>Fixed-point satiety in sixtieths and one active meal bonus.</summary>
public sealed class HeroNutrition
{
    /// <summary>Maximum in sixtieths. Saves without this field used a fixed hundred points.</summary>
    public int capacity = 6000;

    /// <summary>Fractional cost carried across minute boundaries and reloads.</summary>
    public int remainder;

    /// <summary>Remaining satiety in sixtieths of a point.</summary>
    public int units;

    /// <summary>Hysteresis between hunger onset and recovery.</summary>
    public bool starving;

    /// <summary>Fruit put aside for reviving fallen companions instead of eating it.</summary>
    public long fruitSaved;

    /// <summary>Sequence of paid portions opened by this hero.</summary>
    public long portions;

    /// <summary>Recipe of the last opened portion.</summary>
    public int portionId;

    /// <summary>Remaining fixed ticks before the meal takes effect.</summary>
    public int eatingTicks;

    /// <summary>Absolute village minute when another medicine can be used.</summary>
    public long nextMedicine;

    /// <summary>Last processed world minute.</summary>
    public long minute;

    /// <summary>Most recently eaten food.</summary>
    public int dish;

    /// <summary>Absolute end minute of the meal bonus.</summary>
    public long expires;

    /// <summary>Preserve the occupied fraction on promotion and on the first load of legacy saves.</summary>
    /// <param name="points">New maximum in whole points.</param>
    /// <returns>Whether the saved limit changed.</returns>
    public bool AdjustCapacity(int points)
    {
        int limit = points * 60;
        if (capacity == limit)
            return false;

        units = (int)(((long)units * limit + capacity / 2) / capacity);
        capacity = limit;

        return true;
    }

    /// <summary>Spend the configured percentage per hour without rounding away partial minutes.</summary>
    /// <param name="minutes">Elapsed village minutes.</param>
    /// <param name="rate">Hourly percentage including combat cost.</param>
    public void Consume(long minutes, int rate)
    {
        long cost = minutes * rate * (capacity / 60) + remainder;
        units = (int)Math.Max(0L, units - cost / 100);
        remainder = units == 0 ? 0 : (int)(cost % 100);
    }

    /// <summary>Restore the configured minimum on recruitment or revival.</summary>
    /// <param name="percent">Minimum percentage of the current capacity.</param>
    public void Restore(int percent)
    {
        units = Math.Max(units, (capacity * percent + 99) / 100);
        starving = false;
    }

    /// <summary>Read a percentage for presentation only.</summary>
    /// <returns>Whole percentage remaining.</returns>
    public int Percent()
    {
        return (int)(units * 100L / capacity);
    }

    /// <summary>Compare before rounding for the exclusive meal threshold.</summary>
    /// <param name="percent">Configured threshold.</param>
    /// <returns>Whether the current amount is strictly below it.</returns>
    public bool Below(int percent)
    {
        return units * 100L < (long)capacity * percent;
    }

    /// <summary>Include the threshold when starting hunger.</summary>
    /// <param name="percent">Configured threshold.</param>
    /// <returns>Whether the current amount has reached the low threshold.</returns>
    public bool AtMost(int percent)
    {
        return units * 100L <= (long)capacity * percent;
    }

    /// <summary>Record the latest dish and cap the resulting satiety.</summary>
    /// <param name="food">Meal or ingredient category.</param>
    public void Eat(TownProduct food)
    {
        units = Math.Min(capacity, units + food.satiety * 60);
        dish = food.id;
        expires = minute + food.hours * 60;
    }

    /// <summary>Detach the meal record for the next save.</summary>
    /// <returns>Independent value copy.</returns>
    public HeroNutrition Copy()
    {
        return (HeroNutrition)MemberwiseClone();
    }
}

/// <summary>Committed hospital sales.</summary>
public sealed class ClinicSale
{
    /// <summary>Actual payment after emergency assistance, indexed by roster identity.</summary>
    public Dictionary<int, long> fees { get; set; } = new Dictionary<int, long>();

    /// <summary>Product actually issued to each visitor.</summary>
    public Dictionary<int, int> servings { get; set; } = new Dictionary<int, int>();

    /// <summary>Final stock by output after every visitor has been served.</summary>
    public List<TaskResource> stock { get; set; } = new List<TaskResource>();

    /// <summary>Stable hero identities in service order.</summary>
    public List<int> patients { get; set; } = new List<int>();

    /// <summary>Remaining doses after the sale.</summary>
    public TaskResource medicine { get; set; }

    /// <summary>Town balance including the fees.</summary>
    public TaskResource income { get; set; }
}

/// <summary>Committed post-revival treatment in the village.</summary>
public sealed class HeroRecovery
{
    /// <summary>Zero means travelling, one waits at the counter, higher ticks have already paid.</summary>
    public const int waiting = 1;

    /// <summary>Persistent recruit identity.</summary>
    public int heroId { get; set; }

    /// <summary>Whether treatment requires a visit to the hospital.</summary>
    public bool surgery { get; set; }

    /// <summary>Completed procedure ticks.</summary>
    public int ticks { get; set; }

    /// <summary>Position on the X axis.</summary>
    public long xRaw { get; set; }

    /// <summary>Position on the Z axis.</summary>
    public long zRaw { get; set; }

    /// <summary>Current health in fixed-point units.</summary>
    public long hpRaw { get; set; }
}

/// <summary>Atomic snapshot of world time, event progress and surviving monsters.</summary>
public sealed class HomeWorldCheckpoint
{
    /// <summary>Unresolved casualties and recent completed revivals.</summary>
    public List<HeroDeath> deaths { get; set; } = new List<HeroDeath>();

    /// <summary>Explicit choice made in the spirit healer window.</summary>
    public HeroDeath revive { get; set; }

    /// <summary>Passive measurements, never consumed by the task scheduler.</summary>
    public PlayerStatistics statistics { get; set; }

    /// <summary>Next ripe village minute for each planted bush.</summary>
    public long[] harvestMinutes { get; set; } = Array.Empty<long>();

    /// <summary>Cumulative worker harvests keyed by stable tree identity.</summary>
    public Dictionary<int, int> workerCuts { get; set; }

    /// <summary>Task whose wave has already entered this world.</summary>
    public int defenseTaskId { get; set; }

    /// <summary>Nutrition by persistent hero identity.</summary>
    public Dictionary<int, HeroNutrition> nutrition { get; set; } = new Dictionary<int, HeroNutrition>();

    /// <summary>Earliest minute for the next night wave.</summary>
    public long nextSiegeMinute { get; set; }

    /// <summary>Persistent identities of fallen Home party members, excluding expedition casualties.</summary>
    public List<int> fallenHeroes { get; set; } = new List<int>();

    /// <summary>Unfinished treatment for revived party members.</summary>
    public List<HeroRecovery> recoveries { get; set; } = new List<HeroRecovery>();

    /// <summary>Last meal arrival per recruited hero, in absolute village minutes.</summary>
    public Dictionary<int, long> meals { get; set; } = new Dictionary<int, long>();

    /// <summary>Monotonic count of defeated Home invaders.</summary>
    public long killCount { get; set; }

    /// <summary>Individual ground stacks whose pickup flights have completed.</summary>
    public List<long> collectedLoot;

    /// <summary>Server-owned drops still waiting for collection.</summary>
    public List<HomeLoot> groundLoot = new List<HomeLoot>();

    /// <summary>Unacknowledged tail ending at killCount, in simulation order.</summary>
    public List<HomeKill> kills { get; set; } = new List<HomeKill>();

    /// <summary>Deterministic damage random stream retained across login.</summary>
    public uint damageRandomState
    { get; set; }

    /// <summary>Spawn random sequence state; zero denotes a checkpoint predating random spawning.</summary>
    public uint spawnRandomState
    { get; set; }

    /// <summary>World configuration identity.</summary>
    public int worldId
    { get; set; }

    /// <summary>Exact fixed-point elapsed simulation seconds.</summary>
    public long elapsedRaw
    { get; set; }

    /// <summary>Fixed-point seconds worked by the lumberjack.</summary>
    public long lumberWorkRaw
    { get; set; }

    /// <summary>Consumed event occurrences retained across world reloads.</summary>
    public List<WorldEventCheckpoint> events
    { get; set; } = new List<WorldEventCheckpoint>();

    /// <summary>Building health including destroyed buildings.</summary>
    public List<WorldBuildingCheckpoint> buildings
    { get; set; } = new List<WorldBuildingCheckpoint>();

    /// <summary>Surviving spawned actors restored with the clock.</summary>
    public List<WorldMonsterCheckpoint> monsters
    { get; set; } = new List<WorldMonsterCheckpoint>();

}

/// <summary>Persisted receipt preventing duplicate timeline occurrences.</summary>
public sealed class WorldEventCheckpoint
{
    /// <summary>Timeline event configuration identity.</summary>
    public int eventId
    { get; set; }

    /// <summary>Absolute game minute of the latest consumed occurrence.</summary>
    public long lastMinute
    { get; set; }

    /// <summary>Whether the one-time event has been consumed.</summary>
    public bool completed
    { get; set; }

}

/// <summary>Minimal persistent state for a surviving spawned actor.</summary>
public sealed class WorldMonsterCheckpoint
{
    /// <summary>Assigned siege objective retained independently of short-lived threat.</summary>
    public int targetBuildingId { get; set; }

    public bool nightRaider { get; set; }

    /// <summary>Whether this actor belongs to the active defense wave.</summary>
    public bool defenseMember { get; set; }

    /// <summary>Whether village entry was completed before combat.</summary>
    public bool hasEnteredVillage
    { get; set; }

    /// <summary>Stable identity of the spawned logical actor.</summary>
    public int actorId
    { get; set; }

    /// <summary>Character configuration used to rebuild the actor.</summary>
    public int characterId
    { get; set; }

    /// <summary>Team identity restored for friend and enemy membership.</summary>
    public int campId
    { get; set; }

    /// <summary>Fixed-point world X coordinate.</summary>
    public long xRaw
    { get; set; }

    /// <summary>Fixed-point world Y coordinate.</summary>
    public long yRaw
    { get; set; }

    /// <summary>Fixed-point world Z coordinate.</summary>
    public long zRaw
    { get; set; }

    /// <summary>Fixed-point remaining health.</summary>
    public long hpRaw
    { get; set; }

}

/// <summary>Persistent health of an authored Home building.</summary>
public sealed class WorldBuildingCheckpoint
{
    /// <summary>Resume prepaid construction after reloading a destroyed building.</summary>
    public bool repairing
    { get; set; }

    /// <summary>Stable authored building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Remaining fixed-point health; zero preserves destruction.</summary>
    public long hpRaw
    { get; set; }
}

/// <summary>Separate one-time objectives from recurrent facility operations.</summary>
public enum TaskOperation
{
    /// <summary>Complete the active task.</summary>
    Objective,

    /// <summary>Buy an unlocked recipe output.</summary>
    Purchase,

    /// <summary>Queue a recipe at its facility.</summary>
    Produce,

    /// <summary>Deliver completed orders.</summary>
    Collect,

    /// <summary>Rebuild a destroyed structure.</summary>
    Repair,

    /// <summary>Plant an empty bed.</summary>
    Sow,

    /// <summary>Collect a ripe crop.</summary>
    Harvest,

    /// <summary>Fill the chief's single bucket at the well.</summary>
    DrawWater,

    /// <summary>Water a dry plot or restore a ruined one with timber and water.</summary>
    WaterPlot,

    /// <summary>Buy a single ingredient at the counter.</summary>
    BuyIngredient,

    /// <summary>Commit the complete recipe at the visited facility.</summary>
    MakeProduct,

    /// <summary>Purchase a prepared meal or medicine for the party bag.</summary>
    BuyProduct = 12,

    /// <summary>Gather a remaining plant without claiming the quest again.</summary>
    GatherHerb = 13,

    /// <summary>Record a cleared room without changing story progression.</summary>
    LevelClear = 14,

    /// <summary>Pick one herb without advancing the expedition checkpoint.</summary>
    LevelGather = 15,

    /// <summary>Hire a station companion outside the story queue.</summary>
    HireHero = 16,

    /// <summary>Save a cleared construction encounter before its part has been picked up.</summary>
    LevelCargo = 17
}

/// <summary>Pending production order.</summary>
public sealed class ProductionData
{
    /// <summary>Facility processing the order.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Recipe task identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Completion time in Unix milliseconds.</summary>
    public long finishAt
    { get; set; }
}

/// <summary>Authenticated facility task interaction.</summary>
public sealed class ReqTaskInteract
{
    /// <summary>Mission material collected during this sortie, or zero.</summary>
    public int collectedMaterialId { get; set; }

    /// <summary>Identity shared by all rooms of one expedition.</summary>

    public string expeditionId { get; set; }

    /// <summary>Room and route identity for the expedition checkpoint.</summary>
    public int levelNumber { get; set; }

    public int routeSeed { get; set; }

    /// <summary>One-based crop bed selected in Home.</summary>
    public int plotId { get; set; }

    /// <summary>Logical minute of the farm interaction.</summary>
    public long villageMinute { get; set; }

    /// <summary>Damaged world building for a paid reconstruction.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Recruited hero identities selected for the expedition.</summary>
    public int[] heroIds
    { get; set; }

    /// <summary>Number of expedition enemies defeated.</summary>
    public int defeatedCount
    { get; set; }

    /// <summary>Interaction requested by the player.</summary>
    public TaskOperation operation
    { get; set; }

    /// <summary>Expected player revision before a repeat purchase or order.</summary>
    public long revision
    { get; set; }

    /// <summary>Consumed item configuration, or zero for a learned skill.</summary>
    public int itemId { get; set; }

    /// <summary>Skill that completed the environmental interaction; zero for repairs.</summary>
    public int skillId
    { get; set; }

    /// <summary>Completed fixed-time channel duration.</summary>
    public long durationRaw
    { get; set; }


    /// <summary>Current task identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Target facility identity.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Logical fixed point X position.</summary>
    public long xRaw
    { get; set; }

    /// <summary>Logical fixed point Z position.</summary>
    public long zRaw
    { get; set; }

    /// <summary>Authenticated session.</summary>
    public string sessionToken
    { get; set; }
}

/// <summary>One enemy death and the living Home party at that simulation step.</summary>
public sealed class HomeKill
{
    /// <summary>Death position captured before the navigation agent is released.</summary>
    public long xRaw;
    public long zRaw;

    /// <summary>Monster configuration, never an item or award amount.</summary>
    public int characterId { get; set; }

    /// <summary>Persistent hero identities, including the village chief.</summary>
    public int[] heroIds { get; set; }
}

/// <summary>Absolute progression and actual gain after applying level caps.</summary>
public sealed class HeroProgress
{
    /// <summary>Roster identity.</summary>
    public int heroId { get; set; }

    /// <summary>Resulting level.</summary>
    public int level { get; set; }

    /// <summary>Remaining experience.</summary>
    public long experience { get; set; }

    /// <summary>Experience credited this settlement.</summary>
    public long gained { get; set; }
}

/// <summary>One rolled stack. Only the server creates and settles these records.</summary>
public sealed class HomeLoot
{
    /// <summary>Stable kill and roll identity, including duplicate items in the same kill.</summary>
    public long pickupId;
    public long kill;
    public long xRaw;
    public long zRaw;
    public int itemId;
    public int count;
    public int power;
    public int overflowGold;
}

/// <summary>Authoritative changes from the same transaction as the Home checkpoint.</summary>
public sealed class KillRewards
{
    /// <summary>Player revision after settlement.</summary>
    public long revision { get; set; }

    /// <summary>Gold balance including overflow compensation.</summary>
    public TaskResource balance { get; set; }

    /// <summary>Gold received.</summary>
    public int gold { get; set; }

    /// <summary>Gold granted instead of excess gear.</summary>
    public int overflow { get; set; }

    /// <summary>Only included if items were added.</summary>
    public BagData bag { get; set; }

    /// <summary>Granted quantities by inventory identity, excluding overflow.</summary>
    public Dictionary<int, int> items { get; set; } = new Dictionary<int, int>();

    /// <summary>Absolute resource totals after the transaction.</summary>
    public List<TaskResource> lootBalances { get; set; } = new List<TaskResource>();

    /// <summary>Progress for heroes who earned experience.</summary>
    public List<HeroProgress> heroes { get; set; } = new List<HeroProgress>();
}

/// <summary>Bounded encounter history and foreground task measurements for a single save.</summary>
public sealed class PlayerStatistics
{
    public long playedMs;
    public long hungerDamage;
    public long lastHungerMs;
    public long deaths;
    public long buildingsLost;
    public long encounters;
    public long wipes;
    public long battleMs;
    public long kills;
    public long damage;
    public long taken;
    public long healing;
    public int foreground;
    public EncounterStatistics active;
    public List<EncounterStatistics> recent = new();
    public Dictionary<int, TaskStatistics> tasks = new();
    public Dictionary<int, ResourceStatistics> resources = new();
    public Dictionary<int, long> casts = new();

    public PlayerStatistics Copy()
    {
        var copy = (PlayerStatistics)MemberwiseClone();
        copy.active = active?.Copy();
        copy.recent = new List<EncounterStatistics>(recent.Count);
        foreach (var encounter in recent)
            copy.recent.Add(encounter.Copy());

        copy.tasks = new Dictionary<int, TaskStatistics>();
        foreach (var pair in tasks)
            copy.tasks.Add(pair.Key, pair.Value.Copy());

        copy.resources = new Dictionary<int, ResourceStatistics>();
        foreach (var pair in resources)
            copy.resources.Add(pair.Key, pair.Value.Copy());

        copy.casts = new Dictionary<int, long>(casts);

        return copy;
    }
}

/// <summary>One encounter from first contact to disengagement.</summary>
public sealed class EncounterStatistics
{
    public long startMs;
    public long lastHitMs;
    public long damage;
    public long taken;
    public long healing;
    public int hitsTaken;
    public int allyHits;
    public int kills;
    public int deaths;
    public int taunts;
    public bool wipe;

    public EncounterStatistics Copy() => (EncounterStatistics)MemberwiseClone();
}

/// <summary>Foreground time excludes time spent on other objectives and offline time.</summary>
public sealed class TaskStatistics
{
    public int runs;
    public int completed;
    public int failed;
    public int interruptions;
    public int clicks;
    public int runClicks;
    public long firstClickMs = -1;
    public long totalMs;
    public long runMs;
    public long travelMs;
    public long battleMs;
    public long progress;
    public string state;

    public TaskStatistics Copy() => (TaskStatistics)MemberwiseClone();
}

/// <summary>Changes between committed inventory observations.</summary>
public sealed class ResourceStatistics
{
    public long balance;
    public long received;
    public long spent;

    public ResourceStatistics Copy() => (ResourceStatistics)MemberwiseClone();
}

/// <summary>Immutable facts captured on the lethal simulation step.</summary>
public sealed class HeroDeath
{
    public int heroId;
    public long stamp;
    public string cause;
    public int killer;
    public int skill;
    public int damage;
    public long minute;
    public int day;
    public int month;
    public long year;
    public float x;
    public float z;
    public bool revived;

    public HeroDeath Copy() => (HeroDeath)MemberwiseClone();
}

/// <summary>Committed revival and exact bag deductions.</summary>
public sealed class RevivalResult
{
    public HeroDeath death;
    public string error;
    public List<TaskResource> spent = new List<TaskResource>();
}

/// <summary>Daily trading totals indexed by the configured facility identity.</summary>
public sealed class TownAccounts
{
    /// <summary>Absolute village day, including the initial season offset.</summary>
    public long day { get; set; }

    /// <summary>Gold spent at counters and paid to heroes.</summary>
    public long expenses { get; set; }

    /// <summary>Payments by visiting customers and heroes.</summary>
    public Dictionary<int, long> income { get; set; } = new();

    /// <summary>Number of delivered units by workplace.</summary>
    public Dictionary<int, long> units { get; set; } = new();
}
