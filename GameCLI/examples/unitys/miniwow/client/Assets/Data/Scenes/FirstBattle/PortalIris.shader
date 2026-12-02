Shader "Miniwow/PortalIris"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        focusPos ("Original focus pixels", Vector) = (0,0,0,0)
        progress ("Source transition progress", Float) = 0
        sourcePixelWidth ("Calibrated source render width", Float) = 1080
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; };
            float2 focusPos;
            half progress;
            float sourcePixelWidth;
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float sourceScale = sourcePixelWidth / _ScreenParams.x;
                float2 pixel = i.screen.xy / i.screen.w * _ScreenParams.xy * sourceScale;
                float distanceFromFocus = length(focusPos * sourceScale - pixel);
                float screenHeight = _ScreenParams.y * sourceScale;
                float radius = screenHeight + 200.0
                    + progress * (-screenHeight - 400.0);
                half edge = saturate((distanceFromFocus - radius) * 0.00499999989);
                half alpha = edge * edge * (3.0 - 2.0 * edge);
                return fixed4(0,0,0,alpha);
            }
            ENDCG
        }
    }
}
