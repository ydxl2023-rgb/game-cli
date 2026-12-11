#ifdef VERTEX
#version 100

uniform 	vec4 hlslcc_mtx4x4unity_ObjectToWorld[4];
uniform 	vec4 hlslcc_mtx4x4unity_MatrixVP[4];
attribute highp vec4 in_POSITION0;
attribute highp vec2 in_TEXCOORD0;
attribute highp vec4 in_COLOR0;
varying highp vec2 vs_TEXCOORD0;
varying highp vec4 vs_COLOR0;
varying highp vec3 vs_TEXCOORD1;
vec4 u_xlat0;
vec4 u_xlat1;
void main()
{
    u_xlat0 = in_POSITION0.yyyy * hlslcc_mtx4x4unity_ObjectToWorld[1];
    u_xlat0 = hlslcc_mtx4x4unity_ObjectToWorld[0] * in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = hlslcc_mtx4x4unity_ObjectToWorld[2] * in_POSITION0.zzzz + u_xlat0;
    u_xlat1 = u_xlat0 + hlslcc_mtx4x4unity_ObjectToWorld[3];
    vs_TEXCOORD1.xyz = hlslcc_mtx4x4unity_ObjectToWorld[3].xyz * in_POSITION0.www + u_xlat0.xyz;
    u_xlat0 = u_xlat1.yyyy * hlslcc_mtx4x4unity_MatrixVP[1];
    u_xlat0 = hlslcc_mtx4x4unity_MatrixVP[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = hlslcc_mtx4x4unity_MatrixVP[2] * u_xlat1.zzzz + u_xlat0;
    gl_Position = hlslcc_mtx4x4unity_MatrixVP[3] * u_xlat1.wwww + u_xlat0;
    vs_TEXCOORD0.xy = in_TEXCOORD0.xy;
    vs_COLOR0 = in_COLOR0;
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
uniform 	float _Glitter;
uniform 	mediump vec3 _GlitterColor;
uniform 	mediump vec4 _GhostColor;
uniform 	mediump float _Ghost;
uniform lowp sampler2D _MainTex;
varying highp vec2 vs_TEXCOORD0;
varying highp vec4 vs_COLOR0;
#define SV_Target0 gl_FragData[0]
vec4 u_xlat0;
vec4 u_xlat1;
mediump vec3 u_xlat16_2;
mediump vec4 u_xlat16_3;
mediump vec4 u_xlat16_4;
void main()
{
    u_xlat0 = texture2D(_MainTex, vs_TEXCOORD0.xy);
    u_xlat1 = u_xlat0 * vs_COLOR0;
    u_xlat16_2.x = dot(u_xlat1.xyz, vec3(0.298999995, 0.587000012, 0.114));
    u_xlat16_2.xyz = (-u_xlat0.xyz) * vs_COLOR0.xyz + u_xlat16_2.xxx;
    u_xlat16_2.xyz = vec3(_Ghost) * u_xlat16_2.xyz + u_xlat1.xyz;
    u_xlat16_3.xyz = u_xlat16_2.xyz * _GhostColor.xyz;
    u_xlat16_3.xyz = u_xlat16_3.xyz * _GhostColor.www;
    u_xlat16_4.xyz = (-u_xlat16_2.xyz);
    u_xlat16_3.w = u_xlat1.w * _GhostColor.w;
    u_xlat16_4.w = (-u_xlat1.w);
    u_xlat16_3 = u_xlat16_3 + u_xlat16_4;
    u_xlat16_2.xyz = vec3(_Ghost) * u_xlat16_3.xyz + u_xlat16_2.xyz;
    SV_Target0.w = _Ghost * u_xlat16_3.w + u_xlat1.w;
    u_xlat0.xyz = _GlitterColor.xyz * u_xlat0.www + (-u_xlat16_2.xyz);
    u_xlat0.xyz = vec3(_Glitter) * u_xlat0.xyz + u_xlat16_2.xyz;
    SV_Target0.xyz = u_xlat0.xyz;
    return;
}

#endif
