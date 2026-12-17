#ifndef RPG3X_HOME_SNOW
#define RPG3X_HOME_SNOW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// X = exposed surfaces, Y = ground. Keep the original URP lighting and emission.
half4 _HomeSnow;
half4 _HomeSeason[5];

half HomeNoise(float2 plane)
{
    // Interpolate four stable world-space samples, without a texture fetch.
    float2 f = frac(plane);
    f = f * f * (3 - 2 * f);
    float key = dot(floor(plane), float2(0.1379, 0.3271));
    float4 samples = frac(key + float4(0, 0.1379, 0.3271, 0.4650));
    samples = frac(samples * (samples + 19.19) * 7.13);
    float2 rows = lerp(samples.xz, samples.yw, f.x);
    return lerp(rows.x, rows.y, f.y);
}

half HomeCover(float3 position, half depth)
{
    float2 plane = position.xz * 0.51 + position.y * float2(0.21, -0.3);
    half patch = HomeNoise(plane) * 0.56h;
    return smoothstep(patch, patch + 0.44h, depth);
}

#ifdef HOME_TERRAIN
float4 _HomeRain;

half HomeRipple(float2 position)
{
    // One jittered impact per cell. Keep every ring inside its own cell.
    float2 uv = position * 0.88;
    float2 cell = floor(uv);
    float3 seed = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    seed += dot(seed, seed.yzx + 33.33);
    seed = frac((seed.xxy + seed.yzz) * seed.zyx);
    float time = _HomeRain.z * (0.85 + 0.66 * seed.z) + seed.x;
    float phase = frac(time);
    float2 center = 0.32 + 0.36 * frac(seed.xy + floor(time) * float2(0.37, 0.61));
    half ring = saturate(1.0 - abs(length(frac(uv) - center) - phase * 0.286) * 31.0);
    return ring * (1.0h - phase) * smoothstep(0.0h, 0.14h, phase);
}

void HomeRain(float2 position, half road, inout half3 albedo, inout half smoothness)
{
    half wet = _HomeRain.x;
    albedo *= lerp(half3(1,1,1), half3(0.68,0.75,0.80) - road * 0.13h, wet);
    smoothness = lerp(smoothness, 0.12h + road * 0.16h, wet);

    UNITY_BRANCH if (wet > 0.55h && road > 0.01h)
    {
        float2 plane = position * 0.54;
        half hollow = HomeNoise(plane) * 0.76h + HomeNoise(plane * 2.9 + 5.3) * 0.24h;
        half level = 1.16h - wet * 0.57h;
        half pool = road * smoothstep(level, level + 0.09h, hollow);
        half3 water = lerp(albedo, half3(0.34,0.47,0.56), 0.63h);
        UNITY_BRANCH if (_HomeRain.y > 0.01h && pool > 0.01h)
            water += half3(0.34,0.41,0.44) * HomeRipple(position) * _HomeRain.y;

        albedo = lerp(albedo, water, pool);
        smoothness = lerp(smoothness, 0.44h, pool);
    }
}

half4 HomeLighting(InputData data, half3 albedo, half metallic, half3 specular, half smoothness,
                   half occlusion, half3 emission, half alpha)
{
    // Resolve the original grass/earth blend before autumn grass becomes ochre.
    half road = smoothstep(0.02h, 0.32h, albedo.r - albedo.g + albedo.r * 0.28h);
    const half3 grass = half3(0.18248549, 0.45760196, 0.17529413);
    half weight = saturate((0.61h - albedo.r) / (0.61h - grass.r));
    albedo += (_HomeSeason[0].rgb - grass) * (weight * _HomeSeason[0].a);

    UNITY_BRANCH if (_HomeRain.x > 0)
        HomeRain(data.positionWS.xz, road, albedo, smoothness);

    UNITY_BRANCH if (_HomeSnow.y > 0)
    {
        half amount = HomeCover(data.positionWS, _HomeSnow.y);
        // Leave the warm road visible beneath a thinner dusting.
        half3 snow = lerp(half3(0.57, 0.63, 0.73), half3(0.37, 0.43, 0.52), road);
        albedo = lerp(albedo, snow, amount * (0.95h - road * 0.22h));
    }
    return UniversalFragmentPBR(data, albedo, metallic, specular, smoothness, occlusion, emission, alpha);
}
#else
half4 HomeLighting(InputData data, SurfaceData surface)
{
    UNITY_BRANCH if (_HomeSnow.x > 0)
    {
        half slope = saturate(data.normalWS.y);
        half cover = HomeCover(data.positionWS, _HomeSnow.x);
        half limit = lerp(0.74h, 0.15h, _HomeSnow.x);
        half weight = cover * smoothstep(limit, limit + 0.34h, slope);
        half3 snow = lerp(half3(0.42,0.53,0.68), half3(0.70,0.76,0.86), slope);
        surface.albedo = lerp(surface.albedo, snow, weight * 0.96h);
        surface.smoothness = lerp(surface.smoothness, 0.08h, weight);
    }
    return UniversalFragmentPBR(data, surface);
}
#endif

#define UniversalFragmentPBR HomeLighting
#endif
