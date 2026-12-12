#ifdef VERTEX
#version 100

uniform 	vec4 hlslcc_mtx4x4unity_ObjectToWorld[4];
uniform 	vec4 hlslcc_mtx4x4unity_MatrixVP[4];
uniform 	vec4 _MainTex_ST;
uniform 	vec4 _Tex2_ST;
uniform 	vec4 _ClipBox;
uniform 	vec4 _DissolveSrc_ST;
attribute highp vec4 in_POSITION0;
attribute mediump vec4 in_TEXCOORD0;
attribute mediump vec4 in_COLOR0;
varying mediump vec2 vs_TEXCOORD0;
varying mediump vec2 vs_TEXCOORD2;
varying mediump vec4 vs_TEXCOORD1;
varying mediump vec4 vs_TEXCOORD3;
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
    u_xlat0.xy = in_TEXCOORD0.xy * _DissolveSrc_ST.xy + _DissolveSrc_ST.zw;
    vs_TEXCOORD3.xy = u_xlat0.xy;
    vs_TEXCOORD3.zw = vec2(0.0, 0.0);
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
uniform 	mediump vec4 _DissColor;
uniform 	mediump vec4 _ColorAnimate;
uniform 	mediump vec4 _AddColor2;
uniform 	mediump vec4 _AddColor;
uniform 	float _MaskPower;
uniform 	mediump float _Amount;
uniform 	mediump float _StartAmount;
uniform 	mediump float _DissolveScale;
uniform 	int _IsDisAlphaChannel;
uniform 	int _IsSoftDissolve;
uniform 	int _IsGenerateAlpha;
uniform lowp sampler2D _MainTex;
uniform lowp sampler2D _Tex2;
uniform lowp sampler2D _DissolveSrc;
varying mediump vec2 vs_TEXCOORD0;
varying mediump vec2 vs_TEXCOORD2;
varying mediump vec4 vs_TEXCOORD1;
varying mediump vec4 vs_TEXCOORD3;
varying highp vec2 vs_TEXCOORD9;
#define SV_Target0 gl_FragData[0]
vec4 u_xlat0;
bool u_xlatb0;
mediump vec3 u_xlat16_1;
vec4 u_xlat2;
mediump vec3 u_xlat16_3;
float u_xlat4;
bool u_xlatb4;
mediump vec3 u_xlat16_5;
vec2 u_xlat8;
bool u_xlatb8;
float u_xlat12;
void main()
{
    u_xlat0.x = _StartAmount + _StartAmount;
    u_xlat0.x = float(1.0) / u_xlat0.x;
    u_xlat4 = float(_IsDisAlphaChannel);
    u_xlat8.xy = texture2D(_DissolveSrc, vs_TEXCOORD3.xy).xw;
    u_xlat12 = (-u_xlat8.x) + u_xlat8.y;
    u_xlat4 = u_xlat4 * u_xlat12 + u_xlat8.x;
    u_xlat16_1.x = (-vs_TEXCOORD1.w) + _Amount;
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
    u_xlat16_5.xy = vs_TEXCOORD0.xy;
    u_xlat16_5.xy = clamp(u_xlat16_5.xy, 0.0, 1.0);
    u_xlat2 = texture2D(_MainTex, u_xlat16_5.xy);
    u_xlat2 = u_xlat2 * _AddColor;
    u_xlat16_5.x = u_xlat2.x * vs_TEXCOORD1.x + (-u_xlat2.w);
    u_xlat16_1.x = u_xlat16_1.x * u_xlat16_5.x + u_xlat2.w;
    u_xlat16_5.xyz = u_xlat2.xyz * vs_TEXCOORD1.xyz;
    u_xlat8.x = texture2D(_Tex2, vs_TEXCOORD2.xy).x;
    u_xlat8.x = u_xlat8.x * _AddColor2.x;
    u_xlat16_1.x = u_xlat8.x * u_xlat16_1.x;
    u_xlatb8 = u_xlat4>=0.0;
    u_xlat0.z = u_xlatb8 ? 1.0 : float(0.0);
    u_xlat0.xz = u_xlat0.xz * u_xlat16_1.xx;
    u_xlat16_1.x = (_IsSoftDissolve != 0) ? u_xlat0.x : u_xlat0.z;
    u_xlat0.x = max(abs(vs_TEXCOORD9.y), abs(vs_TEXCOORD9.x));
    u_xlatb0 = 1.0>=u_xlat0.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    SV_Target0.w = u_xlat0.x * u_xlat16_1.x;
    SV_Target0.w = clamp(SV_Target0.w, 0.0, 1.0);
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
    u_xlat0.xyz = u_xlat16_5.xyz * vec3(u_xlat4) + u_xlat0.xzw;
    u_xlat16_1.xyz = (int(_IsSoftDissolve) != 0) ? u_xlat16_5.xyz : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat16_1.xyz * vec3(vec3(_MaskPower, _MaskPower, _MaskPower));
    SV_Target0.xyz = u_xlat0.xyz;
    return;
}

#endif
