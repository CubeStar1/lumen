Shader "FloorPlanViz/Lawn"
{
    // Grass around the house that fades out into the garden of the sky image.
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _FadeStart ("Fade Start", Float) = 8
        _FadeEnd ("Fade End", Float) = 22
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Lawn"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 plan : TEXCOORD1;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.plan = positionOS.xz;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 near = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.plan * _BaseMap_ST.xy).rgb;
                half3 broad = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.plan * _BaseMap_ST.xy * 0.13).rgb;
                half3 grass = near * lerp(0.7, 1.3, broad.g * 2) * _BaseColor.rgb;
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lit = grass * (SampleSH(half3(0, 1, 0)) + sun.color * sun.shadowAttenuation * saturate(sun.direction.y));
                return half4(lit, 1 - smoothstep(_FadeStart, _FadeEnd, length(input.plan)));
            }
            ENDHLSL
        }
    }
}
