Shader "Rpg3x/Home/LifeSpring"
{
    Properties
    {
        _BaseColor ("Building health tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Input
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 tint : COLOR;
                float2 motion : TEXCOORD0;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                half3 tint : COLOR;
                float3 ripple : TEXCOORD0;
            };

            Output Vertex(Input v)
            {
                Output o;
                float t = _Time.y;
                float mode = v.motion.x;
                float3 p = TransformObjectToWorld(v.position);
                float2 delta = p.xz - TransformObjectToWorld(float3(0,0,0)).xz;
                half3 tint = v.tint.rgb;
                if (mode < .5)
                {
                    Light sun = GetMainLight();
                    half key = saturate(dot(TransformObjectToWorldNormal(v.normal),sun.direction));
                    tint *= .32 + min(1.1, sun.color) * (.37 + .43 * key);
                }
                else if (mode > 2.5)
                {
                    float angle = t * .78;
                    p.xz += mul(float2x2(cos(angle),-sin(angle),sin(angle),cos(angle)),delta)-delta;
                    p.y += .12 * sin(t * 2.2);
                    tint *= 1.34 + .18 * sin(t * 2.2);
                    tint += half3(.02,.24,.17);
                }
                else if (mode > 1.5)
                {
                    tint *= 1.08 + .28 * sin(18 * v.motion.y - 9 * t);
                }
                o.ripple = float3(delta,mode);
                o.position = TransformWorldToHClip(p);
                o.tint = tint;
                return o;
            }

            half4 Fragment(Output i) : SV_Target
            {
                half3 color = i.tint;
                if (abs(i.ripple.z - 1) < .1)
                {
                    float r = length(i.ripple.xy);
                    float ring = saturate((sin(r * 17 - _Time.y * 4) - .83) * 6);
                    color += half3(.17,.34,.28) * ring;
                }
                return half4(color * _BaseColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
