// Mechanical operation-preserving ports of 56 exact original UberParticleShader programs.
// No existing shader, material, prefab, GUID or chapter resource is replaced.
Shader "Miniwow/SourceBattleProjectileParticle"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        [HDR] _AddColor ("Tint Color", Color) = (1,1,1,1)
        _Ani ("Animation 1:Tiling X,Tiling Y,Offset X,Offset Y", Vector) = (1,1,0,0)
        _MainRotate ("Rotate Param", Vector) = (0,0,0,0)
        _IsGenerateAlpha ("_IsGenerateAlpha", Float) = 0
        _UVNoiseTex ("UV Noise Tex", 2D) = "gray" {}
        _UVNoiseAni ("UV Noise Animation 1", Vector) = (1,1,0,0)
        _UVNoiseIntensity ("Noise Intensity", Float) = 0
        _Tex2 ("Texture 2", 2D) = "white" {}
        [HDR] _AddColor2 ("Tint Color 2", Color) = (1,1,1,1)
        _Ani2 ("Animation 2:Tiling X,Tiling Y,Offset X,Offset Y", Vector) = (1,1,0,0)
        _MaskRotate ("Mask Rotate", Vector) = (0,0,0,0)
        _Tex3 ("Texture 3", 2D) = "white" {}
        [HDR] _AddColor3 ("Tint Color 3", Color) = (1,1,1,1)
        _MaskPower ("Power", Float) = 1
        _Ani3 ("Animation 3:Tiling X,Tiling Y,Offset X,Offset Y", Vector) = (1,1,0,0)
        _Amount ("Amount", Float) = -0
        _StartAmount ("StartAmount", Float) = 0
        [HDR] _DissColor ("Dissolve Color", Color) = (1,1,1,1)
        [HDR] _ColorAnimate ("Rim Color", Color) = (1,1,1,1)
        _DissolveSrc ("DissolveSrc", 2D) = "white" {}
        _DisAni1 ("Dis Ani:Tiling X,Tiling Y,Offset X,Offset Y", Vector) = (1,1,0,0)
        _DissolveSrc2 ("DissolveSrc 2", 2D) = "white" {}
        _DisAni2 ("Dis Ani 2:Tiling X,Tiling Y,Offset X,Offset Y", Vector) = (1,1,0,0)
        _DissolveScale ("DissolveScale", Float) = 0
        _DisRotate ("DisRotate", Vector) = (0,0,0,0)
        _IsDisAlphaChannel ("Alpha Channel", Float) = 0
        _IsSoftDissolve ("Soft Dissolve", Float) = 0
        _DissolveType ("DissovleType", Float) = 1
        _SoftPar ("X:Height Begin, Y:Power", Vector) = (0,0.0500000007,0,0)
        _MaskCount ("Mask Texture Count", Float) = 0
        _RimLight ("Rim Light", Float) = 0
        [HDR] _RimColor ("Rim Color", Color) = (0.5,0.5,0.5,0.5)
        _RimPower ("Rim Power", Float) = 2.5
        _AllPower ("All Power", Float) = 1
        _NoiseTexture ("Noise Texture", 2D) = "black" {}
        _Ani4 ("Animation 3:Tiling X,Tiling Y,Offset X,Offset Y", Vector) = (1,1,0,0)
        _AniTiling ("Vertex Ani Tiling", Vector) = (1,0.5,0,0)
        _NoiseTextureMask ("Noise Texture Mask", 2D) = "while" {}
        _MainPolorSpeed ("_MainPolorSpeed", Vector) = (0,0,0,0)
        _MaskPolorSpeed ("_MaskPolorSpeed", Vector) = (0,0,0,0)
        _DissolvePolorSpeed ("_DissolvePolorSpeed", Vector) = (0,0,0,0)
        _MainPolorTiling ("_MainPolorTiling", Vector) = (1,1,1,1)
        _MaskPolorTiling ("_MaskPolorTiling", Vector) = (1,1,1,1)
        _DissolvePolorTiling ("_DissolvePolorTiling", Vector) = (1,1,1,1)
        _BlendModeSrc ("Source Blend Mode", Float) = 5
        _BlendModeDst ("Destination Blend Mode", Float) = 10
        _CullMode ("Cull Mode", Float) = 0
        _ZWriteMode ("ZWrite Mode", Float) = 0
        _ZTestMode ("ZTest Mode", Float) = 4
        _ClipBox ("Clip Box", Vector) = (0,0,0,0)
        _ClipSoftness ("Clip Softness", Vector) = (0,0,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="true" }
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
            #pragma target 4.0
            #pragma vertex SourceVert
            #pragma fragment SourceFrag
            #pragma shader_feature_local __ UISTENCILCUT
            #pragma multi_compile_local SOURCE_PROGRAM_10 SOURCE_PROGRAM_11 SOURCE_PROGRAM_16 SOURCE_PROGRAM_19 SOURCE_PROGRAM_24 SOURCE_PROGRAM_27 SOURCE_PROGRAM_38 SOURCE_PROGRAM_40 SOURCE_PROGRAM_41 SOURCE_PROGRAM_43 SOURCE_PROGRAM_48 SOURCE_PROGRAM_50 SOURCE_PROGRAM_53 SOURCE_PROGRAM_55 SOURCE_PROGRAM_56 SOURCE_PROGRAM_57 SOURCE_PROGRAM_58 SOURCE_PROGRAM_59 SOURCE_PROGRAM_61 SOURCE_PROGRAM_62 SOURCE_PROGRAM_64 SOURCE_PROGRAM_69 SOURCE_PROGRAM_71 SOURCE_PROGRAM_89 SOURCE_PROGRAM_98 SOURCE_PROGRAM_102 SOURCE_PROGRAM_108 SOURCE_PROGRAM_110 SOURCE_PROGRAM_112 SOURCE_PROGRAM_121 SOURCE_PROGRAM_128 SOURCE_PROGRAM_129 SOURCE_PROGRAM_146 SOURCE_PROGRAM_148 SOURCE_PROGRAM_149 SOURCE_PROGRAM_150 SOURCE_PROGRAM_155 SOURCE_PROGRAM_159 SOURCE_PROGRAM_163 SOURCE_PROGRAM_164 SOURCE_PROGRAM_165 SOURCE_PROGRAM_177 SOURCE_PROGRAM_178 SOURCE_PROGRAM_179 SOURCE_PROGRAM_181 SOURCE_PROGRAM_182 SOURCE_PROGRAM_184 SOURCE_PROGRAM_185 SOURCE_PROGRAM_186 SOURCE_PROGRAM_188 SOURCE_PROGRAM_189 SOURCE_PROGRAM_192 SOURCE_PROGRAM_193 SOURCE_PROGRAM_194 SOURCE_PROGRAM_195 SOURCE_PROGRAM_196
            #include "UnityCG.cginc"
        #if defined(SOURCE_PROGRAM_10)
