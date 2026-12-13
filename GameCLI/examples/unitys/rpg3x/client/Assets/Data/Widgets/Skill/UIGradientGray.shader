// Upgrade NOTE: replaced 'mul(UNITY_MATRIX_MVP,*)' with 'UnityObjectToClipPos(*)'

Shader "UI/UIGradientGray"
{
  Properties
	{
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Range("GrayIntensity",Float) = 0
		_MaskTex_1("Mask Texture",2D) = "black" {}
		_MaskColor("MaskColor",color) = (1,1,1,1)
		_Color ("GrayTint", Color) = (1,1,1,1)

		_MaskTex("Hero Mask Texture",2D) = "white" {}
		_GrayIntensity("GrayIntensity",Range(0,1)) = 0
		_flashMask("Flash Tex",2D) = ""{}
		_Intensity("Flash Power",Range(0,2)) = 1
		_FlashColor("Flash Color",color) = (1,1,1,1)
		_MaskSpeedX("MaskSpeedX",float) = 0
        _MaskSpeedY("MaskSpeedY",float) = 0

		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_ColorMask ("Color Mask", Float) = 15
	}

	SubShader
	{
		Tags
		{ 
			"Queue"="Transparent" 
			"IgnoreProjector"="True" 
			"RenderType"="Transparent" 
			"PreviewType"="Plane"
			"CanUseSpriteAtlas"="True"
		}
		
		Stencil
		{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp] 
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}

		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		Blend SrcAlpha OneMinusSrcAlpha
		ColorMask [_ColorMask]

		Pass
		{
		CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			#include "UnityCG.cginc"
			#include "UnityUI.cginc"
			
			struct appdata_t
			{
				float4 vertex   : POSITION;
				float4 color    : COLOR;
				float2 texcoord : TEXCOORD0;
			};

			struct v2f
			{
				float4 vertex   : SV_POSITION;
				fixed4 color    : COLOR;
				half2 texcoord  : TEXCOORD0;
				float4 worldPosition : TEXCOORD1;
				half2 flashUV :TEXCOORD2;
			};
			
			fixed4 _Color;
			fixed4 _TextureSampleAdd;
			float4 _ClipRect;

			float _MaskSpeedX;
			float _MaskSpeedY;
			float _Intensity;
			fixed4 _FlashColor;
			float _GrayIntensity;

			v2f vert(appdata_t IN)
			{
				v2f OUT;
				OUT.worldPosition = IN.vertex;
				OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
				OUT.texcoord = IN.texcoord;
				OUT.flashUV = IN.texcoord;
				OUT.flashUV.x += frac(_Time.y * _MaskSpeedX);
                OUT.flashUV.y += frac(_Time.y * _MaskSpeedY);
                OUT.flashUV.y = 1-sign(_MaskSpeedY)* OUT.flashUV.y;
				OUT.color = IN.color * _Color;
				return OUT;
			}

			sampler2D _MainTex;
			float _Range;
			sampler2D _MaskTex_1;
			//float4 _MaskTex_ST;
			fixed4 _MaskColor;

			sampler2D _MaskTex; 
			sampler2D _flashMask;

			fixed4 frag(v2f IN) : SV_Target
			{
				half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd);
				half grayColor = Luminance(tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;
				half4 grayCol = half4(grayColor,grayColor,grayColor,grayColor);
				color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
				int flag = 0;
				flag = step(IN.texcoord.y,_Range);
				color.rgb = (1-flag)*grayCol.rgb * IN.color.rgb + flag*color.rgb;
			//	half2 MaskUV = half2(IN.texcoord*_MaskTex_ST.xy + _MaskTex_ST.zw);
			//	MaskUV.y 
				fixed4 maskCol = tex2D(_MaskTex_1,half2(IN.texcoord.x,IN.texcoord.y-_Range+1));
				color.rgb += (maskCol.rgb*_MaskColor.rgb); 

				fixed gray = Luminance(color);
				fixed3 grayCol_1 = fixed3(gray,gray,gray); 
				color.rgb = lerp(color.rgb,grayCol_1,_GrayIntensity);
				half2 maskUV = half2(IN.texcoord.x,IN.texcoord.y);
				half4 colMask = tex2D(_MaskTex,maskUV);
				half4 flashCol = tex2D(_flashMask,IN.flashUV)*_FlashColor;
				flashCol.rgb *= _Intensity; 
				color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);

				color.a *= colMask.a; 
				flashCol.rgb *=flashCol.a;
				flashCol.rgb *= colMask.a;
				flashCol.a *= colMask.a;
				color.rgb = color.rgb*(1-flashCol.a*abs(sign(_MaskSpeedY)));
				color.rgb += (flashCol.rgb*abs(sign(_MaskSpeedY)));
				color.a += (flashCol.a*abs(sign(_MaskSpeedY)));

				return color;
			}
		ENDCG
		}
	}
}
