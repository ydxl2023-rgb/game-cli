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

    /// <summary>Blend local illumination with the world's daylight weight.</summary>
    /// <param name="daylight">Zero at night and one in daylight.</param>
    /// <param name="blend">Frame interpolation weight.</param>
    public void Apply(float daylight, float blend)
    {
        fireLight.intensity = Mathf.Lerp(fireLight.intensity, nightIntensity * (1f - daylight), blend);
        fireLight.enabled = fireLight.intensity > 0.01f;
        fillLight.intensity = Mathf.Lerp(fillLight.intensity, fillIntensity * (1f - daylight), blend);
        fillLight.enabled = fillLight.intensity > 0.01f;
    }

    /// <summary>Keep flames aligned with the world presentation clock.</summary>
    /// <param name="paused">Whether particles should stop advancing.</param>
    public void SetPaused(bool paused)
    {
        if (paused)
            flames.Pause(false);
        else
            flames.Play(false);
    }
}
