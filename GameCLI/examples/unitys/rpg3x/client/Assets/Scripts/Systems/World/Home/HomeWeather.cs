using System;
using Oathx.Battle;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>One daily precipitation window in a season, in game minutes.</summary>
public sealed class HomeWeatherPeriod
{
    /// <summary>Calendar season.</summary>
    public WorldSeason season { get; set; }

    /// <summary>Minute of day when precipitation starts.</summary>
    public int startMinute { get; set; }

    /// <summary>Time from the first drop to the last.</summary>
    public int duration { get; set; }

    /// <summary>Normalized maximum density.</summary>
    public float peak { get; set; }

    /// <summary>Select snow accumulation instead of rain and wet ground.</summary>
    public bool snow { get; set; }

    /// <summary>Time for the last snow to disappear after snowfall.</summary>
    public int meltMinutes { get; set; }

    /// <summary>Game minutes from the end of rain to completely dry ground.</summary>
    public int dryMinutes { get; set; }
}

/// <summary>Home precipitation and surface coverage reconstructed from the world clock.</summary>
public sealed class HomeWeather : IDisposable
{
    /// <summary>Maximum number of camera-local precipitation quads.</summary>
    private const int capacity = 960;

    /// <summary>Grass, broad leaves, ochre leaves, purple leaves and pine needles, in calendar order.</summary>
    private static readonly Vector4[][] palettes =
    {
        new[]
        {
            new Vector4(0.32f, 0.52f, 0.18f, 1f), new Vector4(0.36f, 0.58f, 0.18f, 1f),
            new Vector4(0.55f, 0.65f, 0.23f, 1f), new Vector4(0.70f, 0.39f, 0.49f, 1f),
            new Vector4(0.21f, 0.43f, 0.28f, 1f)
        },
        new[]
        {
            new Vector4(0.15f, 0.42f, 0.20f, 1f), new Vector4(0.18f, 0.43f, 0.17f, 1f),
            new Vector4(0.36f, 0.50f, 0.16f, 1f), new Vector4(0.16f, 0.38f, 0.29f, 1f),
            new Vector4(0.12f, 0.31f, 0.25f, 1f)
        },
        new[]
        {
            new Vector4(0.55f, 0.40f, 0.15f, 1f), new Vector4(0.74f, 0.29f, 0.08f, 1f),
            new Vector4(0.85f, 0.51f, 0.09f, 1f), new Vector4(0.58f, 0.16f, 0.10f, 1f),
            new Vector4(0.35f, 0.36f, 0.13f, 1f)
        },
        new[]
        {
            new Vector4(0.39f, 0.40f, 0.33f, 1f), new Vector4(0.35f, 0.43f, 0.47f, 1f),
            new Vector4(0.47f, 0.45f, 0.37f, 1f), new Vector4(0.37f, 0.35f, 0.43f, 1f),
            new Vector4(0.20f, 0.32f, 0.36f, 1f)
        }
    };

    /// <summary>Vegetation tints shared by the terrain and the Home palette.</summary>
    private static readonly int seasonId = Shader.PropertyToID("_HomeSeason");

    /// <summary>Reusable colors for the first four hours of each new season.</summary>
    private readonly Vector4[] colors = new Vector4[5];

    /// <summary>Last completed palette sent to the shaders.</summary>
    private int appliedSeason = -1;

    /// <summary>Surface and ground coverage shared by village materials.</summary>
    private static readonly int snowId = Shader.PropertyToID("_HomeSnow");

    /// <summary>Ground moisture, rain rate and unpaused ripple time.</summary>
    private static readonly int rainId = Shader.PropertyToID("_HomeRain");

    /// <summary>Animation time, density, precipitation kind and light.</summary>
    private static readonly int stormId = Shader.PropertyToID("_Storm");

    /// <summary>Windows from the Home runtime configuration.</summary>
    private readonly HomeWeatherPeriod[] periods;

    /// <summary>One mesh for the entire camera volume.</summary>
    private readonly Mesh mesh;

