// Port of original fxshader GLSL programs 1, 11, 36, 104, 107 and 119.
// Original programs and material keyword matches are retained in exact/source-portal-shader.
Shader "Miniwow/SourcePortal"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        [HDR] _AddColor ("Tint Color", Color) = (1,1,1,1)
        _Ani ("Main scrolling", Vector) = (1,1,0,0)
        _MainRotate ("Initial degrees and angular velocity", Vector) = (0,0,0,0)
        _IsGenerateAlpha ("Generate alpha from red", Float) = 0
        _Tex2 ("First mask", 2D) = "white" {}
        [HDR] _AddColor2 ("First mask tint", Color) = (1,1,1,1)
        _MaskRotate ("Mask initial degrees and angular velocity", Vector) = (0,0,0,0)
        _Tex3 ("Second mask", 2D) = "white" {}
        [HDR] _AddColor3 ("Second mask tint", Color) = (1,1,1,1)
        _MaskPower ("RGB power", Float) = 1
        _BlendModeSrc ("Source blend", Float) = 5
        _BlendModeDst ("Destination blend", Float) = 10
        _CullMode ("Cull", Float) = 0
        _ZWriteMode ("Depth write", Float) = 0
        _ZTestMode ("Depth comparison", Float) = 4
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil reference", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="true" }
        LOD 100
        Cull [_CullMode]
        ZWrite [_ZWriteMode]
        ZTest [_ZTestMode]
        Blend [_BlendModeSrc] [_BlendModeDst]
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local __ MAINUVANI
            #pragma shader_feature_local __ MAINROTATION
            #pragma shader_feature_local __ MASKONEROTATION
            #pragma shader_feature_local __ MASKALPHACHANNEL
            #pragma shader_feature_local __ MASKTWOALPHACHANNEL
            #pragma shader_feature_local _MASKCOUNT_NONE _MASKCOUNT_ONE _MASKCOUNT_TWO
            #pragma shader_feature_local __ _RIMLIGHT_NONE
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Tex2;
            sampler2D _Tex3;
            float4 _MainTex_ST;
            float4 _Tex2_ST;
            float4 _Tex3_ST;
            half4 _AddColor;
            half4 _AddColor2;
            half4 _AddColor3;
            float4 _Ani;
            float4 _MainRotate;
            float4 _MaskRotate;
            float _IsGenerateAlpha;
            float _MaskPower;

            struct appdata
            {
                float4 vertex : POSITION;
                half2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                half2 uv : TEXCOORD0;
                half4 color : TEXCOORD1;
                half4 masks : TEXCOORD2;
            };

            half2 RotateSourceUV(half2 uv, float4 rotation)
            {
                float angle = rotation.x * 0.0174520072 + _Time.y * rotation.y;
                float cosine = cos(angle);
                float sine = sin(angle);
                half2 centered = uv - half2(0.5, 0.5);
                return half2(dot(float2(cosine, -sine), centered),
                    dot(float2(sine, cosine), centered)) + half2(0.5, 0.5);
            }

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                half2 mainUV = input.uv;
                half2 maskUV = input.uv;
                #if defined(MAINROTATION)
                    mainUV = RotateSourceUV(mainUV, _MainRotate);
                #endif
                #if defined(MASKONEROTATION)
                    maskUV = RotateSourceUV(maskUV, _MaskRotate);
                #endif
                float2 mainCoordinates = mainUV * _MainTex_ST.xy + _MainTex_ST.zw;
                #if defined(MAINUVANI)
                    mainCoordinates += frac(_Time.yy * _Ani.zw);
                #endif
                output.uv = mainCoordinates;
                output.masks.xy = maskUV * _Tex2_ST.xy + _Tex2_ST.zw;
                output.masks.zw = input.uv * _Tex3_ST.xy + _Tex3_ST.zw;
                output.color = input.color;
                return output;
            }

            half4 frag(v2f input) : SV_Target
            {
                float4 tinted = tex2D(_MainTex, input.uv) * _AddColor;
                half4 multiplied = tinted * input.color;
                half alpha = _IsGenerateAlpha * (tinted.r * input.color.r - multiplied.a)
                    + multiplied.a;
                #if defined(_MASKCOUNT_ONE) || defined(_MASKCOUNT_TWO)
                    #if defined(MASKALPHACHANNEL)
                        alpha *= tex2D(_Tex2, input.masks.xy).r * _AddColor2.r;
                    #else
                        alpha *= tex2D(_Tex2, input.masks.xy).a * _AddColor2.a;
                    #endif
                #endif
                #if defined(_MASKCOUNT_TWO)
                    #if defined(MASKTWOALPHACHANNEL)
                        alpha *= tex2D(_Tex3, input.masks.zw).r * _AddColor3.r;
                    #else
                        alpha *= tex2D(_Tex3, input.masks.zw).a * _AddColor3.a;
                    #endif
                #endif
                return half4(multiplied.rgb * _MaskPower, saturate(alpha));
            }
            ENDCG
        }
    }
}
