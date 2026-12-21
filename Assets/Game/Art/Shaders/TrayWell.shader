// Tray well (senior designer pick "C - soft wells", 2026-12-18): a shallow round dip in the tray floor under each
// waiting spool, in the floor's own teal - a darker inside (#3F5E75) and a slightly lighter rim band (#6690A0, manager:
// softer than the first #6D95A6, which read like a drawn ring), anti-aliased edges, no texture, no lighting.
// Drawn on a quad (local XY) AFTER every spool (queue Transparent+10): the spools - the see-through waiting ones too -
// write depth, so the part of the well behind a spool's body is hidden instead of showing through it as a ring.
// The tray rows stand on an upright wall while a well lies tilted like a floor, so a spool sliding between two places
// would cut through the next well: the well is pushed _DepthPush units further from the camera ALONG the view ray
// (same place on screen), so every spool always stays in front of it (the background is far behind).
// _Alpha comes per well from a MaterialPropertyBlock (wells fade in / out as spools come and go).
Shader "ThreadPuzzle/Tray Well"
{
    Properties
    {
        _RimColor ("Rim Color", Color) = (0.4, 0.565, 0.627, 1)
        _InsideColor ("Inside Color", Color) = (0.247, 0.369, 0.459, 1)
        _Inner ("Inner Edge (0-1 of the radius)", Range(0.5, 1)) = 0.8276
        _Soft ("Inner Edge Softness (0-1 of the radius)", Range(0.001, 0.1)) = 0.02
        _OuterSoft ("Outer Fade (0-1 of the radius) - the rim melts into the floor", Range(0.001, 0.3)) = 0.1
        _Alpha ("Alpha", Range(0, 1)) = 1
        _DepthPush ("Depth Push (units away from the camera; spools always stay in front)", Range(0, 5)) = 1.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                half4 _InsideColor;
                half _Inner;
                half _Soft;
                half _OuterSoft;
                half _Alpha;
                float _DepthPush;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 view = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                view *= 1.0 + _DepthPush / max(0.001, -view.z); // further along the same ray: same spot on screen, deeper
                output.positionCS = TransformWViewToHClip(view);
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half r = length(input.uv);
                half aa = max(_Soft, fwidth(r));
                half outer = 1.0 - smoothstep(1.0 - max(_OuterSoft, aa), 1.0, r); // the rim melts into the floor (a lip, not a drawn line)
                half inside = 1.0 - smoothstep(_Inner - aa, _Inner, r);   // the darker floor of the well
                half3 color = lerp(_RimColor.rgb, _InsideColor.rgb, inside);
                return half4(color, outer * _Alpha);
            }
            ENDHLSL
        }
    }
}
