using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Oathx.Entity;

/// <summary>Configured introductory recruitment operations.</summary>
public enum RecruitStepKind
{
    /// <summary>Finishes the resident conversation.</summary>
    Conversation = 1,
    /// <summary>Consumes a whistle and plays the original recruitment movie.</summary>
    Horn,
    /// <summary>Receives a configured free hero.</summary>
    Receive,
    /// <summary>Breaks the existing story whistle without replaying the introductory movie.</summary>
    Fracture,
    /// <summary>Runs configured normal recruitment after its original introduction.</summary>
    Call
}

/// <summary>A committed hero activation reward still awaiting presentation acknowledgement.</summary>
public sealed class HeroRewardReceipt
{
    /// <summary>Task receipt that atomically owns this result.</summary>
    public int taskId { get; set; }

    /// <summary>Original AutoUse activation item.</summary>
    public int itemId { get; set; }

    /// <summary>Actual activated or duplicate hero.</summary>
    public int heroId { get; set; }

    /// <summary>Whether this result added a new owned hero.</summary>
    public bool newHero { get; set; }

    /// <summary>Fragments committed for duplicate units of this result.</summary>
    public long fragments { get; set; }

    /// <summary>Stable paid-call presentation identity; absent from legacy task-owned results.</summary>
    [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)]
    [System.ComponentModel.DefaultValue("")]
    public string callReceipt { get; set; } = string.Empty;
}

/// <summary>Recruitment receipts committed with village inventory and rewards.</summary>
public sealed partial class RecruitSave
{
    /// <summary>Reward results awaiting acknowledgement, separate from paid normal-call results.</summary>
    public List<HeroRewardReceipt> pendingRewards
    { get; set; } = new List<HeroRewardReceipt>();

    /// <summary>Completed interaction IDs; task rewards retain their separate existing receipts.</summary>
    public HashSet<int> completed
    { get; set; } = new HashSet<int>();

    /// <summary>Owned additional hero identities, independent of scene objects.</summary>
    public HashSet<int> heroes
    { get; set; } = new HashSet<int>();

    /// <summary>Saved HP overrides for additional heroes, keyed by owned identity.</summary>
    public Dictionary<int, int> health { get; set; } = new Dictionary<int, int>();

    /// <summary>Paid horn interaction awaiting its original movie acknowledgement.</summary>
    public int pendingHorn
    { get; set; }

    /// <summary>Committed normal calls, independent of free hero receipts.</summary>
    public long regularCount
    { get; set; }

    /// <summary>Committed normal-call hero whose result presentation has not been acknowledged.</summary>
    public int pendingCall
    { get; set; }

    /// <summary>Accepted normal-call identities retained after result acknowledgement.</summary>
    public HashSet<string> callReceipts
    { get; set; } = new HashSet<string>();

    /// <summary>Identity of the durable result currently awaiting acknowledgement.</summary>
    public string pendingCallReceipt
    { get; set; } = string.Empty;

    /// <summary>Whether the pending draw added a previously unowned hero.</summary>
    public bool pendingCallNewHero
    { get; set; }

    /// <summary>Fragment amount committed by the pending draw, not the star-up threshold.</summary>
    public int pendingCallFragments
    { get; set; }

    /// <summary>Version of the local starter-pool rule used by the pending result.</summary>
    public int pendingCallRuleVersion
    { get; set; }

    /// <summary>State of the local repeat-call random stream committed with each result.</summary>
    public uint randomState
    { get; set; }

    /// <summary>Distinguishes a valid zero random state from an old save without a stream.</summary>
    public bool randomInitialized
    { get; set; }

    /// <summary>Distinguishes a completed draw from a temporarily zero chance during a guaranteed call.</summary>
    /// <param name="heroId">Displayed candidate identity.</param>
    /// <returns>Whether the current pool has already awarded this candidate.</returns>
    internal bool WasCallDrawn(int heroId)
    {
        return callCandidates.Count > 0 ? callDrawn.Contains(heroId) : regularCount > 0 && heroes.Contains(heroId);
    }