// Original program 10, source GLSL SHA256 2301e86f6e0856e0ce2efed8afc04759da31ad4dcbdd9b48d3bf5245b587880d
float4 _MainTex_ST;
float4 _Ani;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    output.w = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_11)
// Original program 11, source GLSL SHA256 01c563fa9dc9f7d8b2f9096771e094697e8013316914e33c7210186cb0ee38f6
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat1.x = u_xlat1.x * _AddColor2.w;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_16)
// Original program 16, source GLSL SHA256 06e9a0ea6465a7141c1e677d6b091f3dba1915db1a50de867176aa516d9292b7
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half4 phase0_Input0_0;
float4 u_xlat0;
half4 u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_1;
float u_xlat2;
half u_xlat16_3;
float3 u_xlat6;
half u_xlat16_7;

    phase0_Input0_0 = float4(input.vs_TEXCOORD0, input.vs_TEXCOORD2);
    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = phase0_Input0_0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_0.xy = u_xlat16_1.xx * (_UVNoiseIntensity).xx + phase0_Input0_0.xz;
    u_xlat16_0.zw = phase0_Input0_0.yw;
    u_xlat1 = tex2D(_MainTex, u_xlat16_0.xz);
    u_xlat2 = tex2D(_Tex2, u_xlat16_0.yw).w;
    u_xlat2 = u_xlat2 * _AddColor2.w;
    u_xlat0 = u_xlat1 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_7 = float(_IsGenerateAlpha);
    u_xlat16_3 = u_xlat16_7 * u_xlat16_3 + u_xlat16_1.w;
    u_xlat6.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat6.xyz;
    output.w = u_xlat2 * u_xlat16_3;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_19)
// Original program 19, source GLSL SHA256 35744a83528770c2bc92ae3d8783df12fbeadc2fad219c56fa6c52d334262fd1
float4 _MainTex_ST;
float4 _Tex2_ST;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat1.x = u_xlat1.x * _AddColor2.w;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_24)
// Original program 24, source GLSL SHA256 9d23016d2e61848c3083c0dd68bf800e68e69130aa4287121c2ba6c938a3a4f7
float4 _MainTex_ST;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    output.w = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat1.x = input.vs_TEXCOORD7.x + _MaskPower;
    u_xlat1.xyz = u_xlat1.xxx * u_xlat16_2.xyz;
    output.xyz = u_xlat1.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_27)
// Original program 27, source GLSL SHA256 c865f21f0501ebf215c4d18789d5a32615e217e2aa73a8ee43e01548627d8e55
float4 _MainTex_ST;
float4 _Tex2_ST;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half2 u_xlat16_0;
float u_xlat1;
float4 u_xlat2;
half4 u_xlat16_3;
half u_xlat16_4;
float3 u_xlat5;

    u_xlat16_0.xy = input.vs_TEXCOORD2.xy;
    u_xlat16_0.xy = clamp(u_xlat16_0.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_Tex2, u_xlat16_0.xy).w;
    u_xlat1 = u_xlat1 * _AddColor2.w;
    u_xlat16_0.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_4 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_0.x = u_xlat16_0.x * u_xlat16_4 + u_xlat16_3.w;
    u_xlat5.xyz = u_xlat16_3.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat5.xyz;
    output.w = u_xlat1 * u_xlat16_0.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_38)
// Original program 38, source GLSL SHA256 7378c6ea7a62890ecf850acd50d4fce146064382c9a0c2776d83aabe1b204297
float4 _MainTex_ST;
float4 _Tex2_ST;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_40)
// Original program 40, source GLSL SHA256 7e0c33e655b73cebaf8ce348c5f786362f6770b0af64f15517aaeab15e8a83eb
float4 _MainTex_ST;
float4 _Tex2_ST;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half2 u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_3.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_3.xy = clamp(u_xlat16_3.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_MainTex, u_xlat16_3.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_41)
// Original program 41, source GLSL SHA256 ce2a84fefa9eb7315995ba9c03c61aa6aa177ed697a9ef05cdfe95758df5c938
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half4 phase0_Input0_0;
float4 u_xlat0;
half4 u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_1;
float u_xlat2;
half u_xlat16_3;
float3 u_xlat6;
half u_xlat16_7;

    phase0_Input0_0 = float4(input.vs_TEXCOORD0, input.vs_TEXCOORD2);
    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = phase0_Input0_0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_0.xy = u_xlat16_1.xx * (_UVNoiseIntensity).xx + phase0_Input0_0.xz;
    u_xlat16_0.zw = phase0_Input0_0.yw;
    u_xlat1 = tex2D(_MainTex, u_xlat16_0.xz);
    u_xlat2 = tex2D(_Tex2, u_xlat16_0.yw).x;
    u_xlat2 = u_xlat2 * _AddColor2.x;
    u_xlat0 = u_xlat1 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_7 = float(_IsGenerateAlpha);
    u_xlat16_3 = u_xlat16_7 * u_xlat16_3 + u_xlat16_1.w;
    u_xlat6.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat6.xyz;
    output.w = u_xlat2 * u_xlat16_3;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_43)
// Original program 43, source GLSL SHA256 e90a365d2b59c453893ff851bc1d787c526e26babcbe6de603ed7d93a9b89c92
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _Ani2;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani2.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_48)
// Original program 48, source GLSL SHA256 7491dac8138327f5c0b29f5e1e05a8e05dadfaffe94ef17437afb564d639e060
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat0.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_50)
// Original program 50, source GLSL SHA256 7bf9a06cbbc21bb694884bccca3d62c47f23beca76345365654c3da9521123d6
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
float4 _UVNoiseAni;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
float4 u_xlat1;
half2 u_xlat16_1;
half4 u_xlat16_2;
half3 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_7;
float u_xlat8;
bool u_xlatb8;
half u_xlat16_9;
half u_xlat16_13;
half u_xlat16_14;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).w;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_2.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD3.x;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_2.y = input.vs_TEXCOORD3.y;
    u_xlat0.xy = tex2D(_DissolveSrc, u_xlat16_2.xy).xw;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8 = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8 * u_xlat4.x + u_xlat0.x;
    u_xlat16_9 = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_13 = _StartAmount * 2.0 + 1.0;
    u_xlat16_9 = u_xlat16_13 * u_xlat16_9 + (-_StartAmount);
    u_xlat0.x = u_xlat0.x + (-u_xlat16_9);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8 = _StartAmount + _StartAmount;
    u_xlat8 = float(1.0) / u_xlat8;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8 = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat1 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_7 = float(_IsGenerateAlpha);
    u_xlat16_14 = u_xlat16_7 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * (u_xlat16_14).xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_3.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_3.xyz = u_xlat4.xxx * u_xlat16_3.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_3.xyz;
    u_xlat0.xyz = u_xlat16_2.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_2.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_2.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_53)
