using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the original Rebirthing controller page without owning a revival clock.</summary>
public sealed class HomeGraveyardBubble : MonoBehaviour
{
    /// <summary>Original radial progress artwork bound by the native author.</summary>
    [SerializeField]
    private Image progress;

    /// <summary>Reads the actual persisted start and end from one revival identity.</summary>
    /// <param name="visit">Actual current visit.</param>
    /// <param name="now">Current UTC ticks used for display only.</param>
    public void Invalidate(GraveyardVisitSave visit, long now)
    {
        progress.fillAmount = visit.endTicks <= visit.startTicks ? 1
            : Mathf.Clamp01((float)((now - visit.startTicks) / (double)(visit.endTicks - visit.startTicks)));
    }
}
