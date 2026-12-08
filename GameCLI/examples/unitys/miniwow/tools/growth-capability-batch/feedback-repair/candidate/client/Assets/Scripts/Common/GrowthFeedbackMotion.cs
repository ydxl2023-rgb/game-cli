using UnityEngine;

/// <summary>Stable native state identity for the original TipsBar transition.</summary>
public static class GrowthFeedbackAnimationNames
{
    /// <summary>Native state created from the original TipsBar.in curves.</summary>
    public const string entrance = "GrowthFeedbackIn";
}

/// <summary>Plays the original two-second TipsBar transition without owning any gameplay state.</summary>
public sealed class GrowthFeedbackMotion : MonoBehaviour
{
    /// <summary>Page-owned native playback, disabled with the actual feedback owner.</summary>
    [SerializeField]
    private Animator motion;

    /// <summary>Replays the source transition after the owning Widget has projected its current message.</summary>
    public void Play()
    {
        gameObject.SetActive(true);
        motion.enabled = true;
        motion.Rebind();
        motion.Play(GrowthFeedbackAnimationNames.entrance, 0, 0f);
        motion.Update(0f);
    }

    /// <summary>Closes the presentation when its actual native transition has completed.</summary>
    private void Update()
    {
        if (motion.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
            gameObject.SetActive(false);
    }

    /// <summary>Stops playback when the tip finishes or its owning page closes.</summary>
    private void OnDisable()
    {
        motion.enabled = false;
    }
}