// Original program 53, source GLSL SHA256 570a62726f97ab9a28572fd4290be7a14f72246cedca5a0767d134abbc3acad2
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat8.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat8.x = u_xlat8.x * _AddColor2.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat0.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_55)
// Original program 55, source GLSL SHA256 1a334bccca23d41646987e8886b4285f6eaa6abe7ad471f413057afa54d4d3b1
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat8.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat8.x = u_xlat8.x * _AddColor2.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat0.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_56)
// Original program 56, source GLSL SHA256 30daaef3aed53cd0afd9c5888891a145b2b3cba49277911e34582b096714abde
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half2 u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5.x = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5.x * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat8.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat8.x = u_xlat8.x * _AddColor2.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat16_5.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_5.xy = clamp(u_xlat16_5.xy, 0.0, 1.0);
    u_xlat2 = tex2D(_MainTex, u_xlat16_5.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5.x = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5.x + u_xlat16_3.w;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat0.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_57)
// Original program 57, source GLSL SHA256 7d865fb0a854dc2c9fa643d125c1320e3447cc557f6f89302405c79e899c3cc2
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
float4 _UVNoiseAni;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half4 phase0_Input0_0;
float4 u_xlat0;
half4 u_xlat16_0;
half4 u_xlat16_1;
half3 u_xlat16_2;
float3 u_xlat3;
bool u_xlatb3;
half u_xlat16_5;
half u_xlat16_6;
float3 u_xlat7;
float u_xlat11;
bool u_xlatb11;
half u_xlat16_13;

    phase0_Input0_0 = float4(input.vs_TEXCOORD0, input.vs_TEXCOORD2);
    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = phase0_Input0_0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_2.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD3.x;
    u_xlat16_0.xy = u_xlat16_1.xx * (_UVNoiseIntensity).xx + phase0_Input0_0.xz;
    u_xlat16_2.y = input.vs_TEXCOORD3.y;
    u_xlat3.xy = tex2D(_DissolveSrc, u_xlat16_2.xy).xw;
    u_xlat7.x = (-u_xlat3.x) + u_xlat3.y;
    u_xlat11 = float(_IsDisAlphaChannel);
    u_xlat3.x = u_xlat11 * u_xlat7.x + u_xlat3.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat3.x = (-u_xlat16_1.x) + u_xlat3.x;
    u_xlat7.x = u_xlat3.x + _StartAmount;
    u_xlat11 = _StartAmount + _StartAmount;
    u_xlat11 = float(1.0) / u_xlat11;
    u_xlat7.x = u_xlat11 * u_xlat7.x;
    u_xlat7.x = clamp(u_xlat7.x, 0.0, 1.0);
    u_xlat11 = u_xlat7.x * -2.0 + 3.0;
    u_xlat7.x = u_xlat7.x * u_xlat7.x;
    u_xlat7.x = u_xlat7.x * u_xlat11;
    u_xlat16_0.zw = phase0_Input0_0.yw;
    u_xlat11 = tex2D(_Tex2, u_xlat16_0.yw).x;
    u_xlat0 = tex2D(_MainTex, u_xlat16_0.xz);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat11 = u_xlat11 * _AddColor2.x;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2.x = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_6 = float(_IsGenerateAlpha);
    u_xlat16_13 = u_xlat16_6 * u_xlat16_2.x + u_xlat16_1.w;
    u_xlat16_13 = u_xlat11 * u_xlat16_13;
    u_xlatb11 = u_xlat3.x>=0.0;
    u_xlat7.y = u_xlatb11 ? 1.0 : float(0.0);
    u_xlat7.xy = (u_xlat16_13).xx * u_xlat7.xy;
    output.w = (_IsSoftDissolve != 0) ? u_xlat7.x : u_xlat7.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat7.x = u_xlat3.x * 100.0;
    u_xlat3.x = u_xlat3.x + (-_StartAmount);
    u_xlatb3 = u_xlat3.x>=0.0;
    u_xlat7.x = max(u_xlat7.x, 0.00100000005);
    u_xlat7.x = float(1.0) / u_xlat7.x;
    u_xlat7.x = u_xlat7.x * _DissolveScale;
    u_xlat7.x = clamp(u_xlat7.x, 0.0, 1.0);
    u_xlat16_2.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_2.xyz = u_xlat7.xxx * u_xlat16_2.xyz + _DissColor.xyz;
    u_xlat7.x = (u_xlatb3) ? 0.0 : 1.0;
    u_xlat3.x = u_xlatb3 ? 1.0 : float(0.0);
    u_xlat7.xyz = u_xlat16_2.xyz * u_xlat7.xxx;
    u_xlat3.xyz = u_xlat16_1.xyz * u_xlat3.xxx + u_xlat7.xyz;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_1.xyz : u_xlat3.xyz;
    u_xlat3.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat3.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_58)
// Original program 58, source GLSL SHA256 09c02e3856c88ec4d8b922fee3a2c02117f41fe8d165357736bf8fdde5eef87a
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _Ani2;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = _Time.yy * _Ani2.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat8.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat8.x = u_xlat8.x * _AddColor2.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat0.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_59)
// Original program 59, source GLSL SHA256 1d4284e1e0ad15b57be9ef5d8a1f6a1706201fe0fd7bd382f6aa35e26df82708
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
float4 _DisAni1;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;
float u_xlat8;
bool u_xlatb8;

    u_xlat0.xy = _Time.yy * _DisAni1.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.xy = u_xlat0.xy + input.vs_TEXCOORD3.xy;
    u_xlat0.xy = tex2D(_DissolveSrc, u_xlat0.xy).xw;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8 = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8 * u_xlat4.x + u_xlat0.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat0.x = u_xlat0.x + (-u_xlat16_1.x);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8 = _StartAmount + _StartAmount;
    u_xlat8 = float(1.0) / u_xlat8;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8 = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat4.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_61)
