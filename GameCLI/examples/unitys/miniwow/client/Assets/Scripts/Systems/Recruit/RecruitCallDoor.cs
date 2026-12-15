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

    /// <summary>Source invalidLabel and information controls animated during a pool replacement.</summary>
    [SerializeField]
    private UnityEngine.UI.Graphic[] fading;

    /// <summary>Projection scheduled for the instant the two door leaves are closed.</summary>
    private System.Action swap;

    /// <summary>Whether repeated village notifications must wait until the door closes.</summary>
    /// <returns>True while the previous projection is still visible.</returns>
    public bool WaitingForSwap()
    {
        return swap != null;
    }

    /// <summary>Plays only the opening half for a first view of the pool.</summary>
    /// <param name="first">Whether the pool is new to this session.</param>
    public void Show(bool first)
    {
        inputMask.SetActive(first);
        gameObject.SetActive(first);
        if (first)
            Play(.5f);
    }

    /// <summary>Starts a full closure and schedules the already committed pool projection.</summary>
    /// <param name="refresh">Projection using the latest durable village state.</param>
    public void PlayReplacement(System.Action refresh)
    {
        gameObject.SetActive(true);
        inputMask.SetActive(true);
        swap = refresh;
        Play(0);
    }

    /// <summary>Releases pending work and restores the two source transition targets on close.</summary>
    private void OnDisable()
    {
        swap = null;
        inputMask.SetActive(false);
        Fade(1);
    }

    /// <summary>Follows the same stretching doorway that blocks input, including the lower action row.</summary>
    private void FitDoor()
    {
        var bounds = (RectTransform)inputMask.transform;
        // The outer mesh includes transparent bevels. In the closed pose the inner wood spans
        // 432 source units vertically and the two side extensions cover at least 864 horizontally.
        float scale = Mathf.Max(bounds.rect.width / 864f, bounds.rect.height / 432f);
        graphic.rectTransform.localPosition = bounds.localPosition;
        graphic.rectTransform.localScale = Vector3.one * scale;
    }

    /// <summary>Recompute the cover if the viewport changes while this track is active.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (graphic && inputMask && isActiveAndEnabled)
            FitDoor();
    }

    /// <summary>Samples the original Spine track immediately to prevent a frame of setup pose.</summary>
    /// <param name="offset">Original track position in seconds.</param>
    private void Play(float offset)
    {
        StopAllCoroutines();
        FitDoor();
        graphic.Initialize(false);
        graphic.UpdateTiming = UpdateTiming.ManualUpdate;
        graphic.AnimationState.ClearTracks();
        graphic.Skeleton.SetToSetupPose();
        var track = graphic.AnimationState.SetAnimation(0, RecruitCallDoorAnimationNames.entrance, false);
        track.TrackTime = offset;
        graphic.Update(0);
        StartCoroutine(Reveal(track, offset == 0));
    }

    /// <summary>Applies the source alpha without writing the configured label colors.</summary>
    /// <param name="alpha">Interpolated opacity of the invalid timer and info graphic.</param>
    private void Fade(float alpha)
    {
        foreach (var part in fading)
            part.canvasRenderer.SetAlpha(alpha);
    }

    /// <summary>Follows the rendered Spine time through closure and the original QuadOut fades.</summary>
    /// <param name="track">Live, non-looping door track.</param>
    /// <param name="replacement">Whether the complete transition was requested.</param>
    /// <returns>Frame-by-frame presentation until the original track ends.</returns>
    private IEnumerator Reveal(Spine.TrackEntry track, bool replacement)
    {
        while (true)
        {
            float elapsed = track.TrackTime;
            if (replacement)
            {
                float outTime = 1 - Mathf.Clamp01(elapsed / .125f);
                float inTime = 1 - Mathf.Clamp01((elapsed - 1.125f) / .125f);
                Fade(outTime * outTime + 1 - inTime * inTime);
                if (swap != null && elapsed >= .5f)
                {
                    var refresh = swap;
                    swap = null;
                    refresh();
                }
            }

            if (elapsed >= track.Animation.Duration)
                break;

            yield return null;
            // Never skip the short closing keys after the save or a costly skeleton upload.
            graphic.Update(Mathf.Min(Time.deltaTime, 1f / 24f));
        }

        gameObject.SetActive(false);
    }
}
