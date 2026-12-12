#ifdef VERTEX
#version 100

uniform 	vec4 hlslcc_mtx4x4unity_ObjectToWorld[4];
uniform 	vec4 hlslcc_mtx4x4unity_MatrixVP[4];
uniform 	vec4 _MainTex_ST;
uniform 	vec4 _Tex2_ST;
uniform 	vec4 _ClipBox;
attribute highp vec4 in_POSITION0;
attribute mediump vec4 in_TEXCOORD0;
attribute mediump vec4 in_COLOR0;
varying mediump vec2 vs_TEXCOORD0;
varying mediump vec2 vs_TEXCOORD2;
varying mediump vec4 vs_TEXCOORD1;
varying highp vec2 vs_TEXCOORD9;
vec4 u_xlat0;
vec4 u_xlat1;
void main()
{
    u_xlat0.xy = in_TEXCOORD0.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    vs_TEXCOORD0.xy = u_xlat0.xy + in_TEXCOORD0.zw;
    u_xlat0.xy = in_TEXCOORD0.xy * _Tex2_ST.xy + _Tex2_ST.zw;
    vs_TEXCOORD2.xy = u_xlat0.xy;
    u_xlat0 = in_POSITION0.yyyy * hlslcc_mtx4x4unity_ObjectToWorld[1];
    u_xlat0 = hlslcc_mtx4x4unity_ObjectToWorld[0] * in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = hlslcc_mtx4x4unity_ObjectToWorld[2] * in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + hlslcc_mtx4x4unity_ObjectToWorld[3];
    u_xlat0.xy = hlslcc_mtx4x4unity_ObjectToWorld[3].xy * in_POSITION0.ww + u_xlat0.xy;
    vs_TEXCOORD9.xy = u_xlat0.xy * _ClipBox.zw + _ClipBox.xy;
    u_xlat0 = u_xlat1.yyyy * hlslcc_mtx4x4unity_MatrixVP[1];
    u_xlat0 = hlslcc_mtx4x4unity_MatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = hlslcc_mtx4x4unity_MatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    gl_Position = hlslcc_mtx4x4unity_MatrixVP[3] * u_xlat1.wwww + u_xlat0;
    vs_TEXCOORD1 = in_COLOR0;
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
uniform 	mediump vec4 _AddColor2;
uniform 	mediump vec4 _AddColor;
uniform 	float _MaskPower;
uniform 	int _IsGenerateAlpha;
uniform lowp sampler2D _MainTex;
uniform lowp sampler2D _Tex2;
varying mediump vec2 vs_TEXCOORD0;
varying mediump vec2 vs_TEXCOORD2;
varying mediump vec4 vs_TEXCOORD1;
varying highp vec2 vs_TEXCOORD9;
#define SV_Target0 gl_FragData[0]
mediump float u_xlat16_0;
vec4 u_xlat1;
bool u_xlatb1;
mediump vec4 u_xlat16_2;
mediump vec2 u_xlat16_3;
void main()
{
    u_xlat16_0 = float(_IsGenerateAlpha);
    u_xlat16_3.xy = vs_TEXCOORD0.xy;
    u_xlat16_3.xy = clamp(u_xlat16_3.xy, 0.0, 1.0);
    u_xlat1 = texture2D(_MainTex, u_xlat16_3.xy);
    u_xlat1 = u_xlat1 * _AddColor;
    u_xlat16_2 = u_xlat1 * vs_TEXCOORD1;
    u_xlat16_3.x = u_xlat1.x * vs_TEXCOORD1.x + (-u_xlat16_2.w);
    u_xlat16_0 = u_xlat16_0 * u_xlat16_3.x + u_xlat16_2.w;
    u_xlat1.xyz = u_xlat16_2.xyz * vec3(vec3(_MaskPower, _MaskPower, _MaskPower));
    SV_Target0.xyz = u_xlat1.xyz;
    u_xlat1.x = texture2D(_Tex2, vs_TEXCOORD2.xy).x;
    u_xlat1.x = u_xlat1.x * _AddColor2.x;
    u_xlat16_0 = u_xlat16_0 * u_xlat1.x;
    u_xlat1.x = max(abs(vs_TEXCOORD9.y), abs(vs_TEXCOORD9.x));
    u_xlatb1 = 1.0>=u_xlat1.x;
    u_xlat1.x = u_xlatb1 ? 1.0 : float(0.0);
    SV_Target0.w = u_xlat16_0 * u_xlat1.x;
    SV_Target0.w = clamp(SV_Target0.w, 0.0, 1.0);
    return;
}

#endif
