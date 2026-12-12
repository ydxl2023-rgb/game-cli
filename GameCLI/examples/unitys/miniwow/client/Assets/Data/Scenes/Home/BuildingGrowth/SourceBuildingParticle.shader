// Exact original UberParticleShader programs 1, 2, 24 and 122 for the five building materials.
// Keyword, material, texture and stream identities are frozen in building-shader-audit.json.
Shader "Miniwow/SourceBuildingParticle"
{
    Properties
    {
        _MainTex ("Main texture", 2D) = "white" {}
        _Tex2 ("First mask", 2D) = "white" {}
        _Tex3 ("Second mask", 2D) = "white" {}
        [HDR] _AddColor ("Tint", Color) = (1,1,1,1)
        [HDR] _AddColor2 ("First mask tint", Color) = (1,1,1,1)
        [HDR] _AddColor3 ("Second mask tint", Color) = (1,1,1,1)
        _MaskRotate ("First mask angle and angular speed", Vector) = (0,0,0,0)
        _MaskPower ("Brightness", Float) = 1
        _IsGenerateAlpha ("Generate alpha from red", Float) = 0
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local __ MAINUVCUSTOM
            #pragma shader_feature_local __ POWERCUSTOM
            #pragma shader_feature_local __ MASKALPHACHANNEL
            #pragma shader_feature_local __ MASKONEROTATION
            #pragma shader_feature_local _MASKCOUNT_NONE _MASKCOUNT_ONE _MASKCOUNT_TWO
            #pragma shader_feature_local __ _RIMLIGHT_NONE
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Tex2, _Tex3;
            float4 _MainTex_ST, _Tex2_ST, _Tex3_ST, _MaskRotate;
            half4 _AddColor, _AddColor2, _AddColor3;
            float _MaskPower, _IsGenerateAlpha;

            struct Input
            {
                float4 vertex : POSITION;
                half4 uv : TEXCOORD0;
                half4 custom : TEXCOORD1;
                half4 color : COLOR;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                half2 uv : TEXCOORD0;
                half4 color : TEXCOORD1;
                half4 mask : TEXCOORD2;
                half4 custom : TEXCOORD7;
            };

            Output Vert(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.vertex);
                float2 mainUV = input.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw;
                #if defined(MAINUVCUSTOM)
                    mainUV += input.uv.zw;
                #endif
                output.uv = mainUV;
                output.color = input.color;
                half2 maskUV = input.uv.xy;
                #if defined(MASKONEROTATION)
                    // Program 122 uses this original degrees-to-radians constant and rotation order.
                    float angle = _Time.y * _MaskRotate.y + _MaskRotate.x * 0.0174520072;
                    float sine = sin(angle);
                    float cosine = cos(angle);
                    half2 centered = input.uv.xy - 0.5;
                    maskUV = float2(dot(float2(cosine, -sine), centered),
                        dot(float2(sine, cosine), centered)) + 0.5;
                #endif
                output.mask.xy = maskUV * _Tex2_ST.xy + _Tex2_ST.zw;
                output.mask.zw = input.uv.xy * _Tex3_ST.xy + _Tex3_ST.zw;
                output.custom = input.custom;
                return output;
            }

            float4 Frag(Output input) : SV_Target
            {
                float4 tinted = tex2D(_MainTex, input.uv) * _AddColor;
                half4 multiplied = tinted * input.color;
                half alphaDifference = tinted.r * input.color.r - multiplied.a;
                half generateAlpha = (int)_IsGenerateAlpha;
                float alpha = generateAlpha * alphaDifference + multiplied.a;
                float power = _MaskPower;
                #if defined(POWERCUSTOM)
                    // Program 24 reads TEXCOORD1.x, packed from original Custom1.z after UV.xy.
                    power += input.custom.x;
                #endif
                float3 color = multiplied.rgb * power;
                #if defined(_MASKCOUNT_ONE) || defined(_MASKCOUNT_TWO)
                    half maskedAlpha = alpha;
                    float firstMask;
                    #if defined(MASKALPHACHANNEL)
                        // Program 122 selects red for its first mask despite this keyword's name.
                        firstMask = tex2D(_Tex2, input.mask.xy).r * _AddColor2.r;
                    #else
                        // Program 2 selects alpha for its sole mask.
                        firstMask = tex2D(_Tex2, input.mask.xy).a * _AddColor2.a;
                    #endif
                    #if defined(_MASKCOUNT_TWO)
                        maskedAlpha *= firstMask;
                        alpha = maskedAlpha * (tex2D(_Tex3, input.mask.zw).a * _AddColor3.a);
                    #else
                        alpha = maskedAlpha * firstMask;
                    #endif
                #endif
                return float4(color, saturate(alpha));
            }
            ENDCG
        }
    }
}
