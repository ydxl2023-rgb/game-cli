using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Gameplay role independent of the condition used to complete a task.</summary>
public enum TaskType
{
    Main,
    Branch,
    Daily,
    Commission,
    Emergency,
    Idle
}

/// <summary>Reusable facility interaction parameters stored in the task configuration.</summary>
public sealed class TaskParameters
{
    /// <summary>Seconds spent greeting the chief at the depot on first hire.</summary>
    public int reportSeconds { get; set; }

    /// <summary>Foreground priority for chapter tasks without a director rule.</summary>
    public int priority { get; set; }

    /// <summary>Optional unique role supplying shared village settings.</summary>
    public string binding { get; set; }

    /// <summary>Keep this objective dormant until the named milestone has been claimed.</summary>
    public int openAfter { get; set; }

    /// <summary>Temporary AddBuff commands while following a task-bar destination.</summary>
    public TaskAction[] onNavigate { get; set; }

    /// <summary>Destination and fallback when construction or fuel needs more wood.</summary>
    public string guide { get; set; }
    public string shortageGuide { get; set; }
    public float guideRadius { get; set; }

    /// <summary>Interactions and HUD strings authored for this objective.</summary>
    public bool facilityAction { get; set; }
    public bool activity { get; set; }

    /// <summary>Pause this step while the facility attendant is off duty.</summary>
    public bool requiresNpc { get; set; }

    public string workerRole { get; set; }
    public string waterHint { get; set; }
    public string wetHint { get; set; }
    public string pourHint { get; set; }
    public string actionLabel { get; set; }
    public string readyLabel { get; set; }
    public bool hideProgress { get; set; }

    /// <summary>Inputs to the task director.</summary>
    public bool busy { get; set; }
    public TaskType type { get; private set; }

    /// <summary>Optional failure expression for a repeatable standalone errand.</summary>
    public string failCondition { get; set; }

    public int deathTaskId { get; set; }
    public int completionTaskId { get; set; }

    /// <summary>Progress and inventory policy.</summary>
    public bool allowLogging { get; set; }
    public bool countStock { get; set; }
    public bool countGrowing { get; set; }
    public int reservePlots { get; set; }

    /// <summary>Buyer and delivery links for a single visit.</summary>
    public int minimumStock { get; set; }
    public int paymentTaskId { get; set; }
    public int orderLetterId { get; set; }
    public int resource { get; set; }

    /// <summary>Facility whose initial construction needs the recovered part.</summary>
    public int buildFor { get; set; }

    /// <summary>Keep the future building undisclosed during the expedition.</summary>
    public bool hideBuildCosts { get; set; }

    /// <summary>Construction materials guaranteed by a local defense encounter.</summary>
    public int[] buildParts { get; set; }

    /// <summary>Sprite shared by the field pickup, settlement and installation.</summary>
    public string cargoIcon { get; set; }

    /// <summary>Anchor the contract pickup at the defeated boss after the room is clear.</summary>
    public bool cargoFromBoss { get; set; }

    /// <summary>Adjacent mission that may continue in the same outing.</summary>
    public int nextExpedition { get; set; }

    /// <summary>Assembly progress shown after the part has been collected.</summary>
    public string cargoProgress { get; set; }

    /// <summary>Time to frame the conversation site and ease back to the chief.</summary>
    public float focusSeconds { get; set; }

    /// <summary>Let the chief retry this defense in place before revival services open.</summary>
    public bool raidRetry { get; set; }

    /// <summary>Resolve explicit roles independently of chapter order and task type.</summary>
    public static Dictionary<string, int> Bindings()
    {
        var roles = new Dictionary<string, int>();
        foreach (int id in Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs))
        {
            var role = Definition(id).binding;
            if (!string.IsNullOrEmpty(role))
                roles.Add(role, id);
        }

