Shader "Miniwow/RecoveredEffect"
{
    Properties
    {
        _MainTex ("Source texture", 2D) = "white" {}
        _Tex2 ("Source mask", 2D) = "white" {}
        _AddColor ("Source tint", Color) = (1,1,1,1)
        _Ani ("Tiling and scrolling", Vector) = (1,1,0,0)
        _Ani2 ("Mask tiling and scrolling", Vector) = (1,1,0,0)
        _MainRotate ("Rotation", Vector) = (0,0,0,0)
        _MaskCount ("Mask enabled", Float) = 0
        _MaskPower ("Mask exponent", Float) = 1
        _AllPower ("Intensity", Float) = 1
        _BlendModeSrc ("Source blend", Float) = 5
        _BlendModeDst ("Destination blend", Float) = 1
        _CullMode ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull [_CullMode] ZWrite Off Lighting Off
        Blend [_BlendModeSrc] [_BlendModeDst]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _Tex2;
            float4 _MainTex_ST;
            float4 _Tex2_ST;
            float4 _AddColor;
            float4 _Ani;
            float4 _Ani2;
            float4 _MainRotate;
            float _MaskCount;
            float _MaskPower;
            float _AllPower;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 mask : TEXCOORD1; float4 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                float a = radians(_MainRotate.x * _Time.y);
                float2 p = v.uv - .5;
                p = mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),p) + .5;
                o.uv = (p * _Ani.xy + frac(_Time.y * _Ani.zw)) * _MainTex_ST.xy + _MainTex_ST.zw;
                o.mask = (v.uv * _Ani2.xy + frac(_Time.y * _Ani2.zw)) * _Tex2_ST.xy + _Tex2_ST.zw;
                o.color = v.color * _AddColor;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex,i.uv) * i.color;
                float4 maskSample = tex2D(_Tex2,i.mask);
                float mask = min(maskSample.r,maskSample.a);
                c.a *= lerp(1,pow(max(mask,.0001),_MaskPower),saturate(_MaskCount));
                c.rgb *= _AllPower;
                return c;
            }
            ENDCG
        }
    }
}
