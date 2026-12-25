Shader "FloorPlanViz/Stage/Grid"
{
    // A blueprint grid that fades into the dark, with slow rings of light running outwards.
    Properties
    {
        [HDR] _Line ("Line", Color) = (0.12, 0.34, 0.8, 1)
        _Cell ("Cell Size", Float) = 0.1
        _Radius ("Radius", Float) = 2.6
        _Strength ("Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Grid"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Line;
                float _Cell;
                float _Radius;
                half _Strength;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 plan : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 position = TransformObjectToWorld(positionOS.xyz);
                output.plan = position.xz - TransformObjectToWorld(float3(0, 0, 0)).xz;
                output.positionCS = TransformWorldToHClip(position);
                return output;
            }

            half Lines(float2 position, float cell, float width)
            {
                float2 scaled = position / cell;
                float2 distance = abs(frac(scaled - 0.5) - 0.5);
                float2 pixel = max(fwidth(scaled), 1e-4);
                float2 lines = saturate(1 - (distance - width) / pixel) * saturate(0.5 / pixel);
                return max(lines.x, lines.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float distance = length(input.plan);
                half fade = saturate(1 - distance / _Radius);
                half grid = Lines(input.plan, _Cell, 0.004) * 0.35 + Lines(input.plan, _Cell * 5, 0.003);
                float ring = frac(distance / _Radius - _Time.y * 0.14);
                half pulse = exp(-abs(ring - 0.5) * 34);
                return half4(_Line.rgb * _Strength * fade * fade * (grid * (0.55 + pulse * 3) + pulse * 0.05), 0);
            }
            ENDHLSL
        }
    }
}
