// Port of original UberParticleShader programs 1, 2, 4, 7, 10, 20, 23, 24, 95, 110, 145 and 146.
// Exact GLSL, material identities and keyword matches: b/source-skill-shader-v10.
Shader "Miniwow/SourceBattleParticle"
{
    Properties
    {
        _MainTex ("Main texture", 2D) = "white" {}
        _Tex2 ("Mask texture", 2D) = "white" {}
        _UVNoiseTex ("UV noise texture", 2D) = "gray" {}
        [HDR] _AddColor ("Tint", Color) = (1,1,1,1)
        [HDR] _AddColor2 ("Mask tint", Color) = (1,1,1,1)
        _MaskRotate ("Mask degrees and angular velocity", Vector) = (0,0,0,0)
        _MainRotate ("Initial degrees and angular velocity", Vector) = (0,0,0,0)
        _Ani ("Main UV motion", Vector) = (0,0,0,0)
        _UVNoiseAni ("Noise tiling and scrolling", Vector) = (1,1,0,0)
        _ClipBox ("World clip offset and scale", Vector) = (0,0,0,0)
        _UVNoiseIntensity ("Noise intensity", Float) = 0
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
            #pragma shader_feature_local __ MAINROTATION
            #pragma shader_feature_local __ MASKONEROTATION
            #pragma shader_feature_local __ MAINUVCLAMP
            #pragma shader_feature_local __ MAINUVANI
            #pragma shader_feature_local __ MAINUVCUSTOM
            #pragma shader_feature_local __ POWERCUSTOM
            #pragma shader_feature_local __ UVNOISEONE
            #pragma shader_feature_local __ UVNOISECHANNEL
            #pragma shader_feature_local __ UISTENCILCUT
            #pragma shader_feature_local _MASKCOUNT_NONE _MASKCOUNT_ONE
            #pragma shader_feature_local __ _RIMLIGHT_NONE
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Tex2, _UVNoiseTex;
            float4 _MainTex_ST, _Tex2_ST;
            half4 _AddColor, _AddColor2;
            float4 _Ani, _MainRotate, _MaskRotate, _UVNoiseAni, _ClipBox;
            float _UVNoiseIntensity, _MaskPower, _IsGenerateAlpha;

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
                half2 mask : TEXCOORD1;
                half4 custom : TEXCOORD2;
                float2 clip : TEXCOORD3;
                half4 color : COLOR;
            };

            Output Vert(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.vertex);
                half2 uv = input.uv.xy;
                #if defined(MAINROTATION)
                    float angle = _MainRotate.x * 0.0174520072 + _Time.y * _MainRotate.y;
                    float cosine = cos(angle);
                    float sine = sin(angle);
                    half2 centered = uv - half2(0.5, 0.5);
                    uv = half2(dot(float2(cosine, -sine), centered),
                        dot(float2(sine, cosine), centered)) + half2(0.5, 0.5);
                #endif
                output.uv = uv * _MainTex_ST.xy + _MainTex_ST.zw;
                #if defined(MAINUVANI)
                    output.uv += frac(_Time.yy * _Ani.zw);
                #endif
                #if defined(MAINUVCUSTOM)
                    output.uv += input.uv.zw;
                #endif
                half2 maskUV = input.uv.xy;
                #if defined(MASKONEROTATION)
                    // Program 110 rotates the mask around the cell center before texture scale and offset.
                    float maskAngle = _Time.y * _MaskRotate.y + _MaskRotate.x * 0.0174520072;
                    float maskCos = cos(maskAngle);
                    float maskSin = sin(maskAngle);
                    half2 maskCenter = maskUV - 0.5;
                    maskUV = half2(dot(float2(maskCos, -maskSin), maskCenter),
                        dot(float2(maskSin, maskCos), maskCenter)) + 0.5;
                #endif
                output.mask = maskUV * _Tex2_ST.xy + _Tex2_ST.zw;
                output.custom = input.custom;
                output.clip = mul(unity_ObjectToWorld, input.vertex).xy * _ClipBox.zw + _ClipBox.xy;
                output.color = input.color;
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                half2 uv = input.uv;
                #if defined(UVNOISEONE)
                    float2 noiseUV = frac(input.uv * _UVNoiseAni.xy + _Time.yy * _UVNoiseAni.zw);
                    float noise = (tex2D(_UVNoiseTex, noiseUV).r - 0.5) * 0.1 * _UVNoiseIntensity;
                    uv.x += noise;
                #endif
                #if defined(MAINUVCLAMP)
                    uv = saturate(uv);
                #endif
                float4 tinted = tex2D(_MainTex, uv) * _AddColor;
                half4 multiplied = tinted * input.color;
                half alpha = _IsGenerateAlpha * (tinted.r * input.color.r - multiplied.a)
                    + multiplied.a;
                #if defined(_MASKCOUNT_ONE)
                    alpha *= tex2D(_Tex2, input.mask).a * _AddColor2.a;
                #endif
                #if defined(UISTENCILCUT)
                    alpha *= max(abs(input.clip.x), abs(input.clip.y)) <= 1.0 ? 1.0 : 0.0;
                #endif
                float power = _MaskPower;
                #if defined(POWERCUSTOM)
                    power += input.custom.x;
                #endif
                return half4(multiplied.rgb * power, saturate(alpha));
            }
            ENDCG
        }
    }
}
