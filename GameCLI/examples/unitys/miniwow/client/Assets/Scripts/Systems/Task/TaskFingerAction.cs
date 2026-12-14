/// <summary>Highlights one registered UI target until the actual button is clicked.</summary>
public sealed class TaskFingerAction : ITaskAction
{
    /// <summary>Interval between the original target resolution attempts.</summary>
    private const float retryInterval = 0.1f;

    /// <summary>Number of delayed attempts after the initial lookup.</summary>
    private const int retryLimit = 10;

    /// <summary>The target token copied from configuration.</summary>
    private readonly string targetKey;

    /// <summary>Whether the guide blocks clicks outside its target.</summary>
    private readonly bool strong;

    /// <summary>The UI instance that accepted this presentation.</summary>
    private TaskGuideTarget target;

    /// <summary>Records page closure even if the target is reenabled before the next frame.</summary>
    private bool targetClosed;

    /// <summary>Elapsed time while waiting for a clickable target.</summary>
    private float elapsedWait;

    /// <summary>Delayed lookup intervals already consumed.</summary>
    private int attempts;

    /// <summary>Current presentation outcome, independent of task progress.</summary>
    public TaskActionStatus status
    { get; private set; }

    /// <summary>Creates the same action for any configured UI target.</summary>
    /// <param name="key">Target token from the guide expression.</param>
    /// <param name="blockOutside">Whether to block input outside the target.</param>
    public TaskFingerAction(string key, bool blockOutside = false)
    {
        targetKey = key;
        strong = blockOutside;
    }

    /// <summary>Attempts to show the target's authored finger immediately.</summary>
    public void Start()
    {
        TryShow();
    }

    /// <summary>Retries a loading page and releases a closed or disabled button.</summary>
    /// <param name="elapsed">Elapsed seconds on the guide clock.</param>
    public void Tick(float elapsed)
    {
        if (status != TaskActionStatus.Running)
            return;

        if (targetClosed || (target && !target.CanShow()))
        {
            Cancel();

            return;
        }

        if (target)
            return;

        elapsedWait += elapsed;
        if (elapsedWait < (attempts + 1) * retryInterval)
            return;

        attempts = (int)(elapsedWait / retryInterval);
        TryShow();
        if (!target && attempts >= retryLimit)
            Cancel();
    }

    /// <summary>Allows a click that closes its own page to finish before the next tick.</summary>
    public void OnTargetClosed()
    {
        targetClosed = true;
    }

    /// <summary>Finishes this presentation without reporting business progress.</summary>
    /// <param name="succeeded">Whether the target was clicked before it closed.</param>
    public void Finish(bool succeeded)
    {
        if (status != TaskActionStatus.Running)
            return;

        status = succeeded ? TaskActionStatus.Succeeded : TaskActionStatus.Failed;
        if (target)
            target.Hide(this);
    }

    /// <summary>Removes the finger when its guide is replaced or its system stops.</summary>
    public void Cancel()
    {
        if (status != TaskActionStatus.Running)
            return;

        status = TaskActionStatus.Cancelled;
        if (target)
            target.Hide(this);
    }

    /// <summary>Attaches only to an enabled and interactable button.</summary>
    private void TryShow()
    {
        if (TaskGuideTarget.TryResolve(targetKey, out var candidate) && candidate.TryShow(this, strong))
            target = candidate;
    }
}