        return roles;
    }

    /// <summary>Only legacy requests with explicit migration links need login cleanup.</summary>
    public static IEnumerable<(int id, TaskParameters request)> LinkedRequests()
    {
        foreach (var rule in Config.Excel.taskDirectorConfig.Values)
        {
            var task = Definition(rule.TaskId);
            if (task.deathTaskId > 0 && task.completionTaskId > 0)
                yield return (rule.TaskId, task);
        }
    }

    /// <summary>Wood charged once when restoring this site.</summary>
    public int repairWood { get; set; }

    /// <summary>Companion recruited by a previous objective who helps with logging.</summary>
    public int helperRecruitId { get; set; }

    /// <summary>Letter the sender may deliver before the current objective is finished.</summary>
    public int earlyMailId { get; set; }

    /// <summary>Use the civilian stance outside combat.</summary>
    public bool peaceful { get; set; }

    /// <summary>Extinguish this fire with one filled bucket.</summary>
    public bool useBucket { get; set; }

    /// <summary>Consumable required to help this guest.</summary>
    public int useItemId { get; set; }

    /// <summary>World X of the injured guest.</summary>
    public float patientX { get; set; }

    /// <summary>World Z of the injured guest.</summary>
    public float patientZ { get; set; }

    /// <summary>Preferred side of the patient for the chief.</summary>
    public float standX { get; set; }

    /// <summary>Depth of the interaction point.</summary>
    public float standZ { get; set; }

    /// <summary>Allowed distance from the interaction point.</summary>
    public float standRadius { get; set; }

    /// <summary>Claimed task that activates the recruit's own patrol. Zero starts immediately.</summary>
    public int patrolAfter { get; set; }

    /// <summary>Ordered building identities. An empty route keeps the shared patrol.</summary>
    public int[] patrolBuildings { get; set; }

    /// <summary>First patrol point after recruitment, in village coordinates.</summary>
    public float? patrolX { get; set; }

    /// <summary>Depth of the recruit's initial patrol point.</summary>
    public float? patrolZ { get; set; }

    /// <summary>Optional speech before dialogue or upon recruitment.</summary>
    public string speech { get; set; }

    /// <summary>Optional event that inserts a priority objective into the chapter.</summary>
    public string trigger { get; set; }

    /// <summary>Recruitment record of the hero requesting assistance after revival.</summary>
    public int senderRecruitId { get; set; }

    /// <summary>Objectives inserted with this event in chapter order.</summary>
    public int[] followUps { get; set; }

    /// <summary>Standalone outdoor interactions do not require a functioning building.</summary>
    public bool outdoor { get; set; }

    /// <summary>Milestone for regular shop visitors, independent of the timber buyer.</summary>
    public int businessAfter { get; set; }

    /// <summary>Regular businesses served by this village trade route.</summary>
    public TownBusiness[] businesses { get; set; } = System.Array.Empty<TownBusiness>();

    /// <summary>Require the sender to post at the office even when passing the mayor.</summary>
    public bool mailboxOnly { get; set; }

    /// <summary>Income from one dose dispensed to a patient.</summary>
    public int medicineFee { get; set; }

    /// <summary>Currency collected for the service.</summary>
    public int currencyId { get; set; }

    /// <summary>Only heroes strictly below this satiety percentage may buy meals.</summary>
    public int mealBelow { get; set; }

    /// <summary>Personal coins granted to each recruit.</summary>
    public int startingGold { get; set; }

    /// <summary>Coins transferred by one approved wage request.</summary>
    public int salary { get; set; }

    /// <summary>Compare the unrounded simulation value against the configured percentage.</summary>
    public bool NeedsMeal(HeroNutrition food)
    {
        return food.Below(mealBelow);
    }

    /// <summary>Currency paid to the village for each served portion.</summary>
    public int mealFee { get; set; }

    /// <summary>Dining time in seconds and distance from the attendant.</summary>
    public int mealSeconds { get; set; }
    public float mealRadius { get; set; }

    /// <summary>Outstanding supply objective whose food must remain available.</summary>
    public int reserveTaskId { get; set; }

    /// <summary>Amount required by the protected objective.</summary>
    [JsonIgnore]
    public int reservedQuantity => (int)Definition(reserveTaskId).costs
        .Where(cost => cost.id == materialId).Sum(cost => cost.number);

    /// <summary>Named cargo dropped by the final enemy of the objective room.</summary>
    public string monsterCargo { get; set; }

    /// <summary>Supply consumed by the business issuing a procurement letter.</summary>
    public int materialId { get; set; }

    /// <summary>Require the named product even when other recipes are available.</summary>
    public bool specificStock { get; set; }

    /// <summary>Recruit who falls with the first defeated member of this wave.</summary>
    public int raidCasualtyRecruitId { get; set; }

    /// <summary>Weapon form selected by the counterattack action.</summary>
    public Oathx.Battle.SkillCastCondition? counterWeapon { get; set; }

    /// <summary>Combat multipliers for a village defense wave.</summary>
    public int raidHealthPercent { get; set; } = 100;
    public int raidAttackPercent { get; set; } = 100;
    public int raidScalePercent { get; set; } = 100;

    /// <summary>Recruitment record providing a temporary visitor before joining the roster.</summary>
    public int visitorTaskId { get; set; }

    /// <summary>Ordered scene commands before the objective starts.</summary>
    public TaskAction[] onEnter { get; set; }

    /// <summary>Run after an activity reaches its work site and before its work timer.</summary>
    public TaskAction[] onExecute { get; set; }

    /// <summary>Ordered scene commands after the reward receipt.</summary>
    public TaskAction[] onComplete { get; set; }

    /// <summary>Templates needed before Home opens.</summary>
    public IEnumerable<TaskAction> Actions()
    {
        return (onEnter ?? System.Array.Empty<TaskAction>()).Concat(onExecute ?? System.Array.Empty<TaskAction>())
            .Concat(onComplete ?? System.Array.Empty<TaskAction>());
    }

    /// <summary>Customer appearance and village trade route.</summary>
    public int customerId { get; set; }

    /// <summary>Entrance outside the fence.</summary>
    public float entryX { get; set; }

    /// <summary>Entrance depth.</summary>
    public float entryZ { get; set; }

    /// <summary>Departure lane outside the village.</summary>
    public float exitX { get; set; }

    /// <summary>Departure depth.</summary>
    public float exitZ { get; set; }

    /// <summary>Worker side of the timber yard, world X.</summary>
    public float yardX { get; set; }

    /// <summary>Worker side of the timber yard, world Z.</summary>
    public float yardZ { get; set; }

    /// <summary>Village minutes between customer visits.</summary>
    public int intervalMinutes { get; set; }

    /// <summary>Ground pickup X coordinate.</summary>
    public float pickupX
    { get; set; }

    /// <summary>Ground pickup Z coordinate.</summary>
    public float pickupZ
    { get; set; }

    /// <summary>Candidate ground positions, sampled once per save and objective.</summary>
    public CampfireRules.Point[] pickupPoints { get; set; }

    /// <summary>Number of simultaneous alternatives for one collection.</summary>
    public int pickupCount { get; set; }

    /// <summary>Resolve a detached task copy identically on the client and local server.</summary>
    public void PreparePickups(long created, int taskId)
    {
        if (pickupPoints == null || pickupPoints.Length == 0)
            pickupPoints = new[] { new CampfireRules.Point { x = pickupX, z = pickupZ } };

        if (pickupCount > 0 && pickupCount < pickupPoints.Length)
        {
            // Requests for the same herb share one patch, including director errands.
            int seed = Config.Excel.taskConfig[taskId].Rewards[0].Id;
            var random = new System.Random(unchecked((int)created ^ seed));
            for (int i = 0; i < pickupCount; i++)
            {
                int index = random.Next(i, pickupPoints.Length);
                (pickupPoints[i], pickupPoints[index]) = (pickupPoints[index], pickupPoints[i]);
            }

            pickupPoints = pickupPoints.Take(pickupCount).ToArray();
        }
    }

    /// <summary>Find the closest spawned item without allocating during movement.</summary>
    public CampfireRules.Point NearestPickup(float x, float z)
    {
        var nearest = pickupPoints[0];
        float best = float.MaxValue;
        foreach (var point in pickupPoints)
        {
            float dx = x - point.x;
            float dz = z - point.z;
            float distance = dx * dx + dz * dz;
            if (distance < best)
            {
                best = distance;
                nearest = point;
            }
        }

        return nearest;
    }

    /// <summary>Distance required to collect the ground item.</summary>
    public float pickupRadius
    { get; set; }

    /// <summary>Optional building objective overriding the spawn group default.</summary>
    public int raidBuildingId { get; set; }

    /// <summary>Optional invasion group triggered by task completion.</summary>
    public int raidGroupId
    { get; set; }

    /// <summary>Optional notice for a wave launched by this activity.</summary>
    public string raidMessage
    { get; set; }

    /// <summary>Guide the chief to this conversation after the specified clinic reopens.</summary>
    public int guideAfterRepair
    { get; set; }

    /// <summary>Counter product whose material button submits this objective.</summary>
    public int deliveryProductId
    { get; set; }

    /// <summary>Walk from the tent entrance to the healer before settling the fee.</summary>
    public bool walkOut
    { get; set; }

    /// <summary>Lines shown before starting the configured interaction.</summary>
    public DialogueLine[] dialogue
    { get; set; }

    /// <summary>Committed admission that keeps this guest inside during errands.</summary>
    public int admissionTaskId
    { get; set; }

    /// <summary>Maximum distance for personal delivery along the courier route.</summary>
    public float deliveryRadius
    { get; set; }

    /// <summary>Task letters require an explicit start from the inbox.</summary>
    public VillageMailType mailType
    { get; set; }

    /// <summary>Unique story letter identity.</summary>
    public int letterId
    { get; set; }

    /// <summary>Sender shown in the inbox.</summary>
    public string author
    { get; set; }

    /// <summary>Letter title.</summary>
    public string subject
    { get; set; }

    /// <summary>Letter body.</summary>
    public string message
    { get; set; }

    /// <summary>Inclusive period opening hour.</summary>
    public int startHour
    { get; set; }

    /// <summary>Exclusive period closing hour.</summary>
    public int endHour
    { get; set; }

    /// <summary>Receipt that supersedes a newly inserted gate.</summary>
    public int skipIf
    { get; set; }

    /// <summary>Hospital admission objective.</summary>
    public int careTaskId
    { get; set; }

    /// <summary>Optional walkable admission point, independent of the doctor.</summary>
    public float? entranceX
    { get; set; }

    /// <summary>World Z of the admission point.</summary>
    public float? entranceZ
    { get; set; }

    /// <summary>Patient movement in world units per second.</summary>
    public float walkSpeed
    { get; set; }

    /// <summary>Chapter and stage exported by MapGen.</summary>
    public int levelChapter { get; set; }

    public int levelNumber { get; set; }

    /// <summary>Encounter modifiers applied before chapter difficulty and rank.</summary>
    public int enemyHealthPercent { get; set; } = 100;

    public int enemyAttackPercent { get; set; } = 100;

    /// <summary>Optional lower bound for deployments with additional recruits.</summary>
    public int minPartySize { get; set; }

    public int minimumParty => minPartySize > 0 ? minPartySize : partySize;

    /// <summary>Maximum number of healthy recruits.</summary>
    public int partySize
    { get; set; }

    /// <summary>Completed task that consumed the expedition supplies.</summary>
    public int supplyTaskId
    { get; set; }

    /// <summary>Interaction target.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Facility that must already be operational before this activity.</summary>
    public int requiredFacilityId
    { get; set; }

    /// <summary>Skill required by a learning or environmental task.</summary>
    public int skillId
    { get; set; }

    /// <summary>Station listing and independent progression for this contract.</summary>
    public string job { get; set; }
    public string specialization { get; set; }
    public int specializationTitle { get; set; }
    public string duty { get; set; }
    public string profile { get; set; }
    public int appearanceId { get; set; }
    public bool freeHire { get; set; }
    public int[] plan { get; set; }

    /// <summary>Character template for the recruited hero.</summary>
    public int heroConfigId
    { get; set; }

    /// <summary>Display name for the recruit.</summary>
    public string heroName
    { get; set; }

    /// <summary>Recruit the injured visitor at their original first-aid stand.</summary>
    public bool joinAtRescue { get; set; }

    /// <summary>Required rescue record.</summary>
    public int rescueTaskId
    { get; set; }

    /// <summary>Recruit record identifying the patient.</summary>
    public int recruitTaskId
    { get; set; }

    /// <summary>Time spent clearing the obstruction.</summary>
    public int clearSeconds
    { get; set; }

    /// <summary>Duration of the main interaction in seconds.</summary>
    public int duration
    { get; set; }

    /// <summary>Track progress without occupying the task bar.</summary>
    public bool background
    { get; set; }

    /// <summary>Active work seconds per delivery.</summary>
    public int productionSeconds
    { get; set; }

    /// <summary>Currency and quantity per delivery.</summary>
    public TaskResource output
    { get; set; }

    /// <summary>Action button caption.</summary>
    public string caption
    { get; set; }

    /// <summary>Caption during debris removal.</summary>
    public string clearCaption
    { get; set; }

    /// <summary>Resources consumed once when the interaction succeeds.</summary>
    public List<TaskResource> costs
    { get; set; } = new List<TaskResource>();

    /// <summary>Facilities unlocked when rewards are committed.</summary>
    public List<int> unlockFacilities
    { get; set; } = new List<int>();

    /// <summary>Test a village hour, including a period that spans midnight.</summary>
    /// <param name="hour">Current village hour.</param>
    /// <returns>Whether the period is open.</returns>
    public bool IncludesHour(int hour)
    {
        return startHour < endHour ? hour >= startHour && hour < endHour : hour >= startHour || hour < endHour;
    }

    /// <summary>Collect the story letters used by the active chapters.</summary>
    /// <returns>Configured letter content indexed by mail identity.</returns>
    public static Dictionary<int, TaskParameters> Letters()
    {
        return Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs)
            .Where(id => Config.Excel.taskConfig[id].Condition == "CollectMail")
            .Select(Definition).ToDictionary(value => value.letterId);
    }

    /// <summary>Only the designated job drives continuous world production.</summary>
    public static (int id, TaskParameters job) Worker(string function)
    {
        foreach (var chapter in Config.Excel.taskChapterConfig.Values)
        {
            foreach (int id in chapter.TaskIDs)
            {
                var task = Definition(id);
                if (task.workerRole == function)
                    return (id, task);
            }
        }

        return default;
    }

    /// <summary>Read-only definitions. Keep mutable interaction costs on detached Read copies.</summary>
    [System.ThreadStatic]
    private static Dictionary<int, (string source, string category, TaskParameters value)> definitions;

    public static TaskParameters Definition(int id)
    {
        definitions ??= new Dictionary<int, (string, string, TaskParameters)>();
        var config = Config.Excel.taskConfig[id];
        if (!definitions.TryGetValue(id, out var item) || item.source != config.Parameters || item.category != config.TaskType)
        {
            item = (config.Parameters, config.TaskType, Read(id));
            definitions[id] = item;
        }

        return item.value;
    }

    /// <summary>Protect the largest pending resource deficit along the remaining task chain.</summary>
    /// <param name="records">Current progress and reward receipts.</param>
    /// <param name="resourceId">Resource spent by the proposed trade.</param>
    /// <returns>Minimum balance needed before the next task.</returns>
    public static long GetReserve(IEnumerable<TaskData> records, int resourceId)
    {
        var progress = records.ToDictionary(value => value.taskId);
        long deficit = 0;
        long reserve = 0;
        foreach (var chapter in Config.Excel.taskChapterConfig.Values.OrderBy(value => value.ID))
        {
            foreach (int id in chapter.TaskIDs)
            {
                if (!progress.TryGetValue(id, out var task) || task.claimed || task.failed)
                    continue;

                var config = Config.Excel.taskConfig[id];
                var terms = Definition(id);
                if (!DirectorSystem.IsOpen(terms, progress))
                    continue;

                if (task.progress < config.Target && (terms.facilityAction || terms.activity))
                {
                    deficit += terms.costs.Where(cost => cost.id == resourceId).Sum(cost => cost.number);
                    reserve = System.Math.Max(reserve, deficit);
                }

                deficit -= config.Rewards.Where(reward => reward.Id == resourceId).Sum(reward => reward.Num);
            }
        }

        return reserve;
    }

    /// <summary>Read typed parameters without interpreting task identities.</summary>
    /// <param name="taskId">Configured task.</param>
    /// <returns>Detached interaction parameters.</returns>
    public static TaskParameters Read(int taskId)
    {
        var config = Config.Excel.taskConfig[taskId];
        var request = JsonConvert.DeserializeObject<TaskParameters>(config.Parameters);
        request.type = System.Enum.Parse<TaskType>(config.TaskType);

        return request;
    }
}

