Shader "Miniwow/SourceMapUnlit"
{
    Properties
    {
        _BaseMap ("Original base map", 2D) = "white" {}
        _Color ("Original tint", Color) = (1,1,1,1)
        _Glitter ("Original glitter", Float) = 0
        _SrcColorBlend ("Source blend", Float) = 5
        _DstColorBlend ("Destination blend", Float) = 10
        _CaptureAlphaSrc ("Native alpha source blend", Float) = 5
        _CaptureAlphaDst ("Native alpha destination blend", Float) = 10
        _ColorMask ("Color mask", Float) = 15
        _ZWrite ("Depth write", Float) = 0
        _ZTest ("Depth comparison", Float) = 4
        _Cull ("Cull mode", Float) = 2
        _StencilID ("Stencil reference", Float) = 0
        _StencilReadMask ("Stencil read mask", Float) = 255
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilComp ("Stencil comparison", Float) = 8
        _StencilPass ("Stencil pass", Float) = 0
        _StencilFail ("Stencil fail", Float) = 0
        _StencilZFail ("Stencil depth fail", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend [_SrcColorBlend] [_DstColorBlend], [_CaptureAlphaSrc] [_CaptureAlphaDst]
            ColorMask [_ColorMask]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]
            Stencil
            {
                Ref [_StencilID]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
                Comp [_StencilComp]
                Pass [_StencilPass]
                Fail [_StencilFail]
                ZFail [_StencilZFail]
            }
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _LIT_UNLIT
            #include "UnityCG.cginc"

            sampler2D _BaseMap;
            float4 _BaseMap_ST;
            half4 _Color;
            half _Glitter;

            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Output Vert(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                half4 sample = tex2D(_BaseMap, input.uv);
                half3 tinted = sample.rgb * _Color.rgb;
                return half4(tinted + _Glitter * (1 - tinted), sample.a * _Color.a);
            }
            ENDCG
        }
    }
}