    /// <summary>Private animation parameters.</summary>
    private readonly Material material;

    /// <summary>Disabled in dry weather and while snow melts.</summary>
    private readonly MeshRenderer renderer;

    /// <summary>Elapsed presentation time, frozen whenever the world is paused.</summary>
    private float seconds;

    /// <summary>Previous logical minute, used to distinguish continuous time from a restored clock.</summary>
    private long lastMinute = -1;

    /// <summary>Last coverage sent to the shared scene shaders.</summary>
    private Vector4 coverage;

    /// <summary>Last wet ground parameters sent to the terrain.</summary>
    private Vector4 rain;

    /// <summary>Desired precipitation, snow depths and ground moisture sampled on each logical minute.</summary>
    private Vector4 target;

    /// <summary>Interpolated precipitation, surface and ground snow, and moisture.</summary>
    private Vector4 current;

    /// <summary>Shape of the active precipitation.</summary>
    private bool snow;

    /// <summary>Current calendar light for translucent flakes.</summary>
    private float light;

#if UNITY_EDITOR
    /// <summary>Optional editor-only calendar, without changing the simulation or save.</summary>
    public static WorldTime? preview { get; set; }

    /// <summary>Last editor sample applied to this world.</summary>
    private WorldTime? lastPreview;
#endif

    /// <summary>Create one unlit, shadowless batch parented to the Home camera.</summary>
    /// <param name="camera">Home view transform.</param>
    /// <param name="schedule">Seasonal windows from the constant table.</param>
    public HomeWeather(Transform camera, HomeWeatherPeriod[] schedule)
    {
        periods = schedule;
        var root = new GameObject("HomeWeather");
        root.transform.SetParent(camera, false);
        mesh = CreateMesh();
        material = new Material(Resources.Load<Shader>("HomeWeather/Precipitation"));
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = root.AddComponent<MeshRenderer>();
        renderer.enabled = false;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.allowOcclusionWhenDynamic = false;
    }

    /// <summary>Reconstruct a window directly, including login during accumulation or thaw.</summary>
    /// <param name="time">Current authoritative calendar minute.</param>
    public void SetTime(WorldTime time)
    {
        light = time.phase == WorldDayPhase.Night ? 0f : 1f;
#if UNITY_EDITOR
        time = preview ?? time;
#endif
        target = Vector4.zero;
        int minute = time.hour * 60 + time.minute;
        ApplySeason(time, minute);

        foreach (var period in periods)
        {
            int elapsed = minute - period.startMinute;
            int recovery = period.snow ? period.meltMinutes : period.dryMinutes;
            if (period.season != time.season || elapsed < 0 || elapsed >= period.duration + recovery)
                continue;

            snow = period.snow;
            float progress = (float)elapsed / period.duration;
            float ramp = Mathf.Min(progress, 1f - progress) * 2.5f;
            target.x = period.peak * Mathf.SmoothStep(0f, 1f, ramp);
            float depth = elapsed < period.duration
                ? Mathf.SmoothStep(0f, 1f, progress * (snow ? 1.15f : 2.1f))
                : Mathf.SmoothStep(1f, 0f, (float)(elapsed - period.duration) / recovery);
            if (snow)
            {
                target.y = depth * Mathf.Sqrt(period.peak);
                target.z = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 1f, target.y));
            }
            else
                target.w = depth * period.peak;

