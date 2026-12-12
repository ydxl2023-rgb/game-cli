using System;
using UnityEngine;

/// <summary>Samples one recovered number transition on the independent unscaled UI clock.</summary>
public sealed class BattleNumberIndicator : MonoBehaviour
{
    /// <summary>One original custom-eased position track using the source sampled curve contract.</summary>
    [Serializable]
    private sealed class CustomMotion
    {
        /// <summary>Original transition start time.</summary>
        [SerializeField] private float start;

        /// <summary>Original track duration.</summary>
        [SerializeField] private float duration;

        /// <summary>Source start position converted to canvas units.</summary>
        [SerializeField] private Vector2 from;

        /// <summary>Source end position converted to canvas units.</summary>
        [SerializeField] private Vector2 to;

        /// <summary>Source201sample custom curve sorted by X.</summary>
        [SerializeField] private Vector2[] points;

        /// <summary>Applies the source upper-segment extrapolation instead of standard curve interpolation.</summary>
        /// <param name="time">Independent UI elapsed time.</param>
        /// <param name="target">Original logical-XY motion owner.</param>
        public void Apply(float time, RectTransform target)
        {
            if (time < start || time > start + duration)
                return;
            float progress = Mathf.Clamp01((time - start) / duration);
            int low = 0;
            int high = points.Length - 1;
            int current = 0;
            while (low != high)
            {
                current = low + (high - low) / 2;
                float x = points[current].x;
                if (progress == x)
                    break;
                if (progress > x)
                {
                    if (low == current)
                    {
                        current = high;
                        break;
                    }
                    low = current;
                }
                else
                {
                    if (high == current)
                    {
                        current = low;
                        break;
                    }
                    high = current;
                }
            }
            Vector2 first = points[current];
            Vector2 next = current == points.Length - 1 ? Vector2.one : points[current + 1];
            float slope = (next.y - first.y) / (next.x - first.x);
            if (float.IsNaN(slope))
                slope = 0;
            float value = first.y + (progress - first.x) * slope;
            target.anchoredPosition = Vector2.LerpUnclamped(from, to, value);
        }
    }

    /// <summary>Original transition authored as a native legacy animation asset.</summary>
    [SerializeField] private AnimationClip transition;

    /// <summary>Resizable numeric bitmap child, absent for image-based dodge.</summary>
    [SerializeField] private BattleBitmapText number;

    /// <summary>Original dynamic-font title, absent for numeric and image components.</summary>
    [SerializeField] private BattleDynamicText title;

    /// <summary>Original Debuff controller-page color, independently authored from the source gear.</summary>
    [SerializeField]
    private Color harmfulBuffColor;

    /// <summary>Whether an XY tween resets logical position after a pivot-preserving title resize.</summary>
    [SerializeField] private bool positionTweened;

    /// <summary>Pivot-centered child whose scale is animated.</summary>
    [SerializeField] private RectTransform content;

    /// <summary>Initial original child size in canvas units.</summary>
    [SerializeField] private Vector2 originalSize;

    /// <summary>Whether source XY already denotes the pivot anchor.</summary>
    [SerializeField] private bool pivotAsAnchor;

    /// <summary>Native initial alpha restored on pool checkout.</summary>
    [SerializeField] private CanvasGroup opacity;

    /// <summary>Native initial child scale restored on pool checkout.</summary>
    [SerializeField] private Vector2 originalScale;

    /// <summary>Original logical XY owner, separate from the content's dynamic pivot offset.</summary>
    [SerializeField] private RectTransform motion;

    /// <summary>Source custom curves whose upper-segment sampling cannot be expressed by ordinary Hermite interpolation.</summary>
    [SerializeField] private CustomMotion[] customMotion;

    /// <summary>Owner callback consumed exactly once before invoking it.</summary>
    private Action<BattleNumberIndicator> completed;

    /// <summary>Unscaled birth time after the component guards finish.</summary>
    private double born;

    /// <summary>Frame on which the source component was shown.</summary>
    private int shownFrame;

    /// <summary>Whether this checkout still owns animation completion.</summary>
    private bool playing;

    /// <summary>Restores package defaults, then assigns the dynamic title after starting the transition.</summary>
    /// <param name="value">Formatted number; ignored by an image component.</param>
    /// <param name="callback">Owner-scoped deferred return to the matching source pool.</param>
    /// <param name="style">Optional frozen original state title overrides.</param>
    public void Begin(string value, Action<BattleNumberIndicator> callback, FightBuffPresentation style = null)
    {
        content.sizeDelta = originalSize;
        content.anchoredPosition = pivotAsAnchor ? Vector2.zero
            : new Vector2(originalSize.x * .5f, -originalSize.y * .5f);
        content.localScale = new Vector3(originalScale.x, originalScale.y, 1);
        opacity.alpha = 1;
        completed = callback;
        born = Time.unscaledTimeAsDouble;
        shownFrame = Time.frameCount;
        playing = true;
        Sample(0);
        if (number)
            number.SetText(value);
        if (title)
        {
            if (style == null)
                title.SetText(value);
            else
            {
                Color tint = style.beneficial ? title.color : harmfulBuffColor;
                if (!string.IsNullOrEmpty(style.color))
                {
                    string sourceColor = style.color.StartsWith("#") ? style.color : "#" + style.color;
                    if (!ColorUtility.TryParseHtmlString(sourceColor, out tint))
                        throw new InvalidOperationException("Invalid frozen state title color: " + style.color);
                }

                title.SetStyledText(value, style.size, tint);
            }
        }
        gameObject.SetActive(true);
    }

    /// <summary>Samples native channels and the original custom-ease position contract.</summary>
    /// <param name="elapsed">Independent UI time since component acquisition.</param>
    public void Sample(float elapsed)
    {
        transition.SampleAnimation(gameObject, Mathf.Min(elapsed, transition.length));
        foreach (var track in customMotion)
            track.Apply(elapsed, motion);
    }

    /// <summary>Advances the source UI transition independently of lane playback speed.</summary>
    private void Update()
    {
        if (!playing || Time.frameCount == shownFrame)
            return;
        float elapsed = (float)(Time.unscaledTimeAsDouble - born);
        if (!pivotAsAnchor && positionTweened)
            content.anchoredPosition = new Vector2(content.sizeDelta.x * .5f, -content.sizeDelta.y * .5f);
        Sample(elapsed);
        if (elapsed < transition.length)
            return;
        var callback = completed;
        completed = null;
        playing = false;
        callback?.Invoke(this);
    }

    /// <summary>Removes the retiring owner's callback before any future checkout.</summary>
    private void OnDisable()
    {
        completed = null;
        playing = false;
    }

}