/// <summary>One exchange in an ordered task conversation.</summary>
public sealed class DialogueLine
{
    /// <summary>Speaker name.</summary>
    public string speaker
    { get; set; }

    /// <summary>Spoken text.</summary>
    public string text
    { get; set; }
}

/// <summary>One reusable presentation step. No command grants rewards or writes task progress.</summary>
public sealed class TaskAction
{
    /// <summary>Command and optional visitor override, otherwise the task supplies the visitor.</summary>
    public string action { get; set; }
    public int actor { get; set; }
    public int facilityId { get; set; }
    public string target { get; set; }
    public float x { get; set; }
    public float z { get; set; }
    public float seconds { get; set; }
    public float speed { get; set; }

    /// <summary>Presentation payload.</summary>
    public string text { get; set; }
    public string animation { get; set; }
    public int buffId { get; set; }
    public DialogueLine[] dialogue { get; set; }
    public string prefab { get; set; }
    public int itemId { get; set; }

    /// <summary>Departure, orbit and landing parameters measured in world units, degrees and seconds.</summary>
    public int stationId { get; set; }
    public float behind { get; set; }
    public float height { get; set; }
    public float landingRadius { get; set; }
    public float approachRatio { get; set; } = 0.68f;
    public int orbitCount { get; set; }
    public float orbitRadius { get; set; }
    public float orbitSeconds { get; set; }
    public float orbitHeight { get; set; }
    public float bankAngle { get; set; }
    public float dismountSeconds { get; set; } = 0.48f;
    public float dismountDistance { get; set; } = 1.12f;
    public float jumpHeight { get; set; } = 0.34f;
    public bool returnToStation { get; set; }
    public float returnSeconds { get; set; } = 2.8f;
    public float wingRate { get; set; } = 11f;
    public float wingAngle { get; set; } = 34f;
}

/// <summary>Configured resource quantity.</summary>
public sealed class TaskResource
{
    /// <summary>Resource identity.</summary>
    public int id
    { get; set; }

    /// <summary>Required amount.</summary>
    public long number
    { get; set; }

    /// <summary>Report the unpaid portion of one configured fee.</summary>
    /// <param name="master">Current resource balances.</param>
    /// <returns>Localized item name and quantity still needed.</returns>
    public string Shortage(MasterEntity master)
    {
        string amount = CommonText.Get(Config.Excel.TEXT_BUILDING_COST, CommonText.Get(id),
            number - master.GetResourceValue(id));

        return CommonText.Get(Config.Excel.TEXT_BUILDING_MISSING, amount);
    }
}
