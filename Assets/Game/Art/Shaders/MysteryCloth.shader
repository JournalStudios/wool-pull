// Silver cloth draped over a mystery spool. At rest it is opaque, with a slanted glint sweeping over it every few seconds
// (world-position phase, so every cloth shines at its own moment without per-object data). When it is pulled off
// (_Reveal 0 -> 1, set by MysteryCover) the hem flares out and ripples in the vertex shader while _Alpha fades.
// One light, no textures, no shadow maps. Mesh: uv.x = angle 0-1, colour r = 0 rim .. 1 hem, colour g = fold height.
Shader "ThreadPuzzle/Mystery Cloth"
{
    Properties
    {
        [Header(Cloth)]
        _BaseColor ("Cloth Colour", Color) = (0.74, 0.69, 0.79, 1)
        _ShadowColor ("Fold Colour (dark side)", Color) = (0.36, 0.30, 0.43, 1)
        _SheenColor ("Satin Sheen", Color) = (1, 0.97, 1, 1)
        _SheenStrength ("Satin Sheen Strength", Range(0, 1)) = 0.35
        // Light line along the top of every fold, dark in the grooves.
        _FoldContrast ("Fold Contrast", Range(0, 1)) = 0.7
        // Same key light as the spools and cubes (normalised).
        _LightDirection ("Light Direction", Vector) = (-0.546, 0.634, -0.546, 0)

        [Header(Glint)]
        _GlintStrength ("Glint Strength", Range(0, 1)) = 0.85
        _GlintPeriod ("Seconds Between Glints", Range(1, 12)) = 4
        _GlintTime ("Seconds One Glint Takes", Range(0.1, 2)) = 0.35

        [Header(Fly Off)]
        _Flare ("Hem Flare (share of the width)", Range(0, 2)) = 0.75
        _HemLift ("Hem Lift (metres)", Range(0, 0.4)) = 0.10
        _Ripple ("Hem Ripple (metres)", Range(0, 0.1)) = 0.035
        [HideInInspector] _Reveal ("Reveal", Range(0, 1)) = 0
        [HideInInspector] _Alpha ("Alpha", Range(0, 1)) = 1
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Cloth"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _SheenColor;
                float4 _LightDirection;
                half _SheenStrength;
                half _FoldContrast;
                half _GlintStrength;
                float _GlintPeriod;
                float _GlintTime;
                half _Flare;
                half _HemLift;
                half _Ripple;
                half _Reveal;
                half _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half3 viewDir : TEXCOORD1;
                float2 glint : TEXCOORD2; // x = slanted distance across the cloth, y = where the shine is now
                half fold : TEXCOORD3;
                half ridge : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 position = input.positionOS.xyz;
                float angle = input.uv.x * TWO_PI;
                half hem = input.color.r;
                half flare = hem * hem * _Reveal;
                position.xz *= 1.0 + (flare * _Flare * (0.8 + (0.35 * sin((angle * 3.0) + 1.3))));
                position.xz += input.normalOS.xz * (sin((angle * 5.0) + (_Reveal * 9.0)) * _Ripple * hem * _Reveal);
                position.y += hem * _Reveal * (_HemLift + (0.03 * sin((angle * 4.0) + (_Reveal * 7.0))));

                float3 positionWS = TransformObjectToWorld(position);
                float3 centre = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                // While it flies off it is drawn a little nearer along the view ray (same place on screen), so the spool never pokes through.
                float3 nearer = positionWS + (GetWorldSpaceNormalizeViewDir(positionWS) * (0.35 * saturate(_Reveal * 20.0)));
                output.positionCS = TransformWorldToHClip(nearer);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS + float3(0, -0.5 * flare, 0));
                output.viewDir = GetWorldSpaceNormalizeViewDir(positionWS);
                output.fold = input.color.g;
                output.ridge = saturate(hem * 4.0); // folds only exist on the skirt

                // Measured as the player sees it (view space, perspective removed), so the shine is one straight slanted line.
                float3 seen = TransformWorldToView(positionWS);
                float3 middle = TransformWorldToView(centre);
                float2 rel = (seen.xy * (middle.z / seen.z)) - middle.xy;
                float phase = frac((_Time.y / _GlintPeriod) + (centre.x * 0.31) + (centre.y * 0.47)) * _GlintPeriod;
                output.glint = float2(rel.x - (rel.y * 0.35), lerp(-0.6, 0.6, saturate(phase / _GlintTime)));
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 normalWS = normalize(input.normalWS) * (front ? 1.0h : -1.0h);
                half3 light = _LightDirection.xyz;
                half lit = smoothstep(0.22h, 0.95h, saturate((dot(normalWS, light) * 0.5h) + 0.5h));
                half groove = lerp(1.0h, input.fold, _FoldContrast);
                half3 color = lerp(_ShadowColor.rgb, _BaseColor.rgb, saturate((lit * 0.55h) + 0.45h) * groove);
                half ridge = input.fold * input.fold * input.fold * input.ridge;
                color += _SheenColor.rgb * (ridge * ridge * 0.22h * _FoldContrast * lit);

                half3 halfDir = normalize(light + input.viewDir);
                half sheen = pow(saturate(dot(normalWS, halfDir)), 14.0h);
                color += _SheenColor.rgb * (sheen * _SheenStrength);

                half across = input.glint.x - input.glint.y;
                half shine = saturate(1.0h - (abs(across) * 26.0h)) + (0.6h * saturate(1.0h - (abs(across - 0.065h) * 60.0h)));
                color = lerp(color, half3(1, 1, 1), saturate(shine) * _GlintStrength);
                return half4(color, _Alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
