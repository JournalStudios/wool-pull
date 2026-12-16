Shader "SandTruck/Pastel Truck"
{
    Properties
    {
        [Header(Pastel Gradient)]
        [HDR] _TopColor ("Top Color", Color) = (1.0, 0.50, 0.70, 1)
        [HDR] _MiddleColor ("Middle Color", Color) = (0.96, 0.25, 0.53, 1)
        [HDR] _BottomColor ("Bottom Color", Color) = (0.66, 0.10, 0.30, 1)
        _GradientMin ("Gradient Bottom", Float) = -0.08
        _GradientMax ("Gradient Top", Float) = 0.08
        _GradientPower ("Gradient Softness", Range(0.25, 3)) = 1

        [Header(Dark Areas)]
        [HDR] _DarkTint ("Dark Tint", Color) = (0.52, 0.08, 0.25, 1)
        _DarkStrength ("Dark Tint Strength", Range(0, 1)) = 0.55

        [Header(Fake Light)]
        _FakeLightDirection ("Fake Light Direction", Vector) = (-0.1, 1, 0.47, 0)
        [HDR] _FakeLightColor ("Fake Light Color", Color) = (1, 0.72, 0.84, 1)
        _FakeLightIntensity ("Fake Light Intensity", Range(0, 2)) = 0.55
        _RealLightInfluence ("Real Light Influence", Range(0, 1)) = 0.18

        [Header(Fake Shadow)]
        [HDR] _FakeShadowColor ("Fake Shadow Color", Color) = (0.48, 0.04, 0.20, 1)
        _FakeShadowCutoff ("Fake Shadow Cutoff", Range(0, 1)) = 0.52
        _FakeShadowIntensity ("Fake Shadow Intensity", Range(0, 1)) = 0.62
        _FakeShadowSharpness ("Fake Shadow Sharpness", Range(0.5, 16)) = 5

        [Header(Scene Light Blend)]
        _LightWrap ("Light Wrap", Range(0, 1)) = 0.35
        _Ambient ("Ambient", Range(0, 1)) = 0.76
        _Saturation ("Saturation", Range(0, 1.5)) = 0.88

        [Header(Soft Highlight)]
        [HDR] _HighlightColor ("Highlight Color", Color) = (1.0, 0.82, 0.90, 1)
        _HighlightStrength ("Highlight Strength", Range(0, 1)) = 0.24
        _HighlightSize ("Highlight Size", Range(4, 64)) = 18
        _EdgeDarkening ("Edge Darkening", Range(0, 0.5)) = 0.12

        [Header(Optional Baked AO)]
        [Toggle(_USE_AO_MAP)] _UseAOMap ("Use AO Map", Float) = 0
        [NoScaleOffset] _AOMap ("AO Map", 2D) = "white" {}
        _AOStrength ("AO Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _USE_AO_MAP
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_AOMap);
            SAMPLER(sampler_AOMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MiddleColor;
                half4 _BottomColor;
                half4 _DarkTint;
                half4 _FakeLightColor;
                half4 _FakeShadowColor;
                half4 _HighlightColor;
                float4 _FakeLightDirection;
                float _GradientMin;
                float _GradientMax;
                half _GradientPower;
                half _DarkStrength;
                half _FakeLightIntensity;
                half _RealLightInfluence;
                half _FakeShadowCutoff;
                half _FakeShadowIntensity;
                half _FakeShadowSharpness;
                half _LightWrap;
                half _Ambient;
                half _Saturation;
                half _HighlightStrength;
                half _HighlightSize;
                half _EdgeDarkening;
                half _AOStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half gradient : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normals.normalWS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);

                float range = max(_GradientMax - _GradientMin, 0.0001);
                output.gradient = saturate((input.positionOS.y - _GradientMin) / range);
                return output;
            }

            half3 PastelGradient(half t)
            {
                t = pow(saturate(t), _GradientPower);
                half lower = smoothstep(0.0h, 0.55h, t);
                half upper = smoothstep(0.45h, 1.0h, t);
                half3 color = lerp(_BottomColor.rgb, _MiddleColor.rgb, lower);
                return lerp(color, _TopColor.rgb, upper);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 normalWS = normalize(input.normalWS);
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 baseColor = PastelGradient(input.gradient);

                // The fake light stays stable in world space, giving every rotated truck the same
                // art-directed key light. Real scene lighting can be mixed back in when desired.
                half3 fakeLightDir = SafeNormalize(_FakeLightDirection.xyz);
                half fakeNdl = dot(normalWS, fakeLightDir);
                half fakeLight01 = saturate(fakeNdl * 0.5h + 0.5h);
                half shadowWidth = rcp(max(_FakeShadowSharpness * 12.0h, 1.0h));
                half fakeLitMask = smoothstep(
                    _FakeShadowCutoff - shadowWidth,
                    _FakeShadowCutoff + shadowWidth,
                    fakeLight01);

                half realNdl = dot(normalWS, mainLight.direction);
                half wrappedLight = saturate((realNdl + _LightWrap) / (1.0h + _LightWrap));
                wrappedLight = smoothstep(0.0h, 1.0h, wrappedLight);
                half realLightAmount = saturate(
                    _Ambient + (1.0h - _Ambient) * wrappedLight * mainLight.shadowAttenuation);
                half litMask = lerp(fakeLitMask, realLightAmount, _RealLightInfluence);
                half darkMask = (1.0h - litMask) * _FakeShadowIntensity;

                half3 shadowedColor = lerp(baseColor, baseColor * _FakeShadowColor.rgb, darkMask);
                half3 litColor = lerp(shadowedColor, _DarkTint.rgb, darkMask * _DarkStrength);
                litColor += baseColor * _FakeLightColor.rgb * fakeLitMask * _FakeLightIntensity * 0.22h;
                litColor *= lerp(half3(1, 1, 1), mainLight.color, _RealLightInfluence * 0.35h);

                #if defined(_USE_AO_MAP)
                    half ao = SAMPLE_TEXTURE2D(_AOMap, sampler_AOMap, input.uv).r;
                    litColor *= lerp(1.0h, ao, _AOStrength);
                #endif

                half3 highlightDirection = SafeNormalize(lerp(fakeLightDir, mainLight.direction, _RealLightInfluence));
                half3 halfDir = SafeNormalize(highlightDirection + viewDir);
                half specular = pow(saturate(dot(normalWS, halfDir)), _HighlightSize);
                half highlightShadow = lerp(1.0h, mainLight.shadowAttenuation, _RealLightInfluence);
                specular *= _HighlightStrength * litMask * highlightShadow;
                litColor += _HighlightColor.rgb * specular;

                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDir)), 2.0h);
                litColor *= 1.0h - fresnel * _EdgeDarkening;

                half luminance = dot(litColor, half3(0.2126h, 0.7152h, 0.0722h));
                litColor = lerp(luminance.xxx, litColor, _Saturation);
                litColor = MixFog(litColor, input.fogFactor);
                return half4(litColor, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            float4 GetShadowPositionHClip(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = GetShadowPositionHClip(input);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