// Original program 61, source GLSL SHA256 96399c228d96af41d764305496eeae49979d49f3c1390adb6bf00435e1adfb73
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
float4 _UVNoiseAni;
float4 _DisAni1;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half4 phase0_Input0_0;
float4 u_xlat0;
half4 u_xlat16_0;
half4 u_xlat16_1;
half3 u_xlat16_2;
float3 u_xlat3;
bool u_xlatb3;
half u_xlat16_5;
half u_xlat16_6;
float3 u_xlat7;
float u_xlat11;
bool u_xlatb11;
half u_xlat16_13;

    phase0_Input0_0 = float4(input.vs_TEXCOORD0, input.vs_TEXCOORD2);
    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = phase0_Input0_0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_2.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD3.x;
    u_xlat16_0.xy = u_xlat16_1.xx * (_UVNoiseIntensity).xx + phase0_Input0_0.xz;
    u_xlat3.xy = _Time.yy * _DisAni1.zw;
    u_xlat3.xy = frac(u_xlat3.xy);
    u_xlat16_2.y = input.vs_TEXCOORD3.y;
    u_xlat3.xy = u_xlat16_2.xy + u_xlat3.xy;
    u_xlat3.xy = tex2D(_DissolveSrc, u_xlat3.xy).xw;
    u_xlat7.x = (-u_xlat3.x) + u_xlat3.y;
    u_xlat11 = float(_IsDisAlphaChannel);
    u_xlat3.x = u_xlat11 * u_xlat7.x + u_xlat3.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat3.x = (-u_xlat16_1.x) + u_xlat3.x;
    u_xlat7.x = u_xlat3.x + _StartAmount;
    u_xlat11 = _StartAmount + _StartAmount;
    u_xlat11 = float(1.0) / u_xlat11;
    u_xlat7.x = u_xlat11 * u_xlat7.x;
    u_xlat7.x = clamp(u_xlat7.x, 0.0, 1.0);
    u_xlat11 = u_xlat7.x * -2.0 + 3.0;
    u_xlat7.x = u_xlat7.x * u_xlat7.x;
    u_xlat7.x = u_xlat7.x * u_xlat11;
    u_xlat16_0.zw = phase0_Input0_0.yw;
    u_xlat11 = tex2D(_Tex2, u_xlat16_0.yw).w;
    u_xlat0 = tex2D(_MainTex, u_xlat16_0.xz);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat11 = u_xlat11 * _AddColor2.w;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2.x = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_6 = float(_IsGenerateAlpha);
    u_xlat16_13 = u_xlat16_6 * u_xlat16_2.x + u_xlat16_1.w;
    u_xlat16_13 = u_xlat11 * u_xlat16_13;
    u_xlatb11 = u_xlat3.x>=0.0;
    u_xlat7.y = u_xlatb11 ? 1.0 : float(0.0);
    u_xlat7.xy = (u_xlat16_13).xx * u_xlat7.xy;
    output.w = (_IsSoftDissolve != 0) ? u_xlat7.x : u_xlat7.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat7.x = u_xlat3.x * 100.0;
    u_xlat3.x = u_xlat3.x + (-_StartAmount);
    u_xlatb3 = u_xlat3.x>=0.0;
    u_xlat7.x = max(u_xlat7.x, 0.00100000005);
    u_xlat7.x = float(1.0) / u_xlat7.x;
    u_xlat7.x = u_xlat7.x * _DissolveScale;
    u_xlat7.x = clamp(u_xlat7.x, 0.0, 1.0);
    u_xlat16_2.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_2.xyz = u_xlat7.xxx * u_xlat16_2.xyz + _DissColor.xyz;
    u_xlat7.x = (u_xlatb3) ? 0.0 : 1.0;
    u_xlat3.x = u_xlatb3 ? 1.0 : float(0.0);
    u_xlat7.xyz = u_xlat16_2.xyz * u_xlat7.xxx;
    u_xlat3.xyz = u_xlat16_1.xyz * u_xlat3.xxx + u_xlat7.xyz;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_1.xyz : u_xlat3.xyz;
    u_xlat3.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat3.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_62)
// Original program 62, source GLSL SHA256 a6d980d09eebc621ac451d58a5f8b357dfdef80f8d45c536ae0af7061dff3d80
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
float4 _DisAni1;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;
float u_xlat8;
bool u_xlatb8;

    u_xlat0.xy = _Time.yy * _DisAni1.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.xy = u_xlat0.xy + input.vs_TEXCOORD3.xy;
    u_xlat0.xy = tex2D(_DissolveSrc, u_xlat0.xy).xw;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8 = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8 * u_xlat4.x + u_xlat0.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat0.x = u_xlat0.x + (-u_xlat16_1.x);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8 = _StartAmount + _StartAmount;
    u_xlat8 = float(1.0) / u_xlat8;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8 = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8;
    u_xlat8 = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat8 = u_xlat8 * _AddColor2.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlat16_1.x = u_xlat8 * u_xlat16_1.x;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat4.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_64)
// Original program 64, source GLSL SHA256 6ebb62d94653c1ba5d0dda07ccab3f22ec7f91caad5b13309027807a49e5dcb8
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
float4 _DissolveSrc2_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _DissolveSrc2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    u_xlat0.zw = input.in_TEXCOORD0.xy * _DissolveSrc2_ST.xy + _DissolveSrc2_ST.zw;
    output.vs_TEXCOORD3 = u_xlat0;
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;

    u_xlat0.xy = tex2D(_DissolveSrc2, input.vs_TEXCOORD3.zw).xw;
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat0.xy = u_xlat0.xy + u_xlat8.xy;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8.x = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8.x * u_xlat4.x + u_xlat0.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat0.x = u_xlat0.x * 0.5 + (-u_xlat16_1.x);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8.x = _StartAmount + _StartAmount;
    u_xlat8.x = float(1.0) / u_xlat8.x;
    u_xlat4.x = u_xlat8.x * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8.x = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat4.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_69)
// Original program 69, source GLSL SHA256 1ebf41375e1a7e93311b657d7e95ec721f29ee4cdecdc2d00e023478c04a7f79
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half3 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half3 u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = (-input.vs_TEXCOORD1.w) + _Amount;
    u_xlat16_1.x = u_xlat16_1.x + 1.0;
    u_xlat16_5.x = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5.x * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat16_5.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_5.xy = clamp(u_xlat16_5.xy, 0.0, 1.0);
    u_xlat2 = tex2D(_MainTex, u_xlat16_5.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_5.x = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat2.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5.x + u_xlat2.w;
    u_xlat16_5.xyz = u_xlat2.xyz * input.vs_TEXCOORD1.xyz;
    u_xlat8.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat8.x = u_xlat8.x * _AddColor2.w;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_3.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_3.xyz = u_xlat0.xxx * u_xlat16_3.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_3.xyz;
    u_xlat0.xyz = u_xlat16_5.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_5.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_71)
// Original program 71, source GLSL SHA256 16089b5b8611b56835f0ca2dee7025613223e296b05f1d4d9366a965e60a9524
float4 _MainTex_ST;
float4 _DisRotate;
float4 _DissolveSrc_ST;
float4 _UVNoiseAni;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.x = _Time.y * _DisRotate.y;
    u_xlat0.x = _DisRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
