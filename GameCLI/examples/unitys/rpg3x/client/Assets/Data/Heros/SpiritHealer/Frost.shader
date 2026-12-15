Shader "Rpg3x/SpiritHealer"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 color : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                half3 n = TransformObjectToWorldNormal(normal);
                half light = saturate(dot(n, half3(-0.4, 0.82, -0.4)));
                output.color = color.rgb * (half3(0.54, 0.69, 0.81) + light * 0.45);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
