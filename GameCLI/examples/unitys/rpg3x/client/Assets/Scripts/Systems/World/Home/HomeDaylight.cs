using System;
using Oathx.Battle;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Scene-owned daylight presentation driven by logical calendar samples.</summary>
public sealed class HomeDaylight : IDisposable
{
    /// <summary>Home directional light reused as sunlight and moonlight.</summary>
    private readonly Light sun;

    /// <summary>Configured calendar phase boundaries.</summary>
    private readonly HomeWorldConfigure configure;

    /// <summary>Authored daylight intensity.</summary>
    private readonly float dayIntensity;

    /// <summary>Authored daylight color.</summary>
    private readonly Color dayColor;

    /// <summary>Authored sun orientation restored when Home closes.</summary>
    private readonly Quaternion originalRotation;

    /// <summary>Authored shadow strength.</summary>
    private readonly float dayShadowStrength;

    /// <summary>Original ambient mode restored on shutdown.</summary>
    private readonly AmbientMode ambientMode;

    /// <summary>Authored ambient color.</summary>
    private readonly Color dayAmbient;

    /// <summary>Original sky material, never modified.</summary>
    private readonly Material originalSky;

    /// <summary>Private sky material used for exposure changes.</summary>
    private readonly Material sky;

    /// <summary>Authored sky exposure.</summary>
    private readonly float dayExposure;

    /// <summary>Authored reflection intensity.</summary>
    private readonly float dayReflection;

    /// <summary>Daylight weight from the last calendar sample.</summary>
    private float daylight;

    /// <summary>Warm dusk weight from the last calendar sample.</summary>
    private float twilight;

    /// <summary>Sun or moon direction resolved from the logical minute.</summary>
    private Quaternion targetRotation;

    /// <summary>Capture scene settings and apply the configured initial hour.</summary>
    /// <param name="directionalLight">Home scene sun.</param>
    /// <param name="configuration">Logical phase boundaries.</param>
    public HomeDaylight(Light directionalLight, HomeWorldConfigure configuration)
    {
        sun = directionalLight;
        configure = configuration;
        dayIntensity = sun.intensity;
        dayColor = sun.color;
        originalRotation = sun.transform.rotation;
        dayShadowStrength = sun.shadowStrength;
        ambientMode = RenderSettings.ambientMode;
        dayAmbient = RenderSettings.ambientLight;
        dayReflection = RenderSettings.reflectionIntensity;
        originalSky = RenderSettings.skybox;
        if (originalSky && originalSky.HasProperty("_Exposure"))
        {
            sky = new Material(originalSky);
            dayExposure = sky.GetFloat("_Exposure");
            RenderSettings.skybox = sky;
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        Sample(configure.startHour);
        Apply(1f);
    }

    /// <summary>Consume a calendar sample without advancing game time.</summary>
    /// <param name="value">Authoritative minute sample.</param>
    public void SetTime(WorldTime value)
    {
        Sample(value.hour + value.minute / 60f);
    }

    /// <summary>Smooth presentation between minute samples.</summary>
    /// <param name="deltaTime">Display frame duration.</param>
    public void Update(float deltaTime)
    {
        Apply(1f - Mathf.Exp(-deltaTime * 8f));
    }

    /// <summary>Restore all changed scene settings and release the private sky.</summary>
    public void Dispose()
    {
        if (sun)
        {
            sun.intensity = dayIntensity;
            sun.color = dayColor;
            sun.transform.rotation = originalRotation;
            sun.shadowStrength = dayShadowStrength;
        }

        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientLight = dayAmbient;
        RenderSettings.reflectionIntensity = dayReflection;
        RenderSettings.skybox = originalSky;
        if (sky)
            UnityEngine.Object.Destroy(sky);
    }

    /// <summary>Resolve continuous daylight and dusk weights.</summary>
    /// <param name="hour">Hour within the current game day.</param>
    private void Sample(float hour)
    {
        float dayLength = configure.nightStartHour - configure.dayStartHour;
        float elapsed = Mathf.Repeat(hour - configure.dayStartHour, 24f);
        bool isDay = elapsed < dayLength;
        float progress = isDay ? elapsed / dayLength : (elapsed - dayLength) / (24f - dayLength);
        float elevation = 12f + Mathf.Sin(progress * Mathf.PI) * (isDay ? 60f : 35f);
        float azimuth = originalRotation.eulerAngles.y - 90f + progress * 180f + (isDay ? 0f : 180f);
        targetRotation = Quaternion.Euler(elevation, azimuth, 0f);

        if (hour >= configure.dayStartHour && hour < configure.duskStartHour)
        {
            daylight = Mathf.SmoothStep(0f, 1f, hour - configure.dayStartHour);
            twilight = Mathf.Sin(daylight * Mathf.PI) * 0.65f;
        }
        else if (hour >= configure.duskStartHour && hour < configure.nightStartHour)
        {
            float duskProgress = (hour - configure.duskStartHour)
                / (configure.nightStartHour - configure.duskStartHour);
            daylight = 1f - Mathf.SmoothStep(0f, 1f, duskProgress);
            twilight = Mathf.Sin(duskProgress * Mathf.PI);
        }
        else
        {
            daylight = 0f;
            twilight = 0f;
        }
    }

    /// <summary>Blend directional, ambient, sky and reflection lighting.</summary>
    /// <param name="blend">Presentation interpolation weight.</param>
    private void Apply(float blend)
    {
        var moon = new Color(0.6f, 0.7f, 1f);
        var dusk = new Color(1f, 0.48f, 0.22f);
        var color = Color.Lerp(Color.Lerp(moon, dayColor, daylight), dusk, twilight * 0.8f);
        var ambient = Color.Lerp(new Color(0.18f, 0.22f, 0.32f), dayAmbient, daylight);
        ambient = Color.Lerp(ambient, new Color(0.25f, 0.14f, 0.13f), twilight * 0.6f);
        sun.intensity = Mathf.Lerp(sun.intensity, dayIntensity * Mathf.Lerp(0.28f, 1f, daylight), blend);
        sun.color = Color.Lerp(sun.color, color, blend);
        sun.transform.rotation = Quaternion.Slerp(sun.transform.rotation, targetRotation, blend);
        sun.shadowStrength = Mathf.Lerp(sun.shadowStrength,
            dayShadowStrength * Mathf.Lerp(0.45f, 1f, daylight), blend);
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, ambient, blend);
        RenderSettings.reflectionIntensity = Mathf.Lerp(RenderSettings.reflectionIntensity,
            dayReflection * Mathf.Lerp(0.12f, 1f, daylight), blend);
        if (sky)
            sky.SetFloat("_Exposure", Mathf.Lerp(sky.GetFloat("_Exposure"),
                dayExposure * Mathf.Lerp(0.08f, 1f, daylight), blend));
    }
}
