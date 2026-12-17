using Oathx.Widget;
using Config;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Committed queue participants, travel and card feedback.</summary>
public sealed partial class UIManor
{
    /// <summary>Original animation when another raider is replaced.</summary>
    private const string insertClip = "cam_a";

    /// <summary>Original animation when an attacker is expelled.</summary>
    private const string kickClip = "cam_b";

    /// <summary>Card feedback overlay and timed early dismissal control.</summary>
    [SerializeField]
    private Button cardOverlay;

    /// <summary>Original kick and insertion skeleton.</summary>
    [SerializeField]
    private SkeletonGraphic cardEffect;

    /// <summary>Presentation start time for the source one-second click guard.</summary>
    private double cardOpened;

    /// <summary>Bind the current queue's visit controls.</summary>
    private void BindQueueRows()
    {
        vm.QueueRows = new VList<VMManorQueue>();
        vm.GrantRows = new VList<VMManorGrant>();
        cardOverlay.onClick.AddListener(OnSkipCard);
    }

    /// <summary>Release the current lists and animation listeners on unload.</summary>
    private void UnbindQueueRows()
    {
        if (vm)
        {
            vm.QueueRows.Clear();
            vm.GrantRows.Clear();
        }

        cardOverlay.onClick.RemoveListener(OnSkipCard);
        HideCardEffect();
    }

    /// <summary>Bind all current jobs using their actual owner and resource identities.</summary>
    private void RefreshQueueRows()
    {
        vm.QueueRows.Clear();
        foreach (var job in state.queues)
        {
            var resource = Excel.manorResourceConfig[job.defId];
            bool defending = job.defendPower > 0 || job.owner == 1 && job.workers.Count > 0;

            var row = new VMManorQueue
            {
                resourceId = job.id,
                owner = job.owner,
                canVisit = job.owner != visiting,
                attackName = job.attacker == 0 ? string.Empty : Lord(job.attacker),
                defendName = defending ? Lord(job.owner) : string.Empty,
                speed = job.speed,
                TerritoryTitle = job.owner == 1 ? CommonText.Get(Excel.TEXT_MANOR_YOURS) : Lord(job.owner),
                ResourceLevel = Format(Excel.TEXT_MANOR_LEVEL, resource.Level),
                ResourceIcon = "Assets/Data/Widgets/Common/Icons/" + Art(resource.Icon).name + ".png",
                Remaining = Remaining(job, state.now),
                VisitClick = button => OnQueueVisit(job),
                RecallClick = button => OnQueueRecall(job)
            };

            vm.QueueRows.Add(row);
        }
    }

    /// <summary>Visit the job's territory if the resource still exists.</summary>
    /// <param name="job">Displayed job.</param>
    /// <returns>Whether the territory opened.</returns>
    private bool OnQueueVisit(ManorPoint job)
    {
        if (!state.queues.Exists(p => p.id == job.id && p.owner == job.owner) || !Visit(job.owner))
            return false;

        Hide(Page.Queue);

        return true;
    }

    /// <summary>Recheck the job after any queue reorder.</summary>
    /// <param name="job">Displayed job.</param>
    /// <returns>Whether the confirmation opened.</returns>
    private bool OnQueueRecall(ManorPoint job)
    {
        int index = state.queues.FindIndex(p => p.id == job.id && p.owner == job.owner);
        if (index < 0)
            return false;

        OpenPoint(index, Page.Recall);

        return true;
    }

    /// <summary>Play the appropriate card feedback after a successful transaction.</summary>
    /// <param name="insert">True for displacement by an incoming raider.</param>
    private void PlayKick(bool insert = false)
    {
        cardOverlay.gameObject.SetActive(true);
        cardEffect.Initialize(true);
        cardOpened = Time.unscaledTimeAsDouble;
        var track = cardEffect.AnimationState.SetAnimation(0, insert ? insertClip : kickClip, false);
        track.Complete += OnCardComplete;
    }

    /// <summary>Allow manual dismissal after the original one-second delay.</summary>
    private void OnSkipCard()
    {
        if (Time.unscaledTimeAsDouble - cardOpened > 1)
            HideCardEffect();
    }

    /// <summary>Close on the actual Spine completion.</summary>
    /// <param name="track">Completed animation.</param>
    private void OnCardComplete(Spine.TrackEntry track)
    {
        track.Complete -= OnCardComplete;
        cardOverlay.gameObject.SetActive(false);
    }

    /// <summary>Release the current track when skipped or closed.</summary>
    private void HideCardEffect()
    {
        if (cardOverlay.gameObject.activeSelf)
        {
            var track = cardEffect.AnimationState.GetCurrent(0);
            if (track != null)
                track.Complete -= OnCardComplete;

            cardEffect.AnimationState.ClearTracks();
            cardOverlay.gameObject.SetActive(false);
        }
    }
}
