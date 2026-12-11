// Original Spine/Skeleton Normal pass: source GLSL program1, m_BlobIndex1.
// tools/explore-system/graveyard/extract_ghost.py records exact source and program hashes.
Shader "Miniwow/SourceSanctuarySkeleton"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Main Texture", 2D) = "black" {}
        _Cutoff ("Shadow alpha cutoff", Range(0,1)) = 0.1
        [HDR] _GhostColor ("GhostColor", Color) = (1,1,1,1)
        _Ghost ("Ghost", Float) = 0
        _Glitter ("Glitter", Float) = 0
        _GlitterColor ("Glitter Color", Color) = (1,1,1,1)
        [HideInInspector] _StencilRef ("Stencil Reference", Float) = 1
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One OneMinusSrcAlpha
        Lighting Off
        Fog { Mode Off }
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }
        Pass
        {
            Name "Normal"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _GhostColor;
            half _Ghost;
            float _Glitter;
            half4 _GlitterColor;
            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct Output
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            Output vert(Input input)
            {
                Output output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            float4 frag(Output input) : SV_Target
            {
                float4 texel = tex2D(_MainTex, input.uv);
                float4 baseColor = texel * input.color;
                half luminance = dot(baseColor.rgb, float3(0.298999995, 0.587000012, 0.114));
                half3 gray = (-texel.rgb) * input.color.rgb + luminance.xxx;
                gray = _Ghost * gray + baseColor.rgb;
                half4 ghostColor;
                ghostColor.rgb = gray * _GhostColor.rgb;
                ghostColor.rgb = ghostColor.rgb * _GhostColor.aaa;
                ghostColor.a = baseColor.a * _GhostColor.a;
                half4 inverse = half4(-gray, -baseColor.a);
                ghostColor = ghostColor + inverse;
                gray = _Ghost * ghostColor.rgb + gray;
                float alpha = _Ghost * ghostColor.a + baseColor.a;
                float3 glitter = _GlitterColor.rgb * texel.aaa + (-gray);
                glitter = _Glitter * glitter + gray;
                return float4(glitter, alpha);
            }
            ENDCG
        }
        // The existing Spine caster uses the same alpha cutoff and source renderer shadow ownership.
        UsePass "Spine/Skeleton/Caster"
    }
}
