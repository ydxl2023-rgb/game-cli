Shader "Miniwow/NavigationLine"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Step ("Step", Float) = 1
        _Length ("Length", Float) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Step;
            float _Length;

            struct VertexInput
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct VertexOutput
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            VertexOutput Vert(VertexInput input)
            {
                VertexOutput output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            fixed4 Frag(VertexOutput input) : SV_Target
            {
                // Direct translation of the recovered WebGL fragment program.
                fixed4 color = _Color;
                color.a *= step(fmod(input.uv.x * 10.0, _Step), _Length);
                color.a *= input.uv.x > 0.5;
                return color;
            }
            ENDCG
        }
    }
}
