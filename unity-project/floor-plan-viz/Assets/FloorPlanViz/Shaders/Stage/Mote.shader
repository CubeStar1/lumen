Shader "FloorPlanViz/Stage/Mote"
{
    // Soft additive specks for the dust of light above the drawing.
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.8, 1.6, 3, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Mote"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 colour : COLOR;
            };

            Varyings Vertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0, half4 colour : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv * 2 - 1;
                output.colour = colour;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half spot = saturate(1 - length(input.uv));
                return half4(_Tint.rgb * input.colour.rgb * input.colour.a * spot * spot, 0);
            }
            ENDHLSL
        }
    }
}
