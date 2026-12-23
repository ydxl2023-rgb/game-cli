using System;
using System.Collections.Generic;
using Config;
using Oathx.Entity;

/// <summary>Business states of an issued task, independent of guide presentation.</summary>
public enum TaskStatus
{
    /// <summary>The completion requirement has not been met.</summary>
    Active,
    /// <summary>The requirement is met and rewards may be claimed.</summary>
    Completed,
    /// <summary>The reward transaction has been accepted.</summary>
    Claimed,
    /// <summary>The synchronous reward transaction is currently committing.</summary>
    Claiming
}

/// <summary>Result of attempting the complete reward transaction.</summary>
public enum TaskClaimResult
{
    /// <summary>A reward receiver reentered the same claim before its transaction returned.</summary>
    InProgress,
    /// <summary>The task has not completed.</summary>
    NotCompleted,
    /// <summary>The task already has a claim receipt.</summary>
    AlreadyClaimed,
    /// <summary>No economy adapter is installed for nonempty rewards.</summary>
    MissingRewardReceiver,
    /// <summary>The economy rejected the transaction without applying any changes.</summary>
    Rejected,
    /// <summary>The rewards and claim receipt were accepted.</summary>
    Claimed
}

/// <summary>Commits all rewards atomically; false or an exception must leave the economy unchanged.</summary>
public interface ITaskRewardReceiver
{
    /// <summary>Grants a complete reward batch using the task ID as an idempotency key.</summary>
    /// <param name="configuration">The immutable exported task definition including rewards and quest value.</param>
    /// <returns>True only after the entire batch was applied or its prior receipt was found.</returns>
    bool Grant(Config.Task configuration);
}

/// <summary>Owns one issued task's configuration, completion rules, progress and claim state.</summary>
public sealed class TaskEntity : XEntity
{
    /// <summary>Owner of issued tasks only. Daily and trial projections are independent.</summary>
    private readonly TaskCollectionEntity owner;

    /// <summary>The exported definition used by all rules for this instance.</summary>
    public Config.Task configuration
    { get; private set; }

    /// <summary>Accepted absolute progress, capped at the configured target.</summary>
    public long progress
    { get; private set; }

    /// <summary>Current business state.</summary>
    public TaskStatus status
    { get; private set; }

    /// <summary>Committed production at activation, absent on legacy receipts.</summary>
    public long? forgeBaseline
    { get; private set; }

    /// <summary>Progress earned before a legacy task acquired its production baseline.</summary>
    public long forgeCarry
    { get; private set; }

    /// <summary>Creates one task instance from an exported definition.</summary>
    /// <param name="definition">The definition selected by the collection.</param>
    public TaskEntity(Config.Task definition) : base(definition.ID)
    {
        if (definition.FinishValue <= 0)
            throw new InvalidOperationException("Task target must be positive: " + definition.ID);

        configuration = definition;
    }

    /// <summary>Associates an issued task with its progress index.</summary>
    /// <param name="definition">Validated task configuration.</param>
    /// <param name="collection">Collection publishing this instance.</param>
    internal TaskEntity(Config.Task definition, TaskCollectionEntity collection) : this(definition)
    {
        owner = collection;
    }

    /// <summary>Restores a validated local task receipt without executing rewards again.</summary>
    /// <param name="savedProgress">Saved absolute progress.</param>
    /// <param name="savedStatus">Saved stable task status.</param>
    /// <param name="savedBaseline">Production at issuance or migration, including a legitimate zero.</param>
    /// <param name="savedCarry">Progress already earned at migration.</param>
    public void Restore(long savedProgress, TaskStatus savedStatus, long? savedBaseline = null, long savedCarry = 0)
    {
        if (savedProgress < 0 || savedProgress > configuration.FinishValue
            || savedBaseline < 0 || savedCarry < 0 || savedCarry > savedProgress
            || (!savedBaseline.HasValue && savedCarry != 0)
            || savedStatus == TaskStatus.Claiming
            || !Enum.IsDefined(typeof(TaskStatus), savedStatus)
            || (savedStatus != TaskStatus.Active && savedProgress != configuration.FinishValue))
            throw new InvalidOperationException("Invalid saved task receipt: " + configuration.ID);

        bool wasActive = status == TaskStatus.Active;
        progress = savedProgress;
        status = savedStatus;
        forgeBaseline = savedBaseline;
        forgeCarry = savedCarry;
        if (wasActive != (status == TaskStatus.Active))
            owner?.RefreshActivity(this);
    }

    /// <summary>Starts counting new pieces without granting credit for past manufacture.</summary>
    /// <param name="total">Current committed lifetime production across all equipment shops.</param>
    /// <returns>Whether the task receipt acquired a new baseline.</returns>
    public bool ActivateForge(long total)
    {
        if (configuration.TaskConditionType != ETaskConditionType.ForgeAnyEquipment
            || status != TaskStatus.Active || forgeBaseline.HasValue)
            return false;

        forgeBaseline = total;
        forgeCarry = progress;

        return true;
    }

