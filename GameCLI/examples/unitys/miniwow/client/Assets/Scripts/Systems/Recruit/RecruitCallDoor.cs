using System.Collections;
using Spine.Unity;
using UnityEngine;

/// <summary>Original summon-door track name.</summary>
public static class RecruitCallDoorAnimationNames
{
    /// <summary>Original door entrance animation.</summary>
    public const string entrance = "animation";
}

/// <summary>Plays the original first-view door from its source half-second offset and then releases input.</summary>
public sealed class RecruitCallDoor : MonoBehaviour
{
    /// <summary>Recovered original summon-door skeleton.</summary>
    [SerializeField]
    private SkeletonGraphic graphic;

    /// <summary>Original full-page input mask released when the door finishes.</summary>
    [SerializeField]
    private GameObject inputMask;

    /// <summary>Owned source entrance timeline.</summary>
    private Coroutine reveal;

    /// <summary>Replays the original full door when an accepted refresh replaces the candidate pool.</summary>
    public void PlayReplacement()
    {
        gameObject.SetActive(true);
        if (reveal != null)
            StopCoroutine(reveal);

        inputMask.SetActive(true);
        graphic.Initialize(false);
        var track = graphic.AnimationState.SetAnimation(0, RecruitCallDoorAnimationNames.entrance, false);
        reveal = StartCoroutine(Reveal(track.Animation.Duration));
    }

    /// <summary>Starts the source first-view entrance rather than leaving its closed setup pose on screen.</summary>
    private void OnEnable()
    {
        inputMask.SetActive(true);
        graphic.Initialize(false);
        var track = graphic.AnimationState.SetAnimation(0, RecruitCallDoorAnimationNames.entrance, false);
        track.TrackTime = .5f;
        reveal = StartCoroutine(Reveal(Mathf.Max(0, track.Animation.Duration - .5f)));
    }

    /// <summary>Cancels only this visible page's door timer.</summary>
    private void OnDisable()
    {
        if (reveal != null)
            StopCoroutine(reveal);

        reveal = null;
        inputMask.SetActive(false);
    }

    /// <summary>Hides the completed original entrance and releases its source input mask.</summary>
    /// <param name="seconds">Remaining duration of the recovered animation.</param>
    /// <returns>The page-owned presentation operation.</returns>
    private IEnumerator Reveal(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);

        reveal = null;
        inputMask.SetActive(false);
        gameObject.SetActive(false);
    }
}
