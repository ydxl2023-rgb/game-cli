using System;
using UnityEngine;

/// <summary>Original random-result page entrance tracks, frozen by native authoring from the source transition.</summary>
public sealed class BattleSettlementEntrance : MonoBehaviour
{
    /// <summary>Source transform/opacity track kinds used by this page.</summary>
    public enum TrackKind
    {
        /// <summary>Original local-position track.</summary>
        Position,

        /// <summary>Original local-scale track.</summary>
        Scale,

        /// <summary>Original opacity track.</summary>
        Opacity
    }

    /// <summary>One original page entrance track.</summary>
    [Serializable]
    public sealed class Track
    {
        /// <summary>Actual native authored target.</summary>
        public RectTransform target;

        /// <summary>Original opacity target when applicable.</summary>
        public CanvasGroup opacity;

        /// <summary>Original supported track type.</summary>
        public TrackKind kind;

        /// <summary>Original start time.</summary>
        public float delay;

        /// <summary>Original tween duration; zero denotes a source set-value item.</summary>
        public float duration;

        /// <summary>Original FairyGUI ease number.</summary>
        public int ease;

        /// <summary>Native start values.</summary>
        public Vector2 from;

        /// <summary>Native final values.</summary>
        public Vector2 to;
    }

    /// <summary>Exact authored in-transition tracks.</summary>
    [SerializeField]
    private Track[] tracks;

    /// <summary>Elapsed time independent of combat speed.</summary>
    private float elapsed;

    /// <summary>Restarts this source entrance only when its actual page opens.</summary>
    private void OnEnable()
    {
        elapsed = 0;
        Tick();
    }

    /// <summary>Advances this visible page's owned transition.</summary>
    private void Update()
    {
        elapsed += Time.deltaTime;
        Tick();
    }

    /// <summary>Applies original tracks in their declared order, preserving set-value and tween overlap.</summary>
    private void Tick()
    {
        if (tracks == null)
            return;

        foreach (var track in tracks)
        {
            if (elapsed < track.delay)
                continue;

            float progress = track.duration > 0 ? Mathf.Clamp01((elapsed - track.delay) / track.duration) : 1;
            var value = Vector2.LerpUnclamped(track.from, track.to, Ease(progress, track.ease));
            if (track.kind == TrackKind.Position)
                track.target.anchoredPosition = value;
            else if (track.kind == TrackKind.Scale)
                track.target.localScale = new Vector3(value.x, value.y, 1);
            else
                track.opacity.alpha = value.x;
        }
    }

    /// <summary>Original ease types used by the decoded result-page in transition.</summary>
    /// <param name="value">Clamped original progress.</param>
    /// <param name="kind">FairyGUI ease number.</param>
    /// <returns>The original eased value.</returns>
    private static float Ease(float value, int kind)
    {
        if (kind == 5)
            return value * (2 - value);
        if (kind == 17)
            return value == 1 ? 1 : 1 - Mathf.Pow(2, -10 * value);
        if (kind == 26)
        {
            float shifted = value - 1;
            const float overshoot = 1.70158f;

            return 1 + (overshoot + 1) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }

        return value;
    }
}