float4 u_xlat1;
half2 u_xlat16_1;
half4 u_xlat16_2;
half3 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_7;
float u_xlat8;
bool u_xlatb8;
half u_xlat16_9;
half u_xlat16_13;
half u_xlat16_14;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_2.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD3.x;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_2.y = input.vs_TEXCOORD3.y;
    u_xlat0.xy = tex2D(_DissolveSrc, u_xlat16_2.xy).xw;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8 = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8 * u_xlat4.x + u_xlat0.x;
    u_xlat16_9 = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_13 = _StartAmount * 2.0 + 1.0;
    u_xlat16_9 = u_xlat16_13 * u_xlat16_9 + (-_StartAmount);
    u_xlat0.x = u_xlat0.x + (-u_xlat16_9);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8 = _StartAmount + _StartAmount;
    u_xlat8 = float(1.0) / u_xlat8;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8 = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat1 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_7 = float(_IsGenerateAlpha);
    u_xlat16_14 = u_xlat16_7 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * (u_xlat16_14).xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_3.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_3.xyz = u_xlat4.xxx * u_xlat16_3.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_3.xyz;
    u_xlat0.xyz = u_xlat16_2.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_2.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_2.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_89)
// Original program 89, source GLSL SHA256 4398c4713bd70b2414ecb472999e3e37c8cfb1b15912af3c1bdbfbccd616f8ca
float4 _MainTex_ST;
float4 _MainRotate;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    output.w = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_98)
// Original program 98, source GLSL SHA256 c2459460bdabdd9833795b76608a93b4540426a90f80f7fa6e3c9d38ef8462b8
float4 _MainTex_ST;
float4 _Ani;
float4 _MainRotate;
float4 _UVNoiseAni;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = frac(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).w;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    output.w = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_102)
// Original program 102, source GLSL SHA256 12ca83f2525fda4b8143a1559a873dc940f52f6f6e92e182f8af324a4b10f552
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _MainRotate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half4 phase0_Input0_0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_2;
float3 u_xlat3;
half u_xlat16_4;

    phase0_Input0_0 = float4(input.vs_TEXCOORD0, input.vs_TEXCOORD2);
    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_1 = phase0_Input0_0;
    u_xlat16_1 = clamp(u_xlat16_1, 0.0, 1.0);
    u_xlat2 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat3.x = tex2D(_Tex2, u_xlat16_1.zw).w;
    u_xlat3.x = u_xlat3.x * _AddColor2.w;
    u_xlat1 = u_xlat2 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_4 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_4 + u_xlat16_2.w;
    output.w = u_xlat3.x * u_xlat16_0;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat3.x = input.vs_TEXCOORD7.x + _MaskPower;
    u_xlat3.xyz = u_xlat16_2.xyz * u_xlat3.xxx;
    output.xyz = u_xlat3.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_108)
// Original program 108, source GLSL SHA256 4073925b2eca4f587c9e1b76b2ca4335f2ba1690a3b525f13ac191ee90017de3
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
float4 _MainRotate;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat0.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_110)
// Original program 110, source GLSL SHA256 f03447a19c5a93935b88634d0e2e5124cd3eb46334edbfade81c6bcf304c5c1d
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _MaskRotate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MaskRotate.y;
    u_xlat0.x = _MaskRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat8.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat8.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat8.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half2 u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_3.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_3.xy = clamp(u_xlat16_3.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_MainTex, u_xlat16_3.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat1.x = u_xlat1.x * _AddColor2.w;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_112)
// Original program 112, source GLSL SHA256 75229697aa207b3821d93ccfefcd66d110efe5e7032ee22d8fd5f8bb792001ad
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _MaskRotate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MaskRotate.y;
    u_xlat0.x = _MaskRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat8.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat8.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat8.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat8.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat8.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat1.x = u_xlat1.x * _AddColor2.w;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_121)
// Original program 121, source GLSL SHA256 c08d94d2c4002bc6443f89be4055b7bc50720d98cbe8047bd2dae906b592601c
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _MaskRotate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MaskRotate.y;
    u_xlat0.x = _MaskRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat8.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat8.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat8.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_128)
// Original program 128, source GLSL SHA256 bc9a17b51f1f3cebbd9ddc789eb41311de68c1a3cb0aa67fc5038b3148f3cbe7
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _MaskRotate;
float4 _Tex3_ST;
half4 _AddColor3;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _Tex3;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD2 : TEXCOORD2;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat8.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat8.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.x = _Time.y * _MaskRotate.y;
    u_xlat0.x = _MaskRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.zw = input.in_TEXCOORD0.xy * _Tex3_ST.xy + _Tex3_ST.zw;
    output.vs_TEXCOORD2 = u_xlat0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half2 u_xlat16_0;
float u_xlat1;
float4 u_xlat2;
half4 u_xlat16_3;
half u_xlat16_4;
float3 u_xlat5;

    u_xlat16_0.xy = input.vs_TEXCOORD2.xy;
    u_xlat16_0.xy = clamp(u_xlat16_0.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_Tex2, u_xlat16_0.xy).x;
    u_xlat1 = u_xlat1 * _AddColor2.x;
    u_xlat16_0.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_4 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_0.x = u_xlat16_0.x * u_xlat16_4 + u_xlat16_3.w;
    u_xlat5.xyz = u_xlat16_3.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat5.xyz;
    u_xlat16_0.x = u_xlat1 * u_xlat16_0.x;
    u_xlat1 = tex2D(_Tex3, input.vs_TEXCOORD2.zw).x;
    u_xlat1 = u_xlat1 * _AddColor3.x;
    output.w = u_xlat16_0.x * u_xlat1;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_129)
// Original program 129, source GLSL SHA256 9ca5ee13bdd21e682c8bf5456e360b18cab45a26a0cbfdeec875c92bbf0ccd74
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _MaskRotate;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MaskRotate.y;
    u_xlat0.x = _MaskRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat8.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat8.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat8.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half3 u_xlat16_1;
float4 u_xlat2;
half3 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half3 u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = (-input.vs_TEXCOORD1.w) + _Amount;
    u_xlat16_1.x = u_xlat16_1.x + 1.0;
    u_xlat16_5.x = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5.x * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat16_5.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_5.xy = clamp(u_xlat16_5.xy, 0.0, 1.0);
    u_xlat2 = tex2D(_MainTex, u_xlat16_5.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_5.x = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat2.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5.x + u_xlat2.w;
    u_xlat16_5.xyz = u_xlat2.xyz * input.vs_TEXCOORD1.xyz;
    u_xlat8.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat8.x = u_xlat8.x * _AddColor2.w;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_3.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_3.xyz = u_xlat0.xxx * u_xlat16_3.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_3.xyz;
    u_xlat0.xyz = u_xlat16_5.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_5.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_146)
// Original program 146, source GLSL SHA256 f9554dfb73917db8a8c344e64585dcfdf61c24e84225bbff0da3b02974bf714e
float4 _MainTex_ST;
float4 _Ani;
float4 _ClipBox;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float u_xlat0;
bool u_xlatb0;
half u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;

    u_xlat0 = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0;
    u_xlat0 = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat16_1 = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1 = u_xlat16_1 * u_xlat16_5 + u_xlat16_3.w;
    u_xlat4.xyz = u_xlat16_3.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat4.xyz;
    output.w = u_xlat0 * u_xlat16_1;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_148)
