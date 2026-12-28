Shader "Rpg3x/Home/BerryBush"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 color : COLOR;
            };
            Varyings Vert(float4 vertex : POSITION, half4 tint : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.color = tint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color = SRGBToLinear(o.color);
                #endif
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 normal = normalize(cross(ddy(i.world), ddx(i.world)));
                Light sun = GetMainLight();
                half3 lighting = half3(0.25,0.25,0.3) + sun.color * (0.18 + 0.62 * saturate(dot(normal,sun.direction)));
                half fruit = step(i.color.g * 1.6h, i.color.r);
                return half4(i.color * (lighting + fruit * 0.32h), 1);
            }
            ENDHLSL
        }
    }
}