            break;
        }

        if (lastMinute < 0 || time.totalMinutes < lastMinute || time.totalMinutes > lastMinute + 1)
            current = target;

        lastMinute = time.totalMinutes;
    }

    /// <summary>Advance only visual motion, smoothing the one-minute weather samples.</summary>
    /// <param name="deltaTime">Running display time step.</param>
    /// <param name="time">Latest logical time used when leaving preview.</param>
    public void Update(float deltaTime, WorldTime time)
    {
#if UNITY_EDITOR
        if (preview?.totalMinutes != lastPreview?.totalMinutes)
        {
            lastPreview = preview;
            SetTime(time);
            current = target;
        }
#endif
        if (current.Equals(Vector4.zero) && target.Equals(Vector4.zero)
            && !renderer.enabled && coverage == Vector4.zero && rain == Vector4.zero)
            return;

        seconds += deltaTime;
        if (!current.Equals(target))
            current = Vector4.MoveTowards(current, target, deltaTime * 0.14f);

        var depth = new Vector4(current.y, current.z, 0, 0);
        if (coverage != depth)
        {
            coverage = depth;
            Shader.SetGlobalVector(snowId, depth);
        }

        bool active = current.x > 0.001f;
        float intensity = active && !snow ? current.x : 0f;
        var wet = new Vector4(current.w, intensity, intensity > 0f ? seconds : 0f, 0f);
        if (rain != wet)
        {
            rain = wet;
            Shader.SetGlobalVector(rainId, wet);
        }

        if (renderer.enabled != active)
            renderer.enabled = active;

        if (active)
            material.SetVector(stormId, new Vector4(seconds, current.x, snow ? 1f : 0f, light));
    }

    /// <summary>Release the scene batch and clear global coverage on exit.</summary>
    public void Dispose()
    {
        Array.Clear(colors, 0, colors.Length);
        Shader.SetGlobalVectorArray(seasonId, colors);
        Shader.SetGlobalVector(snowId, Vector4.zero);
        Shader.SetGlobalVector(rainId, Vector4.zero);
        Object.Destroy(renderer.gameObject);
        Object.Destroy(mesh);
        Object.Destroy(material);
#if UNITY_EDITOR
        preview = null;
#endif
    }

    /// <summary>Blend from the previous season at the calendar boundary, including restored games.</summary>
    /// <param name="time">World calendar or editor preview time.</param>
    /// <param name="minute">Minute since midnight.</param>
    private void ApplySeason(WorldTime time, int minute)
    {
        int index = (int)time.season;
        bool transition = time.month % 3 == 1 && time.day == 1 && minute < 240;
        if (transition)
        {
            var previous = palettes[(index + palettes.Length - 1) % palettes.Length];
            float weight = Mathf.SmoothStep(0f, 1f, minute / 240f);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = Vector4.Lerp(previous[i], palettes[index][i], weight);

            Shader.SetGlobalVectorArray(seasonId, colors);
            appliedSeason = -1;
        }
        else if (appliedSeason != index)
        {
            Shader.SetGlobalVectorArray(seasonId, palettes[index]);
            appliedSeason = index;
        }
    }

    /// <summary>Scatter stable seeds once. The vertex shader animates the camera volume.</summary>
    /// <returns>Immutable quad batch with conservative bounds for the Home zoom range.</returns>
    private static Mesh CreateMesh()
    {
        var random = new System.Random(731);
        var seeds = new Vector3[capacity * 4];
        var corners = new Vector2[capacity * 4];
        var variation = new Color32[capacity * 4];
        var triangles = new int[capacity * 6];
        for (int i = 0; i < capacity; i++)
        {
            int first = i * 4;
            var seed = new Vector3((float)random.NextDouble() * 2 - 1, (float)random.NextDouble() * 2 - 1,
                (float)random.NextDouble());
            var sample = new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 255);

            for (int j = 0; j < 4; j++)
            {
                seeds[first + j] = seed;
                variation[first + j] = sample;
                corners[first + j] = new Vector2((j & 1) * 2 - 1, (j & 2) - 1);
            }

            int index = i * 6;
            triangles[index] = first;
            triangles[index + 1] = first + 2;
            triangles[index + 2] = first + 1;
            triangles[index + 3] = first + 1;
            triangles[index + 4] = first + 2;
            triangles[index + 5] = first + 3;
        }

        var batch = new Mesh
        {
            name = "Home precipitation",
            vertices = seeds,
            uv = corners,
            colors32 = variation,
            triangles = triangles,
            bounds = new Bounds(Vector3.forward * 160, Vector3.one * 640)
        };

        batch.UploadMeshData(true);

        return batch;
    }
}