// Original program 148, source GLSL SHA256 20b00fd548fc3a2c3cb1e4c306524a3d93c57722e826493bf0e5020c3ebe93c8
float4 _MainTex_ST;
float4 _ClipBox;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half2 u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_3.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_3.xy = clamp(u_xlat16_3.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_MainTex, u_xlat16_3.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_149)
// Original program 149, source GLSL SHA256 617b01ac00d9cc867318267a38b23c5a7315f71f35e7bd637ae42e92b9766f94
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _ClipBox;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half2 u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_3.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_3.xy = clamp(u_xlat16_3.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_MainTex, u_xlat16_3.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat1.x = u_xlat1.x * _AddColor2.w;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_150)
// Original program 150, source GLSL SHA256 5c12e41bb7c3dc0fb05133353220a643df242ee59637c37499402bfa578d5325
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_155)
// Original program 155, source GLSL SHA256 654235475d421a4e30de1b2ad3401caf3b4fa90b428e886eb591daeb08a48f8d
float4 _MainTex_ST;
float4 _ClipBox;
float4 _DissolveSrc_ST;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half3 u_xlat16_1;
float4 u_xlat2;
half3 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
half3 u_xlat16_5;
float2 u_xlat8;
bool u_xlatb8;
float u_xlat12;

    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = tex2D(_DissolveSrc, input.vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = (-input.vs_TEXCOORD1.w) + _Amount;
    u_xlat16_1.x = u_xlat16_1.x + 1.0;
    u_xlat16_5.x = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5.x * u_xlat16_1.x + (-_StartAmount);
    u_xlat4 = u_xlat4 + (-u_xlat16_1.x);
    u_xlat8.x = u_xlat4 + _StartAmount;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat8.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8.x;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_5.x = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat2.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5.x + u_xlat2.w;
    u_xlat16_5.xyz = u_xlat2.xyz * input.vs_TEXCOORD1.xyz;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    u_xlat16_1.x = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat0.x = u_xlat4 * 100.0;
    u_xlat4 = u_xlat4 + (-_StartAmount);
    u_xlatb4 = u_xlat4>=0.0;
    u_xlat0.x = max(u_xlat0.x, 0.00100000005);
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat0.x = u_xlat0.x * _DissolveScale;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat16_3.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_3.xyz = u_xlat0.xxx * u_xlat16_3.xyz + _DissColor.xyz;
    u_xlat0.x = (u_xlatb4) ? 0.0 : 1.0;
    u_xlat4 = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.xzw = u_xlat0.xxx * u_xlat16_3.xyz;
    u_xlat0.xyz = u_xlat16_5.xyz * (u_xlat4).xxx + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_5.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_159)
// Original program 159, source GLSL SHA256 3036d9b7eedcf39e0a3d9801e3fb587506df11ffbe1f96f3640c780f46bfa9bc
float4 _MainTex_ST;
float4 _ClipBox;
float4 _MainRotate;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float u_xlat0;
bool u_xlatb0;
half u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;

    u_xlat0 = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0;
    u_xlat0 = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat16_1 = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1 = u_xlat16_1 * u_xlat16_5 + u_xlat16_3.w;
    u_xlat4.xyz = u_xlat16_3.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat4.xyz;
    output.w = u_xlat0 * u_xlat16_1;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_163)
// Original program 163, source GLSL SHA256 c2ba0c8706e90887994684a86cc96bbf2434fc2e942d7150f65b2bea94d23499
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _MaskRotate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half4 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MaskRotate.y;
    u_xlat0.x = _MaskRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat8.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat8.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat8.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy + input.in_TEXCOORD0.zw;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half2 u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_3.xy = input.vs_TEXCOORD0.xy;
    u_xlat16_3.xy = clamp(u_xlat16_3.xy, 0.0, 1.0);
    u_xlat1 = tex2D(_MainTex, u_xlat16_3.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_164)
// Original program 164, source GLSL SHA256 d604e079e9e56f258dc2635f9f61e8af9ca09813471c28a3ad3dbf9c1f69e186
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _Ani2;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani2.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half4 u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0.x = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_2.w = u_xlat16_0.x * u_xlat16_3 + u_xlat16_2.w;
    u_xlat0 = tex2D(_Tex2, input.vs_TEXCOORD2.xy);
    u_xlat0 = u_xlat0 * _AddColor2;
    u_xlat16_0 = u_xlat0 * u_xlat16_2;
    u_xlat1.xyz = u_xlat16_0.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.w = u_xlat16_0.w;
    output.w = clamp(output.w, 0.0, 1.0);
    output.xyz = u_xlat1.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_165)
// Original program 165, source GLSL SHA256 cc27c033e841e74a1cbebfc25414eb8feb141f0b431b19d586734f694918bb1e
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half4 u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0.x = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_2.w = u_xlat16_0.x * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = tex2D(_Tex2, input.vs_TEXCOORD2.xy).xyz;
    u_xlat0 = u_xlat1.xyzx * _AddColor2.xyzx;
    u_xlat16_0 = u_xlat0 * u_xlat16_2;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0.w * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat1.xyz = u_xlat16_0.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_177)
// Original program 177, source GLSL SHA256 2301e86f6e0856e0ce2efed8afc04759da31ad4dcbdd9b48d3bf5245b587880d
float4 _MainTex_ST;
float4 _Ani;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    output.w = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_178)
// Original program 178, source GLSL SHA256 d8bbf82bd9df2519f0b422618ced0db4a44ea40570e058519e5b4f5880cbe762
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_179)
// Original program 179, source GLSL SHA256 2672f702233aac46eefa9ed2c216932d34035ada2ba8c114cf41486b3048b095
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat0.x = u_xlat0.x * _AddColor2.x;
    output.w = u_xlat0.x * u_xlat16_10;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_181)
// Original program 181, source GLSL SHA256 1d4284e1e0ad15b57be9ef5d8a1f6a1706201fe0fd7bd382f6aa35e26df82708
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
float4 _DisAni1;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
half3 u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;
float u_xlat8;
bool u_xlatb8;

    u_xlat0.xy = _Time.yy * _DisAni1.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.xy = u_xlat0.xy + input.vs_TEXCOORD3.xy;
    u_xlat0.xy = tex2D(_DissolveSrc, u_xlat0.xy).xw;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8 = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8 * u_xlat4.x + u_xlat0.x;
    u_xlat16_1.x = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_5 = _StartAmount * 2.0 + 1.0;
    u_xlat16_1.x = u_xlat16_5 * u_xlat16_1.x + (-_StartAmount);
    u_xlat0.x = u_xlat0.x + (-u_xlat16_1.x);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8 = _StartAmount + _StartAmount;
    u_xlat8 = float(1.0) / u_xlat8;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8 = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8;
    u_xlat16_1.x = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5 + u_xlat16_3.w;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * u_xlat16_1.xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_1.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_1.xyz = u_xlat4.xxx * u_xlat16_1.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat16_3.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_3.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_182)
