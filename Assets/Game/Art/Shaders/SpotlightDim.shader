// From Sand Truck. Full-screen UI dim with soft rounded "spotlight" holes and a breathing glow ring around each hole.
// Hole data is in root-canvas units and is set by SpotlightDim.cs. Mobile: one pass, no texture sampled, loop ends at _HoleCount.
Shader "ThreadPuzzle/UI/Spotlight Dim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GlowColor ("Glow Color", Color) = (1,0.93,0.62,0.85)
        _GlowWidth ("Glow Width (canvas px)", Float) = 13
        _Softness ("Edge Softness (canvas px)", Float) = 7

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

            #define MAX_HOLES 4

            fixed4 _Color;
            fixed4 _GlowColor;
            float _GlowWidth;
            float _Softness;
            float _Fade;
            float _Pulse;
            float _HoleCount;
            float4 _HoleRect[MAX_HOLES];   // xy = centre, zw = half size (canvas units)
            float4 _HoleShape[MAX_HOLES];  // x = corner radius, y = open 0..1

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 local : TEXCOORD0;
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                o.local = v.vertex.xy;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                return o;
            }

            float RoundRect(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float d = 100000.0;
                int count = (int)_HoleCount;
                for (int h = 0; h < MAX_HOLES; h++)
                {
                    if (h >= count) break;
                    float4 rc = _HoleRect[h];
                    float4 sh = _HoleShape[h];
                    float2 halfSize = max(rc.zw * sh.y, 0.001);
                    float radius = min(sh.x * sh.y, min(halfSize.x, halfSize.y));
                    float dh = sh.y > 0.001 ? RoundRect(i.local - rc.xy, halfSize, radius) : 100000.0;
                    d = min(d, dh);
                }

                float dimA = i.color.a * smoothstep(0.0, _Softness, d);
                float ring = saturate(1.0 - abs(d - _Softness * 0.5) / _GlowWidth);
                float glowA = _GlowColor.a * ring * ring * _Pulse;
                float a = dimA * (1.0 - glowA) + glowA;
                float3 rgb = (i.color.rgb * dimA * (1.0 - glowA) + _GlowColor.rgb * glowA) / max(a, 0.0001);
                return fixed4(rgb, a * _Fade);
            }
            ENDCG
        }
    }
}
