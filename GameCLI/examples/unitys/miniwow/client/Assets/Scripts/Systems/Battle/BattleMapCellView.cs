using UnityEngine;
using UnityEngine.UI;

/// <summary>Recovered fixed map-cell transition names.</summary>
public static class BattleMapCellAnimationNames
{
    /// <summary>Original fixed icon and caption entrance.</summary>
    public const string entrance = "MapCellIn";

    /// <summary>Original repeating icon and subtitle movement.</summary>
    public const string idle = "MapCellIdle";
}

/// <summary>Owns the overlapping native fixed-cell clips and source auto-sized caption relation.</summary>
public sealed class BattleMapCellView : MonoBehaviour
{
    /// <summary>Native source clips on separate presentation layers.</summary>
    [SerializeField]
    private Animation motion;

    /// <summary>Localized scene label populated by the existing Widget binding.</summary>
    [SerializeField]
    private Text sceneName;

    /// <summary>Localized next-stage label populated by the existing Widget binding.</summary>
    [SerializeField]
    private Text stageName;

    /// <summary>Original subtitle backing with a width relation to the caption.</summary>
    [SerializeField]
    private RectTransform stageBacking;

    /// <summary>Elapsed time owned by this visible map instance.</summary>
    private float elapsed = -1;

    /// <summary>Whether the source half-second idle handoff has occurred.</summary>
    private bool idleStarted;

    /// <summary>Restarts on page activation or when a region makes the stopped cell visible again.</summary>
    /// <returns>Whether the authored entrance clip started.</returns>
    public bool Open()
    {
        motion.Stop();
        motion[BattleMapCellAnimationNames.entrance].layer = 0;
        motion[BattleMapCellAnimationNames.idle].layer = 1;
        elapsed = 0;
        idleStarted = false;

        return motion.Play(BattleMapCellAnimationNames.entrance, PlayMode.StopAll);
    }

    /// <summary>Stops this instance's clips when the owning page closes.</summary>
    private void OnDisable()
    {
        elapsed = -1;
        motion.Stop();
    }

    /// <summary>Starts idle at the original delay without interrupting the remaining caption fade.</summary>
    private void Update()
    {
        if (elapsed < 0 || idleStarted)
            return;

        elapsed += Time.deltaTime;
        if (elapsed < .5f)
            return;

        idleStarted = true;
        motion.Play(BattleMapCellAnimationNames.idle, PlayMode.StopSameLayer);
    }

    /// <summary>Preserves the source caption pivots and six-pixel backing width relation.</summary>
    private void LateUpdate()
    {
        const float designUnits = 1.5f;
        sceneName.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            sceneName.preferredWidth + 4 * designUnits);
        stageName.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            stageName.preferredWidth + 4 * designUnits);
        stageBacking.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            stageName.rectTransform.rect.width + 6 * designUnits);
    }


}
