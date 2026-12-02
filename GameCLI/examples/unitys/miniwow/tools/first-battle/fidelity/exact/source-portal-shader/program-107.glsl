#ifdef VERTEX
#version 100

uniform 	vec4 _Time;
uniform 	vec4 hlslcc_mtx4x4unity_ObjectToWorld[4];
uniform 	vec4 hlslcc_mtx4x4unity_MatrixVP[4];
uniform 	vec4 _MainTex_ST;
uniform 	vec4 _Ani;
uniform 	vec4 _Tex2_ST;
uniform 	vec4 _Tex3_ST;
uniform 	vec4 _MainRotate;
attribute highp vec4 in_POSITION0;
attribute mediump vec2 in_TEXCOORD0;
attribute mediump vec4 in_COLOR0;
varying mediump vec2 vs_TEXCOORD0;
varying mediump vec4 vs_TEXCOORD1;
varying mediump vec4 vs_TEXCOORD2;
vec4 u_xlat0;
vec4 u_xlat1;
vec3 u_xlat2;
mediump vec2 u_xlat16_3;
vec2 u_xlat8;
void main()
{
    u_xlat0.x = _Time.y * _MainRotate.y;
    u_xlat0.x = _MainRotate.x * 0.0174520072 + u_xlat0.x;
    u_xlat1.x = cos(u_xlat0.x);
    u_xlat0.x = sin(u_xlat0.x);
    u_xlat2.x = (-u_xlat0.x);
    u_xlat2.y = u_xlat1.x;
    u_xlat2.z = u_xlat0.x;
    u_xlat16_3.xy = in_TEXCOORD0.xy + vec2(-0.5, -0.5);
    u_xlat0.x = dot(u_xlat2.yx, u_xlat16_3.xy);
    u_xlat0.y = dot(u_xlat2.zy, u_xlat16_3.xy);
    u_xlat16_3.xy = u_xlat0.xy + vec2(0.5, 0.5);
    u_xlat0.xy = u_xlat16_3.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    u_xlat8.xy = _Time.yy * _Ani.zw;
    u_xlat8.xy = fract(u_xlat8.xy);
    u_xlat0.xy = u_xlat8.xy + u_xlat0.xy;
    vs_TEXCOORD0.xy = u_xlat0.xy;
    u_xlat0 = in_POSITION0.yyyy * hlslcc_mtx4x4unity_ObjectToWorld[1];
    u_xlat0 = hlslcc_mtx4x4unity_ObjectToWorld[0] * in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = hlslcc_mtx4x4unity_ObjectToWorld[2] * in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + hlslcc_mtx4x4unity_ObjectToWorld[3];
    u_xlat1 = u_xlat0.yyyy * hlslcc_mtx4x4unity_MatrixVP[1];
    u_xlat1 = hlslcc_mtx4x4unity_MatrixVP[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = hlslcc_mtx4x4unity_MatrixVP[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = hlslcc_mtx4x4unity_MatrixVP[3] * u_xlat0.wwww + u_xlat1;
    vs_TEXCOORD1 = in_COLOR0;
    u_xlat0.xy = in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    u_xlat0.zw = in_TEXCOORD0.xy * _Tex3_ST.xy + _Tex3_ST.zw;
    vs_TEXCOORD2 = u_xlat0;
    return;
}

#endif
#ifdef FRAGMENT
#version 100
#ifdef GL_EXT_shader_framebuffer_fetch
#extension GL_EXT_shader_framebuffer_fetch : enable
#endif

#ifdef GL_FRAGMENT_PRECISION_HIGH
    precision highp float;
#else
    precision mediump float;
#endif
precision highp int;
uniform 	mediump vec4 _AddColor3;
uniform 	mediump vec4 _AddColor2;
uniform 	mediump vec4 _AddColor;
uniform 	float _MaskPower;
uniform 	int _IsGenerateAlpha;
uniform lowp sampler2D _MainTex;
uniform lowp sampler2D _Tex2;
uniform lowp sampler2D _Tex3;
varying mediump vec2 vs_TEXCOORD0;
varying mediump vec4 vs_TEXCOORD1;
varying mediump vec4 vs_TEXCOORD2;
#define SV_Target0 gl_FragData[0]
mediump float u_xlat16_0;
vec4 u_xlat1;
mediump vec4 u_xlat16_2;
mediump float u_xlat16_3;
void main()
{
    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat1 = texture2D(_MainTex, vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * vs_TEXCOORD1;
    u_xlat16_3 = u_xlat1.x * vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3 + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * vec3(vec3(_MaskPower, _MaskPower, _MaskPower));
    SV_Target0.xyz = u_xlat1.xyz;
    u_xlat1.x = texture2D(_Tex2, vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = texture2D(_Tex3, vs_TEXCOORD2.zw).x;
    u_xlat1.x = u_xlat1.x * _AddColor3.x;
    SV_Target0.w = u_xlat16_0 * u_xlat1.x;
    SV_Target0.w = clamp(SV_Target0.w, 0.0, 1.0);
    return;
}

#endif
