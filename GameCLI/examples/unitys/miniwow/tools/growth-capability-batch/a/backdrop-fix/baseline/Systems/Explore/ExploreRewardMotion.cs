using UnityEngine;

/// <summary>Stable original common-reward animation names.</summary>
public static class ExploreRewardAnimationNames
{
    /// <summary>Original common reward-panel arrival.</summary>
    public const string panel = "ExploreRewardPanelIn";

    /// <summary>Original common reward-item arrival.</summary>
    public const string item = "ExploreRewardItemIn";
}

/// <summary>Plays only the native baked original reward arrival and releases it with its actual owner.</summary>
public sealed class ExploreRewardMotion : MonoBehaviour
{
    /// <summary>Native original-track animation owned by this object.</summary>
    [SerializeField]
    private Animation motion;

    /// <summary>One of the formal original-track clip names.</summary>
    [SerializeField]
    private string clipName;

    /// <summary>Starts the source transition only when the actual overlay or list item becomes visible.</summary>
    private void OnEnable()
    {
        motion.Stop();
        motion.Play(clipName);
    }

    /// <summary>Stops native playback with the owner; no callbacks or economic work survive.</summary>
    private void OnDisable()
    {
        motion.Stop();
    }
}
