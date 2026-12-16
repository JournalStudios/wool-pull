// Frozen spool: the ice picture on a quad facing the camera, a glint that sweeps over it, cracks that grow with _Crack and a
// white _Flash as the ice breaks (both set per spool by SpoolBlockers). Transparent, unlit, one pass, three texture reads.
Shader "ThreadPuzzle/Ice Spool"
{
    Properties
    {
        _BaseMap ("Ice Picture", 2D) = "white" {}
        _CrackTex ("Cracks (R line, G order)", 2D) = "black" {}
        _CrackColor ("Crack Colour", Color) = (0.03, 0.16, 0.46, 1)
        _GlintPeriod ("Seconds Between Glints", Float) = 3.5
        _GlintStrength ("Glint Strength", Range(0, 1)) = 0.45
        _Crack ("Crack Amount", Range(0, 1)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "IceSpool"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_CrackTex); SAMPLER(sampler_CrackTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _CrackColor;
                float _GlintPeriod;
                half _GlintStrength;
                half _Crack;
                half _Flash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uvGlint : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float phase = frac((_Time.y / _GlintPeriod) + (UNITY_MATRIX_M._m03 * 0.37)) * _GlintPeriod;
                output.uvGlint = float3(input.uv, (input.uv.x + (input.uv.y * -0.45)) - lerp(-0.6, 1.2, saturate(phase / 0.8)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uvGlint.xy;
                half4 ice = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half glint = saturate(1.0h - (abs(input.uvGlint.z) * 11.0h));
                half3 color = ice.rgb + (glint * _GlintStrength);
                // Dark cracks with a white lip next to them.
                float2 crackUv = ((uv - 0.5) * 1.12) + 0.5;
                half2 lip = SAMPLE_TEXTURE2D(_CrackTex, sampler_CrackTex, crackUv + float2(0.009, 0.011)).rg;
                half2 crack = SAMPLE_TEXTURE2D(_CrackTex, sampler_CrackTex, crackUv).rg;
                half open = step(0.001h, _Crack);
                color = lerp(color, half3(1, 1, 1), lip.r * step(lip.g, _Crack) * open);
                color = lerp(color, _CrackColor.rgb, crack.r * step(crack.g, _Crack) * open);
                return half4(lerp(color, half3(1, 1, 1), _Flash), ice.a);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