// Original program 182, source GLSL SHA256 9695d8cedfc93d8e4ab5f041e544b4fc3896176ccdffb12d0615267ad558f0c2
float4 _MainTex_ST;
float4 _DissolveSrc_ST;
float4 _UVNoiseAni;
float4 _DisAni1;
half4 _DissColor;
half4 _ColorAnimate;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
half _Amount;
half _StartAmount;
half _DissolveScale;
float _IsDisAlphaChannel;
float _IsSoftDissolve;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _DissolveSrc;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_TEXCOORD1 : TEXCOORD1;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD3 : TEXCOORD3;
    half4 vs_TEXCOORD7 : TEXCOORD7;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * sourceMatrixVP[1];
    u_xlat1 = sourceMatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = sourceMatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    output.position = sourceMatrixVP[3] * u_xlat0.wwww + u_xlat1;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    output.vs_TEXCOORD3.xy = u_xlat0.xy;
    output.vs_TEXCOORD3.zw = float2(0.0, 0.0);
    output.vs_TEXCOORD7 = input.in_TEXCOORD1;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float3 u_xlat0;
bool u_xlatb0;
float4 u_xlat1;
half2 u_xlat16_1;
half4 u_xlat16_2;
half3 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_7;
float u_xlat8;
bool u_xlatb8;
half u_xlat16_9;
half u_xlat16_13;
half u_xlat16_14;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_2.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD3.x;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat0.xy = _Time.yy * _DisAni1.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat16_2.y = input.vs_TEXCOORD3.y;
    u_xlat0.xy = u_xlat0.xy + u_xlat16_2.xy;
    u_xlat0.xy = tex2D(_DissolveSrc, u_xlat0.xy).xw;
    u_xlat4.x = (-u_xlat0.x) + u_xlat0.y;
    u_xlat8 = float(_IsDisAlphaChannel);
    u_xlat0.x = u_xlat8 * u_xlat4.x + u_xlat0.x;
    u_xlat16_9 = input.vs_TEXCOORD7.y + _Amount;
    u_xlat16_13 = _StartAmount * 2.0 + 1.0;
    u_xlat16_9 = u_xlat16_13 * u_xlat16_9 + (-_StartAmount);
    u_xlat0.x = u_xlat0.x + (-u_xlat16_9);
    u_xlat4.x = u_xlat0.x + _StartAmount;
    u_xlat8 = _StartAmount + _StartAmount;
    u_xlat8 = float(1.0) / u_xlat8;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat8 = u_xlat4.x * -2.0 + 3.0;
    u_xlat4.x = u_xlat4.x * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * u_xlat8;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat1 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_7 = float(_IsGenerateAlpha);
    u_xlat16_14 = u_xlat16_7 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlatb8 = u_xlat0.x>=0.0;
    u_xlat4.y = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat4.xy = u_xlat4.xy * (u_xlat16_14).xx;
    output.w = (_IsSoftDissolve != 0) ? u_xlat4.x : u_xlat4.y;
    output.w = clamp(output.w, 0.0, 1.0);
    u_xlat4.x = u_xlat0.x * 100.0;
    u_xlat0.x = u_xlat0.x + (-_StartAmount);
    u_xlatb0 = u_xlat0.x>=0.0;
    u_xlat4.x = max(u_xlat4.x, 0.00100000005);
    u_xlat4.x = float(1.0) / u_xlat4.x;
    u_xlat4.x = u_xlat4.x * _DissolveScale;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat16_3.xyz = (-_DissColor.xyz) + _ColorAnimate.xyz;
    u_xlat16_3.xyz = u_xlat4.xxx * u_xlat16_3.xyz + _DissColor.xyz;
    u_xlat4.x = (u_xlatb0) ? 0.0 : 1.0;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat4.xyz = u_xlat4.xxx * u_xlat16_3.xyz;
    u_xlat0.xyz = u_xlat16_2.xyz * u_xlat0.xxx + u_xlat4.xyz;
    u_xlat16_2.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_2.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    return output;
}

        #elif defined(SOURCE_PROGRAM_184)
// Original program 184, source GLSL SHA256 5b364fb859cdfff3c3289089ca960a0ec4c04cbbbc59062ba9a024147472b702
float4 _MainTex_ST;
float4 _ClipBox;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float u_xlat0;
bool u_xlatb0;
half u_xlat16_1;
float4 u_xlat2;
half4 u_xlat16_3;
float3 u_xlat4;
half u_xlat16_5;

    u_xlat0 = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0;
    u_xlat0 = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat16_1 = float(_IsGenerateAlpha);
    u_xlat2 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_3 = u_xlat2 * input.vs_TEXCOORD1;
    u_xlat16_5 = u_xlat2.x * input.vs_TEXCOORD1.x + (-u_xlat16_3.w);
    u_xlat16_1 = u_xlat16_1 * u_xlat16_5 + u_xlat16_3.w;
    u_xlat4.xyz = u_xlat16_3.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat4.xyz;
    output.w = u_xlat0 * u_xlat16_1;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_185)
// Original program 185, source GLSL SHA256 58c1395bcadc71a0a910a898e8a5fbe303837f0e04185005054994c5831ce274
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _Tex3_ST;
float4 _UVNoiseAni;
half4 _AddColor3;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _Tex3;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD2 : TEXCOORD2;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.zw = input.in_TEXCOORD0.xy * _Tex3_ST.xy + _Tex3_ST.zw;
    output.vs_TEXCOORD2 = u_xlat0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat0.x = u_xlat0.x * _AddColor2.w;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_10;
    u_xlat0.x = tex2D(_Tex3, input.vs_TEXCOORD2.zw).w;
    u_xlat0.x = u_xlat0.x * _AddColor3.w;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_1.x;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_186)
// Original program 186, source GLSL SHA256 00969c2b7e3176694dd7f7716a9fe4f6ba8e28b2c3e05f723a50efa79c6bf613
float4 _MainTex_ST;
float4 _Tex2_ST;
float4 _ClipBox;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_188)
// Original program 188, source GLSL SHA256 79fcf5e542229c5b7ca8ee0c4b38631d1e2dfc147f837a95952227c8f3c6cc44
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).w;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat0.x = u_xlat0.x * _AddColor2.x;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_10;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_189)
// Original program 189, source GLSL SHA256 375ac74a1c3b1b0f472cc814ac08ac1604b26940ed543fa0d5310647abdf7305
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float2 u_xlat4;

    u_xlat0.xy = _Time.yy * _Ani.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat4.xy = input.in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat0.xy = u_xlat0.xy + u_xlat4.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat0.x = u_xlat0.x * _AddColor2.x;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_10;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_192)
