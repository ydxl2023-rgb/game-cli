Shader "Miniwow/HitStar"
{
    Properties { _TintColor ("Reference impact glow", Color) = (1,.8,.3,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct vertex { float4 position : POSITION; float4 color : COLOR; };
            struct fragment { float4 position : SV_POSITION; float alpha : TEXCOORD0; };
            float4 _TintColor;
            fragment vert(vertex v)
            {
                fragment o;
                o.position = UnityObjectToClipPos(v.position);
                o.alpha = v.color.a;
                return o;
            }
            float4 frag(fragment i) : SV_Target
            {
                return float4(_TintColor.rgb * 3, i.alpha * _TintColor.a);
            }
            ENDCG
        }
    }
}