    /// <summary>Checks the durable presentation queue without recreating legacy or acknowledged rewards.</summary>
    /// <returns>Whether the current paid result still owns a new-hero presentation.</returns>
    internal bool HasPendingCallReward()
    {
        return pendingCallNewHero && !string.IsNullOrEmpty(pendingCallReceipt)
            && pendingRewards.Any(result => result.callReceipt == pendingCallReceipt);
    }
}

/// <summary>Owns interaction selection and atomic recruitment rules.</summary>
[Initialize(InstallType.Startup, true)]
public sealed partial class RecruitEntity : XEntity
{
    /// <summary>Last pool presented in this Home session, the offline first-view equivalent.</summary>
    private long viewedPool = -1;

    /// <summary>Selected conversation, or zero when no page owns a selection.</summary>
    public int selectedStep
    { get; private set; }

    /// <summary>Current row within the selected original dialogue group.</summary>
    public int dialogueIndex
    { get; private set; }

    /// <summary>Forgets the presentation cursor only when Home releases its entire session.</summary>
    public void ReleasePoolView()
    {
        viewedPool = -1;
    }

    /// <summary>Records a presented generation without modifying the saved draw or its receipt.</summary>
    /// <param name="sequence">Current locally generated pool.</param>
    /// <returns>Whether the current generation has just become visible for the first time.</returns>
    public bool PresentPool(long sequence)
    {
        bool first = viewedPool != sequence;
        viewedPool = sequence;

        return first;
    }

    /// <summary>Finds the eligible interaction for a building without hardcoding task IDs.</summary>
    /// <param name="buildingId">Original resident identity.</param>
    /// <param name="saved">Current village transaction snapshot.</param>
    /// <param name="tasks">Actual task status and prerequisite receipts.</param>
    /// <returns>The available step, or null when this resident has no interaction.</returns>
    public RecruitStep FindStep(int buildingId, HomeVillageSave saved, TaskCollectionEntity tasks)
    {
        foreach (var step in Excel.recruitStepConfig.Values)
            if (step.BuildingID == buildingId && tasks.IsClaimed(step.RequiredTaskID)
                && !saved.recruit.completed.Contains(step.ID) && HasRequiredBuilding(saved, step)
                && tasks.IsActive(step.ID) && (!Excel.blacksmithShopConfig.ContainsKey(buildingId)
                    || tasks.GetChapterTasks().FirstOrDefault()?.configuration.ID == step.ID))
                return step;

        foreach (var step in Excel.recruitStepConfig.Values)
            if (step.BuildingID == buildingId && (RecruitStepKind)step.Kind == RecruitStepKind.Call
                && tasks.IsClaimed(step.RequiredTaskID) && saved.recruit.completed.Contains(step.ID)
                && saved.recruit.regularCount > 0)
                return step;

        return null;
    }

    /// <summary>Selects one available conversation for presentation.</summary>
    /// <param name="step">Entity-validated step.</param>
    public void Select(RecruitStep step)
    {
        selectedStep = step.ID;
        dialogueIndex = 0;
    }

    /// <summary>Filters the exported source rows in their original group sequence.</summary>
    /// <param name="group">Configured conversation group.</param>
    /// <returns>Matching lines in table order.</returns>
    public IEnumerable<RecruitDialogue> GetDialogueGroup(int group)
    {
        return Excel.recruitDialogueConfig.Values.Where(row => row.GroupID == group);
    }

    /// <summary>Reads the current original conversation row.</summary>
    /// <returns>The row currently displayed.</returns>
    public RecruitDialogue GetDialogue()
    {
        int group = Excel.recruitStepConfig[selectedStep].DialogueGroupID;

        return GetDialogueGroup(group).ElementAt(dialogueIndex);
    }

    /// <summary>Advances original dialogue without committing gameplay before the final line.</summary>
    /// <returns>Whether another line remains to be displayed.</returns>
    public bool NextDialogue()
    {
        int group = Excel.recruitStepConfig[selectedStep].DialogueGroupID;
        int count = GetDialogueGroup(group).Count();
        if (dialogueIndex + 1 >= count)
            return false;

        dialogueIndex++;

        return true;
    }

