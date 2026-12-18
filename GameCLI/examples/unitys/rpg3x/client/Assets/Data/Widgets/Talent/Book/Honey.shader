Shader "Rpg3x/UI/HoneyBook"
{
    Properties
    {
        [PerRendererData] _MainTex ("Paper", 2D) = "white" {}
        _Leather ("Leather", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _Leather;

            Output vert(Vertex input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            fixed4 frag(Output input) : SV_Target
            {
                fixed4 page = tex2D(_MainTex, input.uv);
                fixed3 hide = tex2D(_Leather, input.uv * float2(.8,1.35)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                page.rgb = LinearToGammaSpace(page.rgb);
                hide = LinearToGammaSpace(hide);
                #endif
                half mask = smoothstep(.14,.36,page.r) * (1 - smoothstep(.59,.82,page.g));
                hide = lerp(dot(hide,half3(.3,.59,.11)).xxx,hide,.57) * .92;
                page.rgb = lerp(page.rgb, hide * (page.r + .38), mask * .84);
                #ifndef UNITY_COLORSPACE_GAMMA
                page.rgb = GammaToLinearSpace(page.rgb);
                #endif
                return page * input.color;
            }
            ENDCG
        }
    }
}
