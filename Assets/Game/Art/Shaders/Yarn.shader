// Soft yarn / knit look for mobile URP: wrapped (fabric-like) diffuse, shadow side tinted instead of going grey,
// stitch albedo + normal map for the knit relief, and a fuzzy sheen on the silhouette like wool fibres.
// Vertex colour multiplies the colour (threads use it so one material serves every colour).
Shader "ThreadPuzzle/Yarn"
{
    Properties
    {
        [MainTexture] _BaseMap("Stitch Albedo (grey, dark = crevices)", 2D) = "white" {}
        [MainColor] _BaseColor("Yarn Colour", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap("Stitch Normal", 2D) = "bump" {}
        _BumpScale("Stitch Relief", Range(0, 3)) = 1
        _Wrap("Soft Wrap Light (0 = hard, 1 = very soft)", Range(0, 1)) = 0.55
        _AmbientStrength("Ambient Probe Strength", Range(0, 2)) = 0.7
        _AmbientColor("Extra Ambient", Color) = (0.2, 0.2, 0.26, 1)
        _ShadowTint("Shadow Side Tint (white = keep the yarn's own hue)", Color) = (1, 1, 1, 1)
        _Exposure("Exposure (match on-screen colour to the palette)", Range(0.5, 3)) = 1
        _SheenColor("Fuzz Sheen Colour", Color) = (1, 1, 1, 1)
        _SheenStrength("Fuzz Sheen", Range(0, 2)) = 0.5
        _SheenPower("Fuzz Sheen Tightness", Range(0.5, 8)) = 2.5
        _Saturation("Colour Saturation", Range(0, 2)) = 1
        _ShineStrength("Soft Shine (0 = matte)", Range(0, 1)) = 0
        _ShineGloss("Shine Tightness (low = broad soft band)", Range(2, 128)) = 16
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "YarnForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Wrap;
                half _AmbientStrength;
                half4 _AmbientColor;
                half4 _ShadowTint;
                half4 _SheenColor;
                half _SheenStrength;
                half _SheenPower;
                half _Saturation;
                half _Exposure;
                half _ShineStrength;
                half _ShineGloss;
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
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half stitch = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).r;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                half3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                half3 normalWS = normalize(TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS)));

                half3 albedo = _BaseColor.rgb * input.color.rgb;
                half luma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                albedo = max(half3(0, 0, 0), lerp(luma.xxx, albedo, _Saturation));

                Light mainLight = GetMainLight();
                half nDotL = dot(normalWS, mainLight.direction);
                half wrapped = saturate((nDotL + _Wrap) / (1.0h + _Wrap));
                half3 direct = mainLight.color * (wrapped * mainLight.distanceAttenuation);
                half3 ambient = (SampleSH(normalWS) * _AmbientStrength) + _AmbientColor.rgb;
                half3 shadowTint = lerp(_ShadowTint.rgb, half3(1, 1, 1), wrapped);

                half3 color = albedo * stitch * (direct + ambient) * shadowTint * _Exposure;

                half3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fuzz = pow(1.0h - saturate(dot(normalWS, viewDir)), _SheenPower);
                color += albedo * _SheenColor.rgb * (fuzz * _SheenStrength * (0.4h + (0.6h * wrapped)));

                // Soft broad highlight (like the glossy side of a wound spool); stays subtle so the colour holds.
                half3 halfDir = normalize(mainLight.direction + viewDir);
                half shine = pow(saturate(dot(normalWS, halfDir)), _ShineGloss) * _ShineStrength;
                // Tinted by the yarn colour so the shine never washes the colour out to grey/white.
                color += mainLight.color * lerp(albedo, half3(1, 1, 1), 0.35h) * shine;

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
