Shader "Rpg3x/Home/Surface"
{
    Properties
    {
        [HideInInspector] _MainTex("Legacy palette", 2D) = "white" {}
        [Toggle(_HOME_FOLIAGE)] _SeasonalLeaves("Home foliage palette", Float) = 0
        [MainTexture] _BaseMap("Palette", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.14
        [Toggle(_EMISSION)] _Glow("Lit windows", Float) = 0
        _EmissionMap("Window mask", 2D) = "white" {}
        [HDR] _EmissionColor("Window light", Color) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _HOME_FOLIAGE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "HomeSnow.hlsl"

            #if defined(_HOME_FOLIAGE)
            void HomeSurfaceData(float2 uv, out SurfaceData surface)
            {
                InitializeStandardLitSurfaceData(uv, surface);
                // Only the four vegetation swatches in the 32-wide HomePalette.
                int slot = (int)(uv.x * 32);
                if ((slot >= 10 && slot <= 12) || slot == 15)
                {
                    half4 tint = _HomeSeason[slot == 15 ? 4 : slot - 9];
                    surface.albedo = lerp(surface.albedo, tint.rgb, tint.a);
                }
            }
            #define InitializeStandardLitSurfaceData HomeSurfaceData
            #endif

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }
}
