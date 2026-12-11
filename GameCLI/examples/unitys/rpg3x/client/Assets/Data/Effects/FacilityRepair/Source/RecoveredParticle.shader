// Port of the three original UberParticleShader variants used by opening effects.
Shader "Miniwow/RecoveredOpeningParticle"
{
    Properties
    {
        _MainTex ("Main", 2D) = "white" {}
        _Tex2 ("Mask", 2D) = "white" {}
        _DissolveSrc ("Dissolve", 2D) = "white" {}
        _UVNoiseTex ("UV noise", 2D) = "gray" {}
        _AddColor ("Tint", Color) = (1,1,1,1)
        _AddColor2 ("Mask tint", Color) = (1,1,1,1)
        _DissColor ("Dissolve edge", Color) = (1,1,1,1)
        _ColorAnimate ("Dissolve animation", Color) = (1,1,1,1)
        _Ani ("Main animation", Vector) = (1,1,0,0)
        _UVNoiseAni ("Noise animation", Vector) = (1,1,0,0)
        _UVNoiseIntensity ("Noise intensity", Float) = 0
        _MaskPower ("Brightness", Float) = 1
        _Amount ("Dissolve amount", Float) = 0
        _StartAmount ("Dissolve softness", Float) = 0.2
        _DissolveScale ("Dissolve edge scale", Float) = 0
        _IsDisAlphaChannel ("Dissolve alpha", Float) = 0
        _IsSoftDissolve ("Soft dissolve", Float) = 1
        _IsGenerateAlpha ("Generate alpha", Float) = 0
        _BlendModeSrc ("Source blend", Float) = 5
        _BlendModeDst ("Destination blend", Float) = 10
        _AlphaBlendSrc ("Alpha source blend", Float) = 5
        _AlphaBlendDst ("Alpha destination blend", Float) = 10
        _ZTestMode ("Depth test", Float) = 4
        _ZWriteMode ("Depth write", Float) = 0
        _CullMode ("Culling", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend [_BlendModeSrc] [_BlendModeDst], [_AlphaBlendSrc] [_AlphaBlendDst]
            ZTest [_ZTestMode]
            ZWrite [_ZWriteMode]
            Cull [_CullMode]
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local DISSOLVE
            #pragma shader_feature_local MAINUVANI
            #pragma shader_feature_local UVNOISEONE
            #pragma shader_feature_local _MASKCOUNT_ONE
            #pragma shader_feature_local MASKALPHACHANNEL
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Tex2, _DissolveSrc, _UVNoiseTex;
            float4 _MainTex_ST, _Tex2_ST, _DissolveSrc_ST;
            float4 _AddColor, _AddColor2, _DissColor, _ColorAnimate, _Ani, _UVNoiseAni;
            float _UVNoiseIntensity, _MaskPower, _Amount, _StartAmount, _DissolveScale;
            float _IsDisAlphaChannel, _IsSoftDissolve, _IsGenerateAlpha;
            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 custom : TEXCOORD1;
                float4 color : COLOR;
            };
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 mask : TEXCOORD1;
                float2 dissolve : TEXCOORD2;
                float4 custom : TEXCOORD3;
                float4 color : COLOR;
            };
            Output Vert(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                #if MAINUVANI
                output.uv += frac(_Time.yy * _Ani.zw);
                #endif
                output.mask = TRANSFORM_TEX(input.uv, _Tex2);
                output.dissolve = TRANSFORM_TEX(input.uv, _DissolveSrc);
                output.custom = input.custom;
                output.color = input.color;
                return output;
            }
            float4 Frag(Output input) : SV_Target
            {
                #if UVNOISEONE
                float2 noiseUV = frac(input.uv * _UVNoiseAni.xy + _Time.yy * _UVNoiseAni.zw);
                float noise = (tex2D(_UVNoiseTex, noiseUV).r - 0.5) * 0.1 * _UVNoiseIntensity;
                input.uv.x += noise;
                input.mask.x += noise;
                input.dissolve.x += noise;
                #endif
                float4 color = tex2D(_MainTex, input.uv) * _AddColor * input.color;
                color.a = lerp(color.a, color.r, _IsGenerateAlpha);
                #if _MASKCOUNT_ONE
                #if MASKALPHACHANNEL
                color.a *= tex2D(_Tex2, input.mask).r * _AddColor2.r;
                #else
                color.a *= tex2D(_Tex2, input.mask).a * _AddColor2.a;
                #endif
                #endif
                #if DISSOLVE
                float4 dissolve = tex2D(_DissolveSrc, input.dissolve);
                float threshold = (_StartAmount * 2 + 1) * (input.custom.y + _Amount) - _StartAmount;
                float value = lerp(dissolve.r, dissolve.a, _IsDisAlphaChannel) - threshold;
                float edge = saturate((value + _StartAmount) / (_StartAmount * 2));
                edge = edge * edge * (3 - 2 * edge);
                color.a *= _IsSoftDissolve != 0 ? edge : step(0, value);
                float3 edgeColor = lerp(_DissColor.rgb, _ColorAnimate.rgb,
                    saturate(_DissolveScale / max(value * 100, 0.001)));
                if (_IsSoftDissolve == 0 && value < _StartAmount)
                    color.rgb = edgeColor;
                #endif
                color.a = saturate(color.a);
                color.rgb *= _MaskPower;
                return color;
            }
            ENDCG
        }
    }
}
