Shader "Miniwow/SideTaskLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _Completed ("Claimable", Float) = 0
        _Sweep ("Sweep", 2D) = "black" {}
        _Glow ("Glow", 2D) = "black" {}
        _Line ("Line", 2D) = "black" {}
        _Spark ("Spark", 2D) = "black" {}
        _Ring ("Ring", 2D) = "black" {}
        _Noise ("Noise", 2D) = "black" {}
        _Beam ("Beam", 2D) = "black" {}
        _LineMask ("Line mask", 2D) = "black" {}
        _SweepMask ("Sweep mask", 2D) = "black" {}
        _NoiseMask ("Noise mask", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One One
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _Sweep, _Glow, _Line, _Spark, _Ring, _Noise, _Beam;
            sampler2D _LineMask, _SweepMask, _NoiseMask;
            float _Completed;

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varying vert(Vertex input)
            {
                Varying output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float inside(float2 uv)
            {
                return max(abs(uv.x - .5), abs(uv.y - .5)) <= .5 ? 1 : 0;
            }

            float pulse(float t, float peak)
            {
                return min(t / peak, (1 - t) / (1 - peak));
            }

            // Local units are those of the recovered particle prefab, before UIUtils scales the graph.
            half4 frag(Varying input) : SV_Target
            {
                float2 p = (input.uv - .5) * float2(440, 110) / 156 + float2(170, -31) / 156;
                float time = _Time.y;
                float t = frac(time);
                float3 rgb = 0;
                if (_Completed > .5)
                {
                    float2 sweep = (p - float2(1.186, -.196)) / float2(2.04, .39) + .5;
                    float2 uv = mul(float2x2(-.207912, -.978148, .978148, -.207912), sweep - .5) + .5;
                    float light = tex2D(_Beam, uv - float2(0, time * .5)).a;
                    rgb += light * tex2D(_SweepMask, sweep).r * inside(sweep) * float3(.279,.623,.713) * .522;
                    float2 strip = (p - float2(1.186, -.202)) / float2(2, .49) + .5;
                    float noise = tex2D(_Noise, strip * float2(.4,1) - float2(time * .8,0)).r;
                    rgb += float3(.255,.629,1) * noise * tex2D(_NoiseMask, strip).r * inside(strip) * pulse(t,.51647);
                    float2 circle = (p - float2(-.001, -.204)) / (.65 * lerp(.88,1,t)) + .5;
                    float4 ring = tex2D(_Ring, circle);
                    rgb += 1.41421 * ring.rgb * ring.a * inside(circle) * pulse(t,.49059);
                }
                else
                {
                    float2 glow = (p - float2(.903,-.205)) / float2(1.97,.43) + .5;
                    float intensity = saturate(min(t / .31882, (1 - t) / .50941));
                    rgb += float3(.283,.507,.608) * .659 * tex2D(_Glow,glow).a * inside(glow) * intensity;
                    float2 sweep = (p - float2(1.119, -.208)) / float2(2.04, .39) + .5;
                    float age = frac(time * .5) * 2;
                    float offset = age < .19944 ? lerp(1,.2152,age/.19944) : lerp(.2152,-.37186,(age-.19944)/.80056);
                    float4 flash = tex2D(_Sweep,saturate(sweep + float2(offset,0)));
                    float fade = saturate(min(age / .05,(1 - age) / .2553));
                    rgb += float3(.42,.683,.902) * flash.r * flash.a * 1.2 * fade *
                        tex2D(_SweepMask,sweep).r * inside(sweep);
                    float upper = step(-.196,p.y);
                    float2 edge = (p - lerp(float2(1.193,-.396),float2(1.197,0),upper)) / float2(2,.2) + .5;
                    float4 edgeSample = tex2D(_Line,edge + float2(.5 + .5 * upper - t,0));
                    rgb += float3(.277,.518,1) * edgeSample.r * edgeSample.a * 1.6 * tex2D(_LineMask,edge).r * inside(edge);
                    // Five emissions per second with a .65 second lifetime and shrinking size.
                    [unroll] for (int i = 0; i < 4; i++)
                    {
                        float seconds = (frac(time * 5) + i) * .2;
                        float seed = frac((floor(time * 5) - i) * .618034);
                        float life = saturate(seconds / .65);
                        float2 center = float2(.468 + seed + seconds * (.5 + .5 * seed), -.365 + .35 * frac(seed * 3));
                        float2 uv = (p - center) / max(.001,.5 * (1 - life)) + .5;
                        rgb += float3(.526,.85,1) * tex2D(_Spark,uv).a * inside(uv) * saturate(life / .15412);
                    }
                }

                return half4(rgb * input.color.a,0);
            }
            ENDCG
        }
    }
}
