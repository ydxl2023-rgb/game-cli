using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the original large Boss bar with its immediate red layer and independent linear trailing fill.</summary>
public sealed class BattleBossHealthIndicator : MonoBehaviour
{
    /// <summary>Original animated bar artwork underneath the immediate red layer.</summary>
    [SerializeField]
    private Image trail;

    /// <summary>Original immediate current-health artwork above the animated bar.</summary>
    [SerializeField]
    private Image red;

    /// <summary>Current displayed source health, retained when a tween is interrupted.</summary>
    private float displayedHealth;

    /// <summary>Current source maximum frozen with the report.</summary>
    private int maximum;

    /// <summary>Last authoritative health consumed synchronously from the current Boss.</summary>
    private int currentHealth;

    /// <summary>Native source half-second UI tween.</summary>
    private Tween transition;

    /// <summary>Source UI time of the current attribute notification.</summary>
    private double changedAtUi;

    /// <summary>Initializes a new Boss binding before its independent HUD reveal.</summary>
    /// <param name="current">Opening health from the frozen report.</param>
    /// <param name="maximumHealth">Frozen health ceiling.</param>
    public void Attach(int current, int maximumHealth)
    {
        Stop();
        maximum = maximumHealth;
        currentHealth = current;
        SetDisplayed(current);
        red.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0;
    }

    /// <summary>Applies the original immediate red update and half-second interrupted-value continuation.</summary>
    /// <param name="current">Authoritative health already consumed from the report.</param>
    /// <param name="maximumHealth">Frozen maximum supplied by the current Boss.</param>
    public void ChangeHealth(int current, int maximumHealth)
    {
        Sample();
        transition?.Kill(false);
        maximum = maximumHealth;
        currentHealth = current;
        red.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0;
        changedAtUi = Time.unscaledTimeAsDouble;
        transition = DOTween.To(() => displayedHealth, SetDisplayed, current, .5f)
            .SetEase(Ease.Linear).SetUpdate(UpdateType.Manual).SetTarget(this);
    }

    /// <summary>Retires native callbacks synchronously when this page releases its Boss binding.</summary>
    public void Stop()
    {
        transition?.Kill(false);
        transition = null;
    }

    /// <summary>Samples source UI time even while the delayed Boss HUD remains visually hidden.</summary>
    public void Tick()
    {
        Sample();
    }

    /// <summary>Cancels independent UI animation when the current HUD or fight page is hidden.</summary>
    private void OnDisable()
    {
        Stop();
    }

    /// <summary>Uses the target's native single-tween Goto contract instead of its quantized realtime independent delta.</summary>
    private void Sample()
    {
        if (transition != null && transition.IsActive())
            transition.Goto((float)(Time.unscaledTimeAsDouble - changedAtUi), false);
    }

    /// <summary>Updates only the source animated lower layer.</summary>
    /// <param name="value">Interpolated source health on the UI clock.</param>
    private void SetDisplayed(float value)
    {
        displayedHealth = value;
        trail.fillAmount = maximum > 0 ? Mathf.Clamp01(value / maximum) : 0;
    }
}
