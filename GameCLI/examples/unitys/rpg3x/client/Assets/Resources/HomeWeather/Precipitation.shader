Shader "Rpg3x/Home/Precipitation"
{
    Properties
    {
        [HideInInspector] _Storm("Weather", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Fall
            #pragma fragment Flake
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Storm; // animation seconds, intensity, snow fraction, daylight
            CBUFFER_END

            struct Drop
            {
                float3 seed : POSITION;
                float2 corner : TEXCOORD0;
                half4 variation : COLOR;
            };

            struct Pixel
            {
                float4 clip : SV_POSITION;
                half2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Pixel Fall(Drop v)
            {
                Pixel o;
                float snow = _Storm.z;
                float visible = saturate((_Storm.y - v.variation.g) * 14);
                float speed = lerp(1.38, 0.155, snow) * (0.78 + 0.43 * v.variation.r);
                float phase = frac(v.seed.z + speed * _Storm.x);
                float2 span = float2(1.0 / UNITY_MATRIX_P._m00, 1.0 / UNITY_MATRIX_P._m11);
                float3 ray = TransformObjectToWorldDir(float3(v.seed.xy * span * float2(1.15, 1.38), 1), false);
                float3 eye = TransformObjectToWorld(float3(0,0,0));
                float height = min(20, eye.y * 0.42);
                float depth = (eye.y - height * 0.5) / max(0.08, -ray.y);
                float3 center = eye + ray * depth;
                center.y += (0.5 - phase) * height;

                float drift = (phase - 0.5) * lerp(-3.8, -4.6, snow);
                drift += snow * sin(phase * 8 + v.variation.r * 16) * 0.72;
                center += TransformObjectToWorldDir(float3(drift,0,0), false);

                float size = (0.58 + v.variation.b * 0.84) * (0.65 + 0.55 * _Storm.y);
                size *= min(1.05, depth * span.y / 16.0);
                float2 offset = v.corner * lerp(float2(0.022, 0.44), float2(0.075, 0.075), snow) * size;
                offset.x += offset.y * 0.23 * (1 - snow);
                center += TransformObjectToWorldDir(float3(offset,0), false) * visible;
                o.clip = TransformWorldToHClip(center);
                o.uv = v.corner;
                float edge = saturate(min(phase, 1 - phase) * 9);
                half alpha = visible * edge * lerp(0.45, 0.94, snow) * (0.55 + v.variation.b * 0.45);
                o.tint = half4(lerp(half3(0.70,0.85,1), half3(0.97,0.99,1), snow) * lerp(0.67,1,_Storm.w), alpha);
                return o;
            }

            half4 Flake(Pixel i) : SV_Target
            {
                half mask = saturate((1 - dot(i.uv, i.uv)) * 1.85h);
                return half4(i.tint.rgb, i.tint.a * mask);
            }
            ENDHLSL
        }
    }
}
