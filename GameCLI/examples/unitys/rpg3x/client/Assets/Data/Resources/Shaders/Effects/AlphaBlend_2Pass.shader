Shader "HC/AlphaBlend_2Pass" {
    Properties {
        [HDR]_Color ("Color", Color) = (1,1,1,1)
        _Angle ("Angle", Range(0, 360)) = 0
        _MainTex ("MainTex", 2D) = "white" {}
        _Tex_U_Speed ("Tex_U_Speed", Float ) = 0
        _Tex_V_Speed ("Tex_V_Speed", Float ) = 0
        [MaterialToggle] _OpacitySelf ("Opacity Self?", Float ) = 0
        _OpacityTex ("OpacityTex", 2D) = "white" {}
        _DissolveTexR ("DissolveTex(R)", 2D) = "white" {}
        [MaterialToggle] _Dissolve ("Dissolve(X)?", Float ) = 0
        [MaterialToggle] _UVOn ("UV On(ZW)?", Float ) = 0
        [MaterialToggle] _Depth ("Depth?", Float ) = 0
        _DepthPower ("DepthPower", Range(0, 5)) = 3
    }
    SubShader {
        Tags {
            "IgnoreProjector"="True"
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Pass {
            Name "FORWARD"
            Tags {"LightMode"="SRPDefaultUnlit"}
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Front
            ZWrite Off
            Lighting Off
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #pragma multi_compile_fwdbase
            #pragma target 3.0

            sampler2D _CameraDepthTexture;
            float4 _Color;
            sampler2D _MainTex;float4 _MainTex_ST;
            sampler2D _DissolveTexR;float4 _DissolveTexR_ST;
            float _Tex_U_Speed;
            float _Tex_V_Speed;
            sampler2D _OpacityTex; float4 _OpacityTex_ST;
            fixed _Dissolve;
            fixed _UVOn;
            fixed _OpacitySelf;
            float _DepthPower;
            fixed _Depth;
            float _Angle;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 vertexColor : COLOR;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 vertexColor : COLOR;
                float4 projPos : TEXCOORD2;
            };

            v2f vert (appdata v) {
                v2f o ;
                o.uv0 = v.uv0;
                o.uv1 = v.uv1;
                o.vertexColor = v.vertexColor;
                o.pos = UnityObjectToClipPos( v.vertex );
                o.projPos = ComputeScreenPos (o.pos);
                COMPUTE_EYEDEPTH(o.projPos.z);
                return o;
            }

            float4 frag(v2f i, float facing : VFACE) : COLOR {
                float isFrontFace = ( facing >= 0 ? 1 : 0 );
                float faceSign = ( facing >= 0 ? 1 : -1 );
                float sceneZ = max(0,LinearEyeDepth (UNITY_SAMPLE_DEPTH(tex2Dproj(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos)))) - _ProjectionParams.g);
                float partZ = max(0,i.projPos.z - _ProjectionParams.g);

                float angle = ((_Angle*0.005555556)*3.141592654);
                float _cos = cos(angle);
                float _sin = sin(angle);
                float2 pivot = float2(0.5,0.5);
                float2 center = (mul(i.uv0-pivot,float2x2( _cos, -_sin, _sin, _cos))+pivot);
                float2 _UVOn_var = lerp( (float2((_Tex_U_Speed*_Time.y),(_Time.y*_Tex_V_Speed))+center), (center+float2(i.uv1.z,i.uv1.w)), _UVOn );
                float4 _Texture_var = tex2D(_MainTex,TRANSFORM_TEX(_UVOn_var, _MainTex));

                float3 emissive = (_Texture_var.rgb*_Color.rgb*i.vertexColor.rgb*2);
                float3 finalColor = emissive;
                float4 _OpacityTex_var = tex2D(_OpacityTex,TRANSFORM_TEX(i.uv0, _OpacityTex));
                float4 _DissolveTexR_var = tex2D(_DissolveTexR,TRANSFORM_TEX(i.uv0, _DissolveTexR));
                float _Opacity = ((_Texture_var.a*i.vertexColor.a*_OpacityTex_var.r*lerp( 1.0, step(i.uv1.r,_DissolveTexR_var.r), _Dissolve )*1.0)*lerp( 1.0, saturate((sceneZ-partZ)/_DepthPower), _Depth ));
                return fixed4(finalColor,saturate(lerp( _Opacity, (_Texture_var.r*_Opacity), _OpacitySelf )));
            }
            ENDCG
        }

        Pass {
            Name "FORWARD"
            Tags {"LightMode"="SRPDefaultUnlit"}
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            ZWrite Off
            Lighting Off
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #pragma multi_compile_fwdbase
            #pragma target 3.0

            sampler2D _CameraDepthTexture;
            float4 _Color;
            sampler2D _MainTex;float4 _MainTex_ST;
            sampler2D _DissolveTexR;float4 _DissolveTexR_ST;
            float _Tex_U_Speed;
            float _Tex_V_Speed;
            sampler2D _OpacityTex; float4 _OpacityTex_ST;
            fixed _Dissolve;
            fixed _UVOn;
            fixed _OpacitySelf;
            float _DepthPower;
            fixed _Depth;
            float _Angle;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 vertexColor : COLOR;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 vertexColor : COLOR;
                float4 projPos : TEXCOORD2;
            };

            v2f vert (appdata v) {
                v2f o ;
                o.uv0 = v.uv0;
                o.uv1 = v.uv1;
                o.vertexColor = v.vertexColor;
                o.pos = UnityObjectToClipPos( v.vertex );
                o.projPos = ComputeScreenPos (o.pos);
                COMPUTE_EYEDEPTH(o.projPos.z);
                return o;
            }

            float4 frag(v2f i, float facing : VFACE) : COLOR {
                float isFrontFace = ( facing >= 0 ? 1 : 0 );
                float faceSign = ( facing >= 0 ? 1 : -1 );
                float sceneZ = max(0,LinearEyeDepth (UNITY_SAMPLE_DEPTH(tex2Dproj(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos)))) - _ProjectionParams.g);
                float partZ = max(0,i.projPos.z - _ProjectionParams.g);

                float angle = ((_Angle*0.005555556)*3.141592654);
                float _cos = cos(angle);
                float _sin = sin(angle);
                float2 pivot = float2(0.5,0.5);
                float2 center = (mul(i.uv0-pivot,float2x2( _cos, -_sin, _sin, _cos))+pivot);
                float2 _UVOn_var = lerp( (float2((_Tex_U_Speed*_Time.y),(_Time.y*_Tex_V_Speed))+center), (center+float2(i.uv1.z,i.uv1.w)), _UVOn );
                float4 _Texture_var = tex2D(_MainTex,TRANSFORM_TEX(_UVOn_var, _MainTex));

                float3 emissive = (_Texture_var.rgb*_Color.rgb*i.vertexColor.rgb*2);
                float3 finalColor = emissive;
                float4 _OpacityTex_var = tex2D(_OpacityTex,TRANSFORM_TEX(i.uv0, _OpacityTex));
                float4 _DissolveTexR_var = tex2D(_DissolveTexR,TRANSFORM_TEX(i.uv0, _DissolveTexR));
                float _Opacity = ((_Texture_var.a*i.vertexColor.a*_OpacityTex_var.r*lerp( 1.0, step(i.uv1.r,_DissolveTexR_var.r), _Dissolve )*1.0)*lerp( 1.0, saturate((sceneZ-partZ)/_DepthPower), _Depth ));
                return fixed4(finalColor,saturate(lerp( _Opacity, (_Texture_var.r*_Opacity), _OpacitySelf )));
            }
            ENDCG
        }
    }
    FallBack "Transparent/VertexLit"
}
