Shader "Oathx/Particles/DistortionURP"
{
    Properties
    {
        _NormalMap("Normal Map", 2D) = "bump" {}
        _Distortionpower("Distortion power", Float) = 0.05
        _InvFade("Soft Particles Factor", Range(0.01,3)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            float4 _CameraOpaqueTexture_TexelSize;
            CBUFFER_START(UnityPerMaterial)
            float4 _NormalMap_ST;
            float _Distortionpower;
            float _InvFade;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float distance : TEXCOORD1; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _NormalMap);
                output.distance = max(distance(_WorldSpaceCameraPos, positionWS), 0.01);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                half3 normal = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                uv += normal.xy * _CameraOpaqueTexture_TexelSize.xy * _Distortionpower
                    * input.color.a / input.distance;
                half alpha = saturate(abs(normal.x) + abs(normal.y) * 30 - 0.03);
                return half4(SampleSceneColor(uv), alpha * input.color.a);
            }
            ENDHLSL
        }
    }
}