    /// <summary>Releases transient page selection without cancelling a paid horn operation.</summary>
    public void Cancel()
    {
        selectedStep = 0;
        dialogueIndex = 0;
    }

    /// <summary>Reads the current starter-pool probability without advancing its random stream.</summary>
    /// <param name="saved">Detached ownership and recruitment state.</param>
    /// <param name="step">Configured starter call and guaranteed first result.</param>
    /// <param name="heroId">Actual candidate identity shown by the page.</param>
    /// <returns>The candidate's probability between zero and one.</returns>
    public float GetCallProbability(HomeVillageSave saved, RecruitStep step, int heroId)
    {
        if (IsDynamicCall(saved, step) && saved.recruit.callCandidates.Count > 0)
        {
            var dynamicAvailable = saved.recruit.callCandidates.Where(id => !saved.recruit.callDrawn.Contains(id));
            int total = dynamicAvailable.Sum(id =>
                Excel.recruitCallQualityConfig[Excel.heroGrowthConfig[id].Quality].Weight);
            if (total <= 0 || !dynamicAvailable.Contains(heroId))
                return 0;

            return (float)Excel.recruitCallQualityConfig[Excel.heroGrowthConfig[heroId].Quality].Weight / total;
        }

        if (saved.recruit.regularCount == 0)
            return heroId == step.HeroID ? 1 : 0;

        var rules = Excel.recruitHeroConfig.Values.Where(hero => hero.TaskID == step.ID)
            .Select(hero => Excel.recruitResultConfig[hero.ID]).ToArray();
        var available = GetAvailableCallRules(saved, rules);
        var candidate = available.FirstOrDefault(rule => rule.ID == heroId);

        return candidate == null ? 0 : (float)candidate.RepeatWeight / available.Sum(rule => rule.RepeatWeight);
    }

    /// <summary>Commits the final conversation intention on an isolated village candidate.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="step">Selected operation.</param>
    /// <param name="tasks">Current task receipts.</param>
    /// <returns>Whether ownership or conversation state changed.</returns>
    public bool Execute(HomeVillageSave next, RecruitStep step, TaskCollectionEntity tasks)
    {
        if (!tasks.IsClaimed(step.RequiredTaskID)
            || !tasks.GetTasks().Any(task => task.configuration.ID == step.ID && task.status == TaskStatus.Active)
            || !HasRequiredBuilding(next, step)
            || next.recruit.completed.Contains(step.ID))
            return false;

        if ((RecruitStepKind)step.Kind == RecruitStepKind.Horn
            || (RecruitStepKind)step.Kind == RecruitStepKind.Fracture)
        {
            if (next.recruit.pendingHorn == step.ID)
                return false;

            if (step.CostCount > 0)
            {
                next.items.TryGetValue(step.CostItemID, out long count);
                if (step.CostItemID <= 0 || count < step.CostCount)
                    return false;

                next.items[step.CostItemID] = count - step.CostCount;
            }
            next.recruit.pendingHorn = step.ID;

            return true;
        }

        if ((RecruitStepKind)step.Kind == RecruitStepKind.Receive)
            next.recruit.heroes.Add(step.HeroID);

        next.recruit.completed.Add(step.ID);

        return true;
    }

    /// <summary>Preserves the existing direct-call entry while assigning a new transaction identity.</summary>
    /// <param name="next">Detached inventory and hero transaction.</param>
    /// <param name="step">Source-backed introductory call definition.</param>
    /// <param name="tasks">Current actual feature and task prerequisites.</param>
    /// <returns>Whether one new normal call was committed.</returns>
    public bool Call(HomeVillageSave next, RecruitStep step, TaskCollectionEntity tasks)
    {
        return Call(next, step, tasks, Guid.NewGuid().ToString("N"));
    }

