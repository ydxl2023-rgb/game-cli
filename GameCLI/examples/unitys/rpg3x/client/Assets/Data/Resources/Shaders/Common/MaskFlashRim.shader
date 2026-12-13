// Upgrade NOTE: replaced 'mul(UNITY_MATRIX_MVP,*)' with 'UnityObjectToClipPos(*)'

Shader "Compass/MaskFlashRim"
{
	Properties
	{
		//_MainTex ("Texture", 2D) = "white" {}

		_RimColor ("Rim Color", Color) = (0.5,0.5,0.5,0.5)
		_InnerColor ("Inner Color", Color) = (0.5,0.5,0.5,0.5)
		_InnerColorPower ("Inner Color Power", Range(0.0,1.0)) = 0.5
		_RimPower ("Rim Power", Range(0.0,5.0)) = 2.5
		_AlphaPower ("Alpha Rim Power", Range(0.0,8.0)) = 4.0
		_AllPower ("All Power(x,y,range,z,frenquency)", vector) = (0,1,0,0)
		_Offset("Offset",Range(0,0.3)) = 0


		_MainTexSprite ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _FlowlightTex ("Add Move Texture", 2D) = "white" {}
        _MaskTex("Mask Map",2D)  = "white" {}
        _FlowlightColor ("Flowlight Color", Color) = (0, 0, 0, 1)
        _MaskColor ("Mask Color", Color) = (1, 1, 1, 1)
        _Power ("Power", float) = 1
        _SpeedX ("SpeedX", float) = 1
        _SpeedY ("SpeedY", float) = 0
        _MaskSpeedX("MaskSpeedX",float) = 0
        _MaskSpeedY("MaskSpeedY",float) = 0
        _BackSpeedX ("BackSpeedX",float) = 0
        _BackSpeedY ("BackSpeedY",float) = 0

        [Enum(UnityEngine.Rendering.BlendMode)] _BlendModeSrc ("Source Blend Mode", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _BlendModeDst ("Destination Blend Mode", Float) = 1
     
		[HideInInspector] _Mask("mask",float) = 0
		[HideInInspector] _MaskVector("maskVector",float) = 0
		[HideInInspector] _StartTime("startTime",float) = 0
		[HideInInspector] _Speed("speed",float) = 1
	}
	SubShader
	{
		Tags { "Queue"="Transparent+100" 
		       "IgnoreProjector"="True"  
			   "RenderType"="Transparent" }
		LOD 100
		Blend [_BlendModeSrc] [_BlendModeDst]
		//Blend One oneminussrcalpha
		Cull Back

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			// make fog work			
			#include "UnityCG.cginc"

			struct VertexInput 
			{
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 texcoord : TEXCOORD0;
                fixed4 color : COLOR;
            };

			struct VertexOutput 
			{
                float4 pos : SV_POSITION;
				float4 posWorld : TEXCOORD1;
                float3 normalDir : TEXCOORD2;
                //float4 pointLit : TEXCOORD3;

                half2 texflowlight : TEXCOORD4;
                half2 masktex : TEXCOORD5;
                half2 backtex : TEXCOORD6;
                fixed4 color : COLOR;
            };

			float4 _RimColor;
			float _RimPower;
			float _AlphaPower;
			float _AlphaMin;
			float _InnerColorPower;
			float4 _AllPower;
			float4 _InnerColor;

			float _Mask;
            float _MaskVector;
            float _StartTime;
			float _Speed;
			float _Offset;

			fixed4 _Color;
            fixed4 _FlowlightColor;
            float _Power;
            sampler2D _FlowlightTex;
            sampler2D _MaskTex;
            fixed4 _MaskTex_ST;
            fixed4 _FlowlightTex_ST;
            fixed _SpeedX;
            fixed _SpeedY;
            fixed _MaskSpeedX;
            fixed _MaskSpeedY;
            fixed _BackSpeedX;
            fixed _BackSpeedY;
  			fixed4 _MaskColor;
            sampler2D _MainTexSprite;
            fixed4 _MainTexSprite_ST;

			VertexOutput vert (VertexInput v) 
			{
                VertexOutput o = (VertexOutput)0;
                o.normalDir = UnityObjectToWorldNormal(v.normal);
                o.posWorld = mul(unity_ObjectToWorld, v.vertex);
                float3 ps_pos = v.vertex + v.normal * _Offset;
                o.pos = UnityObjectToClipPos(float4(ps_pos,1));        
                //o.pointLit = fixed4(ACTPointLight(v.vertex, normalize(o.normalDir)) + _ACTEnvAdjustScale, 1.0);             

                o.backtex = v.texcoord;
                o.backtex.x += frac(_Time.y * _BackSpeedX);
                o.backtex.y += frac(_Time.y * _BackSpeedY);
                o.texflowlight = TRANSFORM_TEX(v.texcoord, _FlowlightTex);
                o.texflowlight.x += frac(_Time.y * _SpeedX);
                o.texflowlight.y += frac(_Time.y * _SpeedY);
                o.masktex = TRANSFORM_TEX(v.texcoord, _MaskTex);
                o.masktex.x += frac(_Time.y * _MaskSpeedX);
                o.masktex.y += frac(_Time.y * _MaskSpeedY);
                o.color = v.color ;

                return o;
            }

			float4 frag(VertexOutput i) : COLOR 
			{
				float frenqPower = (_AllPower.y - _AllPower.x)/2 * (sin(_Time.y * _AllPower.z) + 1) + _AllPower.x ;

				float3 viewDirection = normalize(_WorldSpaceCameraPos.xyz - i.posWorld.xyz);
				half rim = 1.0 - saturate(dot (normalize(viewDirection), i.normalDir));
				float3 RimColors = _RimColor.rgb * pow (rim, _RimPower)*frenqPower;
				float3 InnerColors = _InnerColor.rgb*2*_InnerColorPower;
				float3 final_color = RimColors + saturate(dot (normalize(viewDirection), i.normalDir))*InnerColors;
				float oneStep = abs(_MaskVector * (_Time.y - _StartTime));
				oneStep = oneStep * _Speed;				
				float wPos = i.posWorld.y;
				wPos = wPos * _MaskVector;
				float tempMask = _Mask * (-_MaskVector);
				oneStep = oneStep * (-_MaskVector);
				clip(wPos + tempMask + oneStep);
				float4 col = float4(final_color.rgb,(pow (rim, _AlphaPower)) * frenqPower);
				//col.rgb = col.rgb * i.pointLit.rgb + _ACTEnvAdjustOffset.rgb;

				fixed4 c = tex2D(_MainTexSprite, i.backtex);
 				fixed4 maskColor = tex2D(_MaskTex, i.masktex) * c *_MaskColor;
 				maskColor.rgb *=maskColor.a;
                fixed4 flashColor = tex2D(_FlowlightTex, i.texflowlight) * _Power * maskColor;
 				flashColor.rgb *= flashColor.a;
 				flashColor.a = Luminance(flashColor.rgb);
				return flashColor + col;//flashColor + col;
			}
			ENDCG
		}
	}
}
