Shader "FloorPlanViz/Glass"
{
    // Clear glazing: faintly tinted, with reflections that strengthen at a glancing angle.
    Properties
    {
        _Tint ("Tint", Color) = (0.7, 0.8, 0.85, 0.05)
        _Reflection ("Reflection", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Glass"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PlanLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Reflection;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vertex(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 edge = ApplyReveal(input.positionWS);
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                PlanLight baked = SamplePlanLight(input.positionWS, normal);
                half fresnel = 0.04 + 0.96 * pow(1 - saturate(dot(normal, view)), 5);
                half3 mirrored = GlossyEnvironmentReflection(reflect(-view, normal), input.positionWS, 0.02, 1);
                half reflection = fresnel * _Reflection;
                half alpha = saturate(_Tint.a + reflection);
                return half4(ApplyFocus(_Tint.rgb * baked.irradiance * _Tint.a + mirrored * reflection, input.positionWS) + edge * 0.4, alpha);
            }
            ENDHLSL
        }
    }
}
