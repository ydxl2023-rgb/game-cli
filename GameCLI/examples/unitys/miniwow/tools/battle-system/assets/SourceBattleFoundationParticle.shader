// Exact additional UberParticleShader programs 4, 35, 36, 66, 152, 158 and 180.
// Source program bytes, material identities and consumers are frozen in shader-audit.json.
Shader "Miniwow/SourceBattleFoundationParticle"
{
    Properties
    {
        _MainTex ("Main texture", 2D) = "white" {}
        _Tex2 ("First mask", 2D) = "white" {}
        _Tex3 ("Second mask", 2D) = "white" {}
        _UVNoiseTex ("UV noise", 2D) = "gray" {}
        _DissolveSrc ("Dissolve texture", 2D) = "white" {}
        [HDR] _AddColor ("Tint", Color) = (1,1,1,1)
        [HDR] _AddColor2 ("First mask tint", Color) = (1,1,1,1)
        [HDR] _AddColor3 ("Second mask tint", Color) = (1,1,1,1)
        [HDR] _DissColor ("Dissolve edge", Color) = (1,1,1,1)
        [HDR] _ColorAnimate ("Dissolve edge animation", Color) = (1,1,1,1)
        _Ani ("Main UV animation", Vector) = (0,0,0,0)
        _UVNoiseAni ("Noise tiling and scrolling", Vector) = (1,1,0,0)
        _ClipBox ("World clip offset and scale", Vector) = (0,0,0,0)
        _UVNoiseIntensity ("Noise intensity", Float) = 0
        _MaskPower ("Brightness", Float) = 1
        _IsGenerateAlpha ("Generate alpha from red", Float) = 0
        _Amount ("Dissolve amount", Float) = 0
        _StartAmount ("Dissolve edge width", Float) = 0.1
        _DissolveScale ("Dissolve edge scale", Float) = 0
        _IsDisAlphaChannel ("Dissolve alpha channel", Float) = 0
        _IsSoftDissolve ("Soft dissolve", Float) = 0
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
            #pragma shader_feature_local __ MAINUVCLAMP
            #pragma shader_feature_local __ MAINUVCUSTOM
            #pragma shader_feature_local __ MAINUVANI
            #pragma shader_feature_local __ UVNOISEONE
            #pragma shader_feature_local __ UVNOISECHANNEL
            #pragma shader_feature_local __ IGNOREMASKNOISE
            #pragma shader_feature_local __ MASKALPHACHANNEL
            #pragma shader_feature_local __ UISTENCILCUT
            #pragma shader_feature_local __ DISSOLVE
            #pragma shader_feature_local __ COLORALPHADISSOLVE
            #pragma shader_feature_local _MASKCOUNT_NONE _MASKCOUNT_ONE _MASKCOUNT_TWO
            #pragma shader_feature_local __ _RIMLIGHT_NONE
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Tex2, _Tex3, _UVNoiseTex, _DissolveSrc;
            float4 _MainTex_ST, _Tex2_ST, _Tex3_ST, _DissolveSrc_ST;
            half4 _AddColor, _AddColor2, _AddColor3, _DissColor, _ColorAnimate;
            float4 _Ani, _UVNoiseAni, _ClipBox;
            float _UVNoiseIntensity, _MaskPower, _IsGenerateAlpha;
            half _Amount, _StartAmount, _DissolveScale;
            float _IsDisAlphaChannel, _IsSoftDissolve;

            struct Input
            {
                float4 vertex : POSITION;
                half4 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                half2 uv : TEXCOORD0;
                half4 mask : TEXCOORD1;
                half2 dissolve : TEXCOORD2;
                float2 clip : TEXCOORD3;
                half4 color : COLOR;
            };

            Output Vert(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw;
                #if defined(MAINUVANI)
                    output.uv += frac(_Time.yy * _Ani.zw);
                #endif
                #if defined(MAINUVCUSTOM)
                    output.uv += input.uv.zw;
                #endif
                output.mask.xy = input.uv.xy * _Tex2_ST.xy + _Tex2_ST.zw;
                output.mask.zw = input.uv.xy * _Tex3_ST.xy + _Tex3_ST.zw;
                output.dissolve = input.uv.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
                output.clip = mul(unity_ObjectToWorld, input.vertex).xy * _ClipBox.zw + _ClipBox.xy;
                output.color = input.color;
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                half2 uv = input.uv;
                #if defined(UVNOISEONE)
                    float2 noiseUV = frac(input.uv * _UVNoiseAni.xy + _Time.yy * _UVNoiseAni.zw);
                    half noise = (tex2D(_UVNoiseTex, noiseUV).r - 0.5) * 0.1;
                    uv.x += noise * _UVNoiseIntensity;
                #endif
                #if defined(MAINUVCLAMP)
                    uv = saturate(uv);
                #endif
                float4 tinted = tex2D(_MainTex, uv) * _AddColor;
                half3 color = tinted.rgb * input.color.rgb;
                half alpha;
                #if defined(DISSOLVE)
                    // COLORALPHADISSOLVE consumes vertex alpha as the dissolve amount, once.
                    alpha = _IsGenerateAlpha * (tinted.r * input.color.r - tinted.a) + tinted.a;
                #else
                    half multipliedAlpha = tinted.a * input.color.a;
                    alpha = _IsGenerateAlpha * (tinted.r * input.color.r - multipliedAlpha) + multipliedAlpha;
                #endif
                #if defined(_MASKCOUNT_ONE) || defined(_MASKCOUNT_TWO)
                    // The selected MASKALPHACHANNEL programs consume mask red, not mask alpha.
                    alpha *= tex2D(_Tex2, input.mask.xy).r * _AddColor2.r;
                #endif
                #if defined(_MASKCOUNT_TWO)
                    alpha *= tex2D(_Tex3, input.mask.zw).a * _AddColor3.a;
                #endif
                #if defined(DISSOLVE)
                    float4 dissolve = tex2D(_DissolveSrc, input.dissolve);
                    float dissolveSample = _IsDisAlphaChannel * (dissolve.a - dissolve.r) + dissolve.r;
                    half threshold = (2.0 * _StartAmount + 1.0) * (_Amount + 1.0 - input.color.a)
                        - _StartAmount;
                    float delta = dissolveSample - threshold;
                    float factor = saturate((delta + _StartAmount) / (2.0 * _StartAmount));
                    factor = factor * factor * (3.0 - 2.0 * factor);
                    alpha *= _IsSoftDissolve != 0 ? factor : (delta >= 0 ? 1.0 : 0.0);
                    if (_IsSoftDissolve == 0 && delta < _StartAmount)
                    {
                        float edge = saturate(_DissolveScale / max(delta * 100.0, 0.00100000005));
                        color = (_ColorAnimate.rgb - _DissColor.rgb) * edge + _DissColor.rgb;
                    }
                #endif
                #if defined(UISTENCILCUT)
                    alpha *= max(abs(input.clip.x), abs(input.clip.y)) <= 1.0 ? 1.0 : 0.0;
                #endif
                return half4(color * _MaskPower, saturate(alpha));
            }
            ENDCG
        }
    }
}
