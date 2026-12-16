// Sand Truck's "Pastel Truck" lighting (same gradient, fake light / shadow, highlight and saturation maths), plus what
// this game needs on top: the yarn stitch albedo + normal, vertex colour (threads) and opacity (waiting back spools).
// On top of that a cheap "studio light": rim, ground bounce, gloss and fake occlusion - all maths, no extra lights,
// shadow maps or textures. With those at 0 it matches SandTruck/Pastel Truck without AO.
Shader "ThreadPuzzle/Pastel Yarn"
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

        [Header(Fake Shadow)]
        [HDR] _FakeShadowColor ("Fake Shadow Color", Color) = (0.48, 0.04, 0.20, 1)
        _FakeShadowCutoff ("Fake Shadow Cutoff", Range(0, 1)) = 0.52
        _FakeShadowIntensity ("Fake Shadow Intensity", Range(0, 1)) = 0.62
        _FakeShadowSharpness ("Fake Shadow Sharpness", Range(0.5, 16)) = 5

        [Header(Colour)]
        _Saturation ("Saturation", Range(0, 1.5)) = 0.88

        [Header(Soft Highlight)]
        [HDR] _HighlightColor ("Highlight Color", Color) = (1.0, 0.82, 0.90, 1)
        _HighlightStrength ("Highlight Strength", Range(0, 1)) = 0.24
        _HighlightSize ("Highlight Size", Range(4, 64)) = 18
        _EdgeDarkening ("Edge Darkening", Range(0, 0.5)) = 0.12

        [Header(Yarn Stitch)]
        _BaseMap ("Stitch Albedo (grey, dark = crevices)", 2D) = "white" {}
        [Normal] _BumpMap ("Stitch Normal", 2D) = "bump" {}
        _BumpScale ("Stitch Relief", Range(0, 3)) = 1
        _StitchStrength ("Stitch Darkness (0 = none)", Range(0, 1)) = 1
        _StitchBoost ("Stitch Brightness Make-up", Range(0.5, 3)) = 1

        [Header(Raised Wool)]
        // Cubes only: Stitch Albedo G = height. The knit gets real light and shade from its shape, and shifts with the view.
        [Toggle(_WOOL_RELIEF)] _WoolRelief ("Raised Wool", Float) = 0
        // How strongly the side of a stitch facing the light brightens and the other side darkens.
        _ReliefLight ("Relief Light", Range(0, 2)) = 0.9
        // Parallax depth in cube widths: stitches slide over each other as the figure turns. 0 = off.
        _ReliefDepth ("Relief Depth", Range(0, 0.12)) = 0.045

        [Header(Soft Studio Light)]
        // Light edge on the upper silhouette, like a second lamp behind the object. 0 = off.
        _RimStrength ("Rim Light", Range(0, 1)) = 0
        [HDR] _RimColor ("Rim Colour", Color) = (1, 1, 1, 1)
        // Cool light coming back up from the blue ground onto undersides. 0 = off.
        _BounceStrength ("Ground Bounce", Range(0, 1)) = 0
        [HDR] _BounceColor ("Ground Bounce Colour", Color) = (0.35, 0.45, 0.65, 1)
        // Small sharp shine, makes plastic look glossy. 0 = off (wool).
        _GlossStrength ("Gloss", Range(0, 1)) = 0
        // 1 = dark parts stay rich in their own hue (yellow goes to orange, not olive), 0 = plain darkening.
        _RichShade ("Rich Shade Colour", Range(0, 1)) = 0

        [Header(Fake Occlusion)]
        // Darker seams where two cubes meet (uses the cube's 0-1 face UVs). 0 = off.
        _SeamStrength ("Cube Seams", Range(0, 1)) = 0
        _SeamWidth ("Cube Seam Width", Range(0.01, 0.5)) = 0.14
        // Shade on the spool's waist under the top disc (object space). 0 = off.
        _WaistStrength ("Spool Waist Shade", Range(0, 1)) = 0
        // Flat tops go from bright (left) to soft shade (right), so a disc does not look like a sticker. 0 = off.
        _SideStrength ("Side Shade", Range(0, 1)) = 0
        _SideRadius ("Side Shade Radius (object half width)", Float) = 0.25
        // The figure gets darker from this height (Y) down to this height (X), world units. Strength 0 = off.
        _HeightRange ("Height Shade Range (X dark, Y light)", Vector) = (0, 4, 0, 0)
        _HeightStrength ("Height Shade", Range(0, 1)) = 0

        [Header(Opacity)]
        _Alpha ("Opacity (needs the transparent blend values)", Range(0, 1)) = 1
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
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
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _WOOL_RELIEF

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderVariablesFunctions.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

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
                half _FakeShadowCutoff;
                half _FakeShadowIntensity;
                half _FakeShadowSharpness;
                half _Saturation;
                half _HighlightStrength;
                half _HighlightSize;
                half _EdgeDarkening;
                float4 _BaseMap_ST;
                half _BumpScale;
                half _StitchStrength;
                half _StitchBoost;
                half _Alpha;
                half4 _RimColor;
                half4 _BounceColor;
                float4 _HeightRange;
                half _RimStrength;
                half _BounceStrength;
                half _GlossStrength;
                half _RichShade;
                half _SeamStrength;
                half _SeamWidth;
                half _WaistStrength;
                half _HeightStrength;
                half _SideStrength;
                half _ReliefLight;
                half _ReliefDepth;
                float _SideRadius;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 paint : TEXCOORD4;
                half3 hue : TEXCOORD7;
                half4 tangentWS : TEXCOORD5;
                half3 darkTint : COLOR;
                half3 faceUvOcclusion : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half3 PastelGradient(half t)
            {
                t = pow(saturate(t), _GradientPower);
                half lower = smoothstep(0.0h, 0.55h, t);
                half upper = smoothstep(0.45h, 1.0h, t);
                half3 color = lerp(_BottomColor.rgb, _MiddleColor.rgb, lower);
                return lerp(color, _TopColor.rgb, upper);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normals.normalWS;
                output.tangentWS = half4(normals.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);

                float range = max(_GradientMax - _GradientMin, 0.0001);
                // Paint colour changes slowly over the object: worked out per vertex, the pixels only read it.
                half3 paint = PastelGradient(saturate((input.positionOS.y - _GradientMin) / range)) * input.color.rgb;
                output.paint = paint;
                output.hue = paint / max(max(paint.r, max(paint.g, paint.b)), 0.001h);
                output.darkTint = _DarkTint.rgb * input.color.rgb;

                // Slow-changing occlusion is worked out per vertex, so it costs the pixels nothing.
                half waist = (1.0h - smoothstep(0.1h, 0.24h, length(input.positionOS.xz))) * step(input.positionOS.y, 0.19);
                half height = saturate((positions.positionWS.y - _HeightRange.x) / max(_HeightRange.y - _HeightRange.x, 0.001));
                half occlusion = (1.0h - (waist * _WaistStrength)) * (1.0h - ((1.0h - height) * _HeightStrength));
                half side = clamp((positions.positionWS.x - UNITY_MATRIX_M._m03) / _SideRadius, -1.0, 1.0);
                occlusion *= 1.0h - (side * _SideStrength);
                output.faceUvOcclusion = half3(input.uv, occlusion);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float2 uv = input.uv;
                #if defined(_WOOL_RELIEF)
                    half height = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).g;
                    half2 viewTS = half2(dot(viewDir, input.tangentWS.xyz), dot(viewDir, bitangent));
                    uv += viewTS * ((height - 0.75h) * _ReliefDepth);
                #endif
                half stitch = lerp(1.0h, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).r, _StitchStrength) * _StitchBoost;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                half3 normalWS = normalize(TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS)));

                half3 baseColor = input.paint;

                // The key light stays fixed in world space (the scene's Directional Light is not used).
                // SandTruckLook saves the direction already normalised.
                half3 fakeLightDir = _FakeLightDirection.xyz;
                half fakeNdl = dot(normalWS, fakeLightDir);
                half fakeLight01 = saturate(fakeNdl * 0.5h + 0.5h);
                half shadowWidth = rcp(max(_FakeShadowSharpness * 12.0h, 1.0h));
                half fakeLitMask = smoothstep(
                    _FakeShadowCutoff - shadowWidth,
                    _FakeShadowCutoff + shadowWidth,
                    fakeLight01);

                half litMask = fakeLitMask;
                half darkMask = (1.0h - litMask) * _FakeShadowIntensity;

                half3 shadowedColor = lerp(baseColor, baseColor * _FakeShadowColor.rgb, darkMask);
                half3 litColor = lerp(shadowedColor, input.darkTint, darkMask * _DarkStrength);
                litColor += baseColor * _FakeLightColor.rgb * fakeLitMask * _FakeLightIntensity * 0.22h;

                #if defined(_WOOL_RELIEF)
                    // The smooth light above is nearly flat across a face; this adds what each stitch catches or loses compared to it.
                    half relief = fakeNdl - dot(normalize(input.normalWS), fakeLightDir);
                    litColor *= 1.0h + (clamp(relief, -0.75h, 0.6h) * _ReliefLight);
                #endif

                // One occlusion value: stitch grooves x cube seams x slow vertex shade.
                half2 toEdge = min(input.faceUvOcclusion.xy, 1.0h - input.faceUvOcclusion.xy);
                half seam = saturate(min(toEdge.x, toEdge.y) / _SeamWidth);
                half occlusion = stitch * lerp(1.0h, seam, _SeamStrength) * input.faceUvOcclusion.z;
                // Darkening keeps the paint's own hue: the strongest channel fades last.
                litColor *= occlusion * lerp(half3(1, 1, 1), input.hue, _RichShade * saturate(1.0h - occlusion));
                litColor += baseColor * _BounceColor.rgb * (_BounceStrength * saturate(0.5h - (normalWS.y * 0.5h)));

                half3 halfDir = normalize(fakeLightDir + viewDir);
                half specularShape = pow(saturate(dot(normalWS, halfDir)), _HighlightSize);
                half specular = specularShape * _HighlightStrength * litMask;
                litColor += _HighlightColor.rgb * specular;
                half gloss = specularShape * specularShape;
                gloss *= gloss;
                gloss *= gloss;
                litColor += gloss * _GlossStrength;

                half facing = 1.0h - saturate(dot(normalWS, viewDir));
                half fresnel = facing * facing;
                litColor *= 1.0h - fresnel * _EdgeDarkening;
                half rim = fresnel * facing * saturate((normalWS.y * 0.6h) + 0.4h);
                litColor += (baseColor + 0.15h) * _RimColor.rgb * (rim * _RimStrength);

                half luminance = dot(litColor, half3(0.2126h, 0.7152h, 0.0722h));
                litColor = lerp(luminance.xxx, litColor, _Saturation);
                litColor = MixFog(litColor, input.fogFactor);
                return half4(litColor, _Alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
