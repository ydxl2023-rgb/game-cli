using UnityEngine;

/// <summary>Authored fire particles and local light controlled by world presentation.</summary>
public sealed class CampfireView : MonoBehaviour
{
    /// <summary>Warm point light without realtime shadows.</summary>
    [SerializeField]
    private Light fireLight;

    /// <summary>Soft overhead light covering the surrounding clearing.</summary>
    [SerializeField]
    private Light fillLight;

    /// <summary>Overhead illumination at full night.</summary>
    [SerializeField]
    private float fillIntensity = 100f;

    /// <summary>Looping flame particles.</summary>
    [SerializeField]
    private ParticleSystem flames;

    /// <summary>Light intensity at full night.</summary>
    [SerializeField]
    private float nightIntensity = 3f;

    /// <summary>Intensity multiplier derived from committed fuel.</summary>
    private float warmth;

    /// <summary>Base local scale of the authored flame.</summary>
    private Vector3 size;

    /// <summary>Original radius of the broad ground light.</summary>
    private float reach;

    /// <summary>Drive flame height, light radius and brightness without allocating materials.</summary>
    /// <param name="fraction">Remaining fraction, zero while extinguished.</param>
    public void SetFuel(float fraction)
    {
        warmth = fraction > 0f ? Mathf.Lerp(0.28f, 1f, fraction) : 0f;
        if (warmth > 0f)
        {
            flames.transform.localScale = size * Mathf.Lerp(0.4f, 1f, fraction);
            fillLight.range = reach * Mathf.Lerp(0.55f, 1f, fraction);
            if (!flames.isPlaying)
                flames.Play(true);
        }
        else
            flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>Blend local illumination with the world's daylight weight.</summary>
    /// <param name="daylight">Zero at night and one in daylight.</param>
    /// <param name="blend">Frame interpolation weight.</param>
    public void Apply(float daylight, float blend)
    {
        fireLight.intensity = Mathf.Lerp(fireLight.intensity, nightIntensity * warmth * (1f - daylight), blend);
        fireLight.enabled = fireLight.intensity > 0.01f;
        fillLight.intensity = Mathf.Lerp(fillLight.intensity, fillIntensity * warmth * (1f - daylight), blend);
        fillLight.enabled = fillLight.intensity > 0.01f;
    }

    /// <summary>Keep flames aligned with the world presentation clock.</summary>
    /// <param name="paused">Whether particles should stop advancing.</param>
    public void SetPaused(bool paused)
    {
        if (paused && warmth > 0f)
            flames.Pause(true);
        else if (warmth > 0f)
            flames.Play(true);
    }

    /// <summary>Wait for the persisted fuel before playing scene effects.</summary>
    private void Awake()
    {
        size = flames.transform.localScale;
        reach = fillLight.range;
        flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        fireLight.enabled = false;
        fillLight.enabled = false;
        fireLight.intensity = 0f;
        fillLight.intensity = 0f;
    }
}