    /// <summary>Completes the configured starter roster before allowing repeat results.</summary>
    /// <param name="next">Detached inventory, ownership and receipt transaction.</param>
    /// <param name="step">Original cost and guaranteed first-result definition.</param>
    /// <param name="tasks">Current prerequisite receipts.</param>
    /// <param name="transactionId">Identity retained by retries of the same user operation.</param>
    /// <returns>Whether one previously uncommitted draw was applied to the candidate.</returns>
    public bool Call(HomeVillageSave next, RecruitStep step, TaskCollectionEntity tasks, string transactionId)
    {
        bool dynamicEnabled = IsDynamicCall(next, step);
        int multiplier = dynamicEnabled ? next.recruit.callMultiplier : 1;
        bool useDiamond = dynamicEnabled && next.recruit.callDrawn.Count > 0;

        return Call(next, step, tasks, transactionId, multiplier, useDiamond,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    /// <summary>Acknowledges the paid horn movie without consuming another whistle.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <returns>Whether the pending operation completed.</returns>
    public bool CompleteHorn(HomeVillageSave next)
    {
        if (next.recruit.pendingHorn == 0)
            return false;

        next.recruit.completed.Add(next.recruit.pendingHorn);
        next.recruit.pendingHorn = 0;

        return true;
    }

    /// <summary>Computes the existing recruitment interaction eligibility independently of its screen projection.</summary>
    /// <param name="stepId">Authored interaction configuration.</param>
    /// <param name="resident">Whether the original resident conversation selects the current step.</param>
    /// <param name="saved">Detached village data.</param>
    /// <param name="tasks">Current claimed prerequisites.</param>
    /// <param name="home">Existing actor identity owner for arrival qualification.</param>
    /// <returns>Whether the existing world bubble is available.</returns>
    public bool CanShowWorldEntry(int stepId, bool resident, HomeVillageSave saved,
        TaskCollectionEntity tasks, HomeEntity home)
    {
        var step = Config.Excel.recruitStepConfig[stepId];
        if (resident)
            step = FindStep(step.BuildingID, saved, tasks);

        if (step == null)
            return false;

        bool regular = (RecruitStepKind)step.Kind == RecruitStepKind.Call && saved.recruit.regularCount > 0;
        bool visible = tasks.IsClaimed(step.RequiredTaskID)
            && (regular || !saved.recruit.completed.Contains(step.ID));
        if ((RecruitStepKind)step.Kind == RecruitStepKind.Receive)
        {
            var definition = Config.Excel.recruitHeroConfig[step.HeroID];
            var actor = home.FindActor(definition.ActorID);
            visible &= actor.phase == ActorPhase.Waiting;
        }

        return visible;
    }

    /// <summary>Retains the approved starter roster, random stream and version-two pending result.</summary>
    /// <param name="next">Detached inventory, ownership and receipt transaction.</param>
    /// <param name="step">Original cost and guaranteed first-result definition.</param>
    /// <param name="tasks">Current prerequisite receipts.</param>
    /// <param name="transactionId">Identity retained by retries of the same user operation.</param>
    /// <returns>Whether one previously uncommitted starter draw was applied.</returns>
    private bool CallStarter(HomeVillageSave next, RecruitStep step, TaskCollectionEntity tasks, string transactionId)
    {
        if ((RecruitStepKind)step.Kind != RecruitStepKind.Call || !tasks.IsClaimed(step.RequiredTaskID)
            || next.recruit.pendingCall != 0 || string.IsNullOrEmpty(transactionId)
            || next.recruit.callReceipts.Contains(transactionId) || step.CostItemID <= 0 || step.CostCount <= 0)
            return false;

        bool first = next.recruit.regularCount == 0;
        if (first && (tasks.GetTask(step.ID).status != TaskStatus.Active
            || next.recruit.completed.Contains(step.ID)))
            return false;

        if (!first && !next.recruit.completed.Contains(step.ID))
            return false;

        var candidates = Excel.recruitHeroConfig.Values.Where(hero => hero.TaskID == step.ID)
            .OrderBy(hero => hero.ID).ToArray();
        if (candidates.Length != 3 || !candidates.Any(hero => hero.ID == step.HeroID))
            return false;

        var rules = candidates.Select(hero => Excel.recruitResultConfig[hero.ID]).ToArray();
        if (rules.Any(rule => rule.RepeatWeight <= 0 || rule.DuplicateFragments <= 0 || rule.ChipID <= 0))
            return false;

        next.items.TryGetValue(step.CostItemID, out long count);
        if (count < step.CostCount || next.recruit.regularCount == long.MaxValue)
            return false;

        uint state = next.recruit.randomInitialized ? next.recruit.randomState
            : BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
        int heroId = first ? step.HeroID : Draw(GetAvailableCallRules(next, rules), ref state);
        bool owned = next.heroId == heroId || next.recruit.heroes.Contains(heroId);
        if (first && owned)
            return false;

        var result = Excel.recruitResultConfig[heroId];
        int fragments = owned ? result.DuplicateFragments : 0;
        next.items.TryGetValue(result.ChipID, out long pieces);
        if (pieces > long.MaxValue - fragments)
            return false;

        next.items[step.CostItemID] = count - step.CostCount;
        if (owned)
            next.items[result.ChipID] = pieces + fragments;
        else
            AddCallHero(next.recruit, heroId, transactionId);

        foreach (var task in tasks.GetTasks())
        {
            if (task.status != TaskStatus.Active
                || task.configuration.TaskConditionType != ETaskConditionType.HeroRecruitmentCount)
                continue;

            int id = task.configuration.ID;
            if (!next.taskCalls.TryGetValue(id, out long calls))
                calls = task.progress;

            next.taskCalls[id] = checked(calls + 1);
        }

        next.recruit.regularCount++;
        next.ObserveGrowthTrial(Config.ETaskConditionType.TotalHeroRecruitmentCount);
        next.ObserveDaily(Config.ETaskConditionType.HeroRecruitmentCount);
        next.recruit.pendingCall = heroId;
        next.recruit.pendingCallReceipt = transactionId;
        next.recruit.pendingCallNewHero = !owned;
        next.recruit.pendingCallFragments = fragments;
        next.recruit.pendingCallRuleVersion = 2;
        next.recruit.randomState = state;
        next.recruit.randomInitialized = true;
        next.recruit.callReceipts.Add(transactionId);
        next.recruit.completed.Add(step.ID);

        return true;
    }

    /// <summary>Checks the configured facility prerequisite before offering or committing its conversation.</summary>
    /// <param name="saved">Current detached village state.</param>
    /// <param name="step">Original interaction and its facility requirement.</param>
    /// <returns>Whether the conversation can use the constructed facility.</returns>
    private static bool HasRequiredBuilding(HomeVillageSave saved, RecruitStep step)
    {
        return step.RequiredBuildingLevel <= 0
            || saved.buildings.TryGetValue(step.BuildingID, out int level) && level >= step.RequiredBuildingLevel;
    }

    /// <summary>Keeps the original starter pool limited to missing heroes until its roster is complete.</summary>
    /// <param name="saved">Actual ownership, independent of historical call count.</param>
    /// <param name="rules">Configured original candidate weights.</param>
    /// <returns>Missing starter candidates, or the repeat pool after all candidates are owned.</returns>
    private static RecruitResult[] GetAvailableCallRules(HomeVillageSave saved, RecruitResult[] rules)
    {
        var missing = rules.Where(rule => rule.ID != saved.heroId
            && !saved.recruit.heroes.Contains(rule.ID)).ToArray();

        return missing.Length > 0 ? missing : rules;
    }

    /// <summary>Advances the persisted local LCG and selects a configured weight without modulo bias.</summary>
    /// <param name="rules">Ordered supported candidates and their approved local weights.</param>
    /// <param name="state">Detached random state committed only with a successful draw.</param>
    /// <returns>The selected source hero identity.</returns>
    private static int Draw(RecruitResult[] rules, ref uint state)
    {
        uint total = checked((uint)rules.Sum(rule => rule.RepeatWeight));
        uint threshold = unchecked(0u - total) % total;
        do
        {
            state = unchecked(state * 1664525u + 1013904223u);
        }
        while (state < threshold);

        uint selected = state % total;
        foreach (var rule in rules)
        {
            if (selected < rule.RepeatWeight)
                return rule.ID;

            selected -= (uint)rule.RepeatWeight;
        }

        throw new InvalidOperationException("Configured recruitment weights did not cover the selected value.");
    }
}
