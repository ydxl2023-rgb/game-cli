Shader "Rpg3x/Home/SpringWisps"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vertex(float3 pos:POSITION, half4 color:COLOR, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos);
                o.color = color;
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Fragment(Varyings i):SV_Target
            {
                half2 p = abs(i.uv);
                half halo = saturate(1 - length(p));
                half star = saturate(1 - p.x - p.y - 26 * p.x * p.y);
                if (i.color.b < .45)
                    star = 1 - smoothstep(.23, .35, min(p.x, p.y)) - smoothstep(.73, .86, max(p.x, p.y));
                return half4(i.color.rgb, i.color.a * (saturate(star) + .36 * halo * halo));
            }
            ENDHLSL
        }
    }
}