    /// <summary>Accepts an absolute observation only when its task and condition parameters match.</summary>
    /// <param name="observation">A trusted gameplay observation, never a UI completion request.</param>
    /// <returns>Whether progress or completion changed.</returns>
    public bool Apply(TaskProgressReported observation)
    {
        if (observation.value < 0)
            throw new ArgumentOutOfRangeException(nameof(observation.value));

        if (status != TaskStatus.Active
            || (observation.taskId != 0 && observation.taskId != configuration.ID)
            || observation.condition != configuration.TaskConditionType
            || !Matches(observation))
            return false;

        long observed = GetObservedProgress(observation);
        long next = Math.Min(observed, configuration.FinishValue);
        bool current = observation.condition == ETaskConditionType.HaveStatueNumber
            || observation.condition == ETaskConditionType.HeroEquipmentLevel
            || observation.condition == ETaskConditionType.EquipHeroTimes;
        if (next == progress || (next < progress && !current))
            return false;

        progress = next;
        if (progress == configuration.FinishValue)
        {
            status = TaskStatus.Completed;
            owner?.RefreshActivity(this);
        }

        return true;
    }

    /// <summary>Records a claim only after the reward receiver commits the entire reward batch.</summary>
    /// <param name="receiver">Optional economy integration, required when rewards are nonempty.</param>
    /// <returns>The business result of the claim.</returns>
    public TaskClaimResult Claim(ITaskRewardReceiver receiver)
    {
        if (status == TaskStatus.Claiming)
            return TaskClaimResult.InProgress;

        if (status == TaskStatus.Claimed)
            return TaskClaimResult.AlreadyClaimed;

        if (status != TaskStatus.Completed)
            return TaskClaimResult.NotCompleted;

        if (configuration.Rewards.Count != 0 || configuration.QuestValue != 0)
        {
            if (receiver == null)
                return TaskClaimResult.MissingRewardReceiver;

            status = TaskStatus.Claiming;
            try
            {
                if (!receiver.Grant(configuration))
                    return TaskClaimResult.Rejected;
            }
            finally
            {
                status = TaskStatus.Completed;
            }
        }

        status = TaskStatus.Claimed;

        return TaskClaimResult.Claimed;
    }

    /// <summary>Checks whether this activation earns an unfiltered event in its own ledger.</summary>
    /// <param name="condition">Committed business event.</param>
    /// <returns>Whether the counter accepts this event without any parameter filters.</returns>
    internal bool AcceptsUnfilteredCount(ETaskConditionType condition)
    {
        return status == TaskStatus.Active && configuration.TaskConditionType == condition
            && configuration.TaskConditionShape == ETaskConditionShape.EmptyCondition
            && configuration.Param1 == 0 && configuration.Param2 == 0 && configuration.Param3 == 0
            && !(configuration.ConditionItems?.Count > 0);
    }

    /// <summary>Matches the configured parameter shape without guessing unsupported list semantics.</summary>
    /// <param name="observation">Gameplay parameters accompanying the absolute progress.</param>
    /// <returns>Whether the observation targets this definition's condition.</returns>
    private bool Matches(TaskProgressReported observation)
    {
        if (observation.condition == ETaskConditionType.ManorCheerOthersWinTimes
            || observation.condition == ETaskConditionType.HeroRecruitmentCount
            || observation.condition == ETaskConditionType.PVPTimes)
        {
            return observation.taskId == configuration.ID && AcceptsUnfilteredCount(observation.condition)
                && observation.param1 == 0 && observation.param2 == 0 && observation.param3 == 0
                && observation.itemCounts == null;
        }

        switch (configuration.TaskConditionShape)
        {
            case ETaskConditionShape.ListParamCondition:
                return observation.itemCounts != null;
            case ETaskConditionShape.EmptyCondition:
                return true;
            case ETaskConditionShape.OneParamCondition:
                return observation.param1 == configuration.Param1;
            case ETaskConditionShape.TwoParamCondition:
                return observation.param1 == configuration.Param1 && observation.param2 == configuration.Param2;
            case ETaskConditionShape.ThreeParamCondition:
                return observation.param1 == configuration.Param1
                    && observation.param2 == configuration.Param2
                    && observation.param3 == configuration.Param3;
            default:
                throw new NotSupportedException("Task condition adapter required: " + configuration.TaskConditionShape);
        }
    }

    /// <summary>Aggregates configured identity filters without hardcoding a task or equipment identity.</summary>
    /// <param name="observation">Absolute gameplay evidence.</param>
    /// <returns>Progress selected by the configured condition shape.</returns>
    private long GetObservedProgress(TaskProgressReported observation)
    {
        if (configuration.TaskConditionType == ETaskConditionType.ForgeAnyEquipment)
        {
            if (!forgeBaseline.HasValue || observation.value <= forgeBaseline.Value)
                return progress;

            long produced = observation.value - forgeBaseline.Value;

            return forgeCarry + Math.Min(produced, configuration.FinishValue - forgeCarry);
        }

        if (configuration.TaskConditionShape != ETaskConditionShape.ListParamCondition)
            return observation.value;

        long total = 0;
        var identities = new HashSet<int>();
        foreach (var item in configuration.ConditionItems)
        {
            if (item.Num != 0)
                throw new NotSupportedException("Task list value semantics require an adapter: " + configuration.ID);

            if (identities.Add(item.Id) && observation.itemCounts.TryGetValue(item.Id, out long count))
            {
                if (count < 0)
                    throw new InvalidOperationException("Absolute task item counts cannot be negative.");

                total = checked(total + count);
            }
        }

        return total;
    }
}
