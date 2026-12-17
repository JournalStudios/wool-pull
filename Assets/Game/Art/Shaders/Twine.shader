// Baker's twine between linked spools: the strand colour comes from the mesh's vertex colours (RopeTube), with a soft
// fixed studio light worked out per vertex. Opaque, one pass, no textures: about as cheap as a shader gets.
Shader "ThreadPuzzle/Twine"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Shade ("Brightness of the dark side", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Twine"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Shade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                half lit = dot(TransformObjectToWorldNormal(input.normalOS), normalize(half3(-0.35, 0.8, -0.5))) * 0.5 + 0.5;
                output.color = input.color.rgb * _Tint.rgb * lerp(_Shade, 1.04, lit);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
