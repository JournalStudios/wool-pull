// Game background (one quad far behind the level): Sand Truck's ground texture, tinted, with a slightly different
// FLOOR under the spool tray (developer, 2026-12-18: "spools should feel like they sit on a slightly different floor -
// related, not totally different - with a gradient"). Screen-space split (0 = top of the screen, 1 = bottom), so the
// floor always starts at the same place on any phone. Unlit, one texture fetch, no extra draw call.
Shader "ThreadPuzzle/Background Floor"
{
    Properties
    {
        _BaseMap("Ground texture", 2D) = "white" {}
        _BaseColor("Top tint (behind the figure)", Color) = (0.67, 0.70, 0.77, 1)
        _TopLight("Top: brighter towards the screen's top (0 = flat)", Range(0, 0.5)) = 0
        _FloorColor("Floor tint (under the tray)", Color) = (0.58, 0.62, 0.71, 1)
        _FloorStart("Floor starts at (screen height from the top, 0-1)", Range(0, 1)) = 0.7
        _FloorBlend("Gradient band height (screen, 0-1)", Range(0.001, 0.4)) = 0.08
        _EdgeShadow("Contact shade right at the floor's edge (0 = none)", Range(0, 0.3)) = 0.045
        _EdgeWidth("Height of that shade (screen, 0-1)", Range(0.001, 0.2)) = 0.02
        _Lip("Lit lip just above the edge (0 = none; the artist dropped it)", Range(0, 0.1)) = 0
        _FloorLift("Floor brightest a little below the edge (0 = none)", Range(0, 0.15)) = 0.018
        _FloorFalloff("Floor gets darker towards the bottom (0 = flat)", Range(0, 0.3)) = 0.04
        _FloorScaleEdge("Floor texture scale at its edge", Range(0.5, 2)) = 1.15
        _FloorScale("Floor texture scale at the bottom (> 1 = bigger grain, closer)", Range(0.5, 2)) = 1.25
        _Vignette("Darker bottom corners (0 = none, design cap 0.03)", Range(0, 0.3)) = 0.03
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _FloorColor;
                half _TopLight;
                half _FloorStart;
                half _FloorBlend;
                half _EdgeShadow;
                half _EdgeWidth;
                half _Lip;
                half _FloorLift;
                half _FloorFalloff;
                half _FloorScaleEdge;
                half _FloorScale;
                half _Vignette;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.screen = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 s = i.screen.xy / i.screen.w;        // 0..1, y up
                float down = 1.0 - s.y;                     // 0 at the top of the screen, 1 at the bottom
                float edge = _FloorStart + _FloorBlend * 0.5; // where the floor is fully there
                half floorMix = smoothstep(_FloorStart - _FloorBlend * 0.5, edge, down);
                half below = saturate((down - _FloorStart) / max(1.0 - _FloorStart, 0.001)); // 0 at the edge .. 1 at the bottom

                // the floor samples the same ground a little bigger, more so towards the bottom (a touch of perspective)
                float2 floorUv = (i.uv - 0.5) / lerp(_FloorScaleEdge, _FloorScale, below) + 0.5;
                half3 top = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 flo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, floorUv).rgb;

                half3 topCol = top * _BaseColor.rgb * (1.0 + _TopLight * saturate(1.0 - down / max(_FloorStart, 0.001)));
                // contact shade at the edge, then the floor's brightest part ~5 % below it, then darker towards the bottom:
                // reads as a surface going back, not as a step
                half dist = down - edge;
                half lift = _FloorLift * exp(-((dist - 0.05) * (dist - 0.05)) / 0.0025);
                half3 floCol = flo * _FloorColor.rgb * (1.0 + lift - _FloorFalloff * below);
                half3 col = lerp(topCol, floCol, floorMix);

                half lip = saturate(1.0 - abs(down - (_FloorStart - _FloorBlend * 0.5)) / max(_FloorBlend * 0.5, 0.001));
                col *= 1.0 + _Lip * lip * step(down, _FloorStart);
                half shade = saturate(1.0 - (down - edge) / _EdgeWidth) * step(edge, down);
                col *= 1.0 - _EdgeShadow * shade * shade;

                float2 c = float2((s.x - 0.5) * 2.0, saturate(down - 0.55) / 0.45);
                col *= 1.0 - _Vignette * saturate(c.x * c.x) * c.y;

                // ~1/255 dither so the soft gradients never band on 8-bit screens
                half n = frac(sin(dot(i.positionCS.xy, float2(12.9898, 78.233))) * 43758.5453);
                col += (n - 0.5) / 255.0;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