// Original program 192, source GLSL SHA256 bfc3237171379dfb2cc7b8df7204783c8b1a816a0904d75e37dfc11af2f9f855
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _Tex3_ST;
float4 _MainRotate;
float4 _UVNoiseAni;
half4 _AddColor3;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _Tex3;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD2 : TEXCOORD2;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = frac(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.zw = input.in_TEXCOORD0.xy * _Tex3_ST.xy + _Tex3_ST.zw;
    output.vs_TEXCOORD2 = u_xlat0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).w;
    u_xlat0.x = u_xlat0.x * _AddColor2.w;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_10;
    u_xlat0.x = tex2D(_Tex3, input.vs_TEXCOORD2.zw).w;
    u_xlat0.x = u_xlat0.x * _AddColor3.w;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_1.x;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_193)
// Original program 193, source GLSL SHA256 b69dea616c0d3e17282d47cdaa66c63bfd7910d2696c9461014f521aa143f904
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _MainRotate;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = frac(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_194)
// Original program 194, source GLSL SHA256 a7da3ccc430700fec74071fd93e9fd7aae1553e0a8245c5e87f7f3b7dbb00ab3
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _MainRotate;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = frac(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).w;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat0.x = u_xlat0.x * _AddColor2.x;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_10;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_195)
// Original program 195, source GLSL SHA256 381e540d48d111a7b532543661490c6bc1747b95e3347dd719ad7d8adcfb1eca
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _MainRotate;
float4 _UVNoiseAni;
half4 _AddColor2;
half4 _AddColor;
float _UVNoiseIntensity;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _UVNoiseTex;
sampler2D _MainTex;
sampler2D _Tex2;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    half2 vs_TEXCOORD2 : TEXCOORD2;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    float2 vs_TEXCOORD9 : TEXCOORD9;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = frac(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
float4 u_xlat0;
bool u_xlatb0;
half4 u_xlat16_1;
half u_xlat16_2;
half u_xlat16_5;
half u_xlat16_10;

    u_xlat0.xy = _Time.yy * _UVNoiseAni.zw;
    u_xlat0.xy = input.vs_TEXCOORD0.xy * _UVNoiseAni.xy + u_xlat0.xy;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat0.x = tex2D(_UVNoiseTex, u_xlat0.xy).x;
    u_xlat16_1.x = u_xlat0.x + -0.5;
    u_xlat16_1.x = u_xlat16_1.x * 0.100000001;
    u_xlat16_1.x = u_xlat16_1.x * _UVNoiseIntensity + input.vs_TEXCOORD0.x;
    u_xlat16_1.y = input.vs_TEXCOORD0.y;
    u_xlat0 = tex2D(_MainTex, u_xlat16_1.xy);
    u_xlat0 = u_xlat0 * _AddColor;
    u_xlat16_1 = u_xlat0 * input.vs_TEXCOORD1;
    u_xlat16_2 = u_xlat0.x * input.vs_TEXCOORD1.x + (-u_xlat16_1.w);
    u_xlat16_5 = float(_IsGenerateAlpha);
    u_xlat16_10 = u_xlat16_5 * u_xlat16_2 + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat0.xyz;
    u_xlat0.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat0.x = u_xlat0.x * _AddColor2.x;
    u_xlat16_1.x = u_xlat0.x * u_xlat16_10;
    u_xlat0.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    output.w = u_xlat0.x * u_xlat16_1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #elif defined(SOURCE_PROGRAM_196)
// Original program 196, source GLSL SHA256 f9c835b36be5d6c660e36849f4effacf6a3422442dc789a1d9005bc61bda2092
float4 _MainTex_ST;
float4 _Ani;
float4 _Tex2_ST;
float4 _ClipBox;
float4 _Tex3_ST;
float4 _Ani3;
float4 _MainRotate;
half4 _AddColor3;
half4 _AddColor2;
half4 _AddColor;
float _MaskPower;
float _IsGenerateAlpha;
sampler2D _MainTex;
sampler2D _Tex2;
sampler2D _Tex3;
struct SourceInput
{
    float4 in_POSITION0 : POSITION0;
    half2 in_TEXCOORD0 : TEXCOORD0;
    half4 in_COLOR0 : COLOR0;
};
struct SourceOutput
{
    float4 position : SV_POSITION;
    half2 vs_TEXCOORD0 : TEXCOORD0;
    float2 vs_TEXCOORD9 : TEXCOORD9;
    half4 vs_TEXCOORD1 : TEXCOORD1;
    half4 vs_TEXCOORD2 : TEXCOORD2;
};
SourceOutput SourceVert(SourceInput input)
{
    SourceOutput output = (SourceOutput)0;
    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);
    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;
float3 u_xlat2;
half2 u_xlat16_3;
float2 u_xlat8;

    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = input.in_TEXCOORD0.xy + float2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + float2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = frac(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    output.vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = input.in_POSITION0.yyyy * sourceObjectToWorld[1];
    u_xlat0 = sourceObjectToWorld[0] * input.in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = sourceObjectToWorld[2] * input.in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + sourceObjectToWorld[3];
    u_xlat0.xy = sourceObjectToWorld[3].xy * input.in_POSITION0.ww + u_xlat0.xy;
    output.vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * sourceMatrixVP[1];
    u_xlat0 = sourceMatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = sourceMatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    output.position = sourceMatrixVP[3] * u_xlat1.wwww + u_xlat0;
    output.vs_TEXCOORD1 = input.in_COLOR0;
    u_xlat0.xy = _Time.yy * _Ani3.zw;
    u_xlat0.xy = frac(u_xlat0.xy);
    u_xlat8.xy = input.in_TEXCOORD0.xy * _Tex3_ST.xy + _Tex3_ST.zw;
    u_xlat0.zw = u_xlat0.xy + u_xlat8.xy;
    u_xlat0.xy = input.in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    output.vs_TEXCOORD2 = u_xlat0;
    return output;
}
half4 SourceFrag(SourceOutput input) : SV_Target
{
    half4 output = 0;
half u_xlat16_0;
float4 u_xlat1;
bool u_xlatb1;
half4 u_xlat16_2;
half u_xlat16_3;

    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = tex2D(_MainTex, input.vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * input.vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * input.vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * float3(float3(_MaskPower, _MaskPower, _MaskPower));
    output.xyz = u_xlat1.xyz;
    u_xlat1.x = tex2D(_Tex2, input.vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = tex2D(_Tex3, input.vs_TEXCOORD2.zw).w;
    u_xlat1.x = u_xlat1.x * _AddColor3.w;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(input.vs_TEXCOORD9.y), abs(input.vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    output.w = u_xlat16_0 * u_xlat1.x;
    output.w = clamp(output.w, 0.0, 1.0);
    return output;
}

        #else
        #error Exact_original_program_keyword_is_required
        #endif
            ENDCG
        }
    }
}
