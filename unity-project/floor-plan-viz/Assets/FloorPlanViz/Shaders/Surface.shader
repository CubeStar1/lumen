Shader "FloorPlanViz/Surface"
{
    // An opaque physically based surface lit by the sun, the plan's baked light and the surroundings' reflections.
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _MaskMap ("Occlusion (R) Roughness (G) Metalness (B)", 2D) = "white" {}
        _Roughness ("Roughness", Range(0, 2)) = 1
        _Metallic ("Metalness", Range(0, 1)) = 0
        _Occlusion ("Occlusion", Range(0, 1)) = 1
        _Sheen ("Cloth Sheen", Range(0, 1)) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "SurfaceInput.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
            #if defined(_NORMALMAP)
                half4 tangentWS : TEXCOORD3;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if defined(_NORMALMAP)
                output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
            #endif
                return output;
            }

            half3 SurfaceNormal(Varyings input, bool isFront)
            {
                half3 normal = normalize(input.normalWS);
            #if defined(_NORMALMAP)
                half3 detail = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, input.uv), _BumpScale);
                half3 tangent = normalize(input.tangentWS.xyz);
                half3 bitangent = cross(normal, tangent) * input.tangentWS.w;
                normal = normalize(detail.x * tangent + detail.y * bitangent + detail.z * normal);
            #endif
                return isFront ? normal : -normal;
            }

            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half3 edge = ApplyReveal(input.positionWS);
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
            #if defined(_ALPHATEST_ON)
                clip(base.a - _Cutoff);
            #endif
                half3 mask = half3(1, 1, 1);
            #if defined(_MASKMAP)
                mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, input.uv).rgb;
            #endif

                half3 normal = SurfaceNormal(input, isFront);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half facing = saturate(dot(normal, view));
                float2 screenUv = GetNormalizedScreenSpaceUV(input.positionCS);

                half3 colour = base.rgb * _BaseColor.rgb;
                half alpha = 1;
                BRDFData brdf;
                InitializeBRDFData(colour, saturate(mask.b * _Metallic), half3(0, 0, 0), 1 - saturate(mask.g * _Roughness), alpha, brdf);

                half occlusion = lerp(1, mask.r, _Occlusion);
                half direct = 1;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor contact = GetScreenSpaceAmbientOcclusion(screenUv);
                occlusion *= contact.indirectAmbientOcclusion;
                direct = contact.directAmbientOcclusion;
            #endif

                PlanLight baked = SamplePlanLight(input.positionWS, normal);
                half3 indirect = baked.irradiance * occlusion;
                half3 mirrored = GlossyEnvironmentReflection(reflect(-view, normal), input.positionWS, brdf.perceptualRoughness,
                    occlusion * baked.openness, screenUv);
                half3 lit = EnvironmentBRDF(brdf, indirect, mirrored, Pow4(1 - facing));

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                sun.color *= direct;
                lit += LightingPhysicallyBased(brdf, sun, normal, view);

                half fuzz = _Sheen * Pow4(1 - facing);
                lit += colour * fuzz * (indirect + sun.color * sun.shadowAttenuation * saturate(dot(normal, sun.direction)));
                return half4(ApplyFocus(lit + _EmissionColor.rgb * base.rgb, input.positionWS) + edge, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "SurfaceInput.hlsl"

            float3 _LightDirection;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 biased = ApplyShadowBias(output.positionWS, TransformObjectToWorldNormal(input.normalOS), _LightDirection);
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(biased));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                ApplyReveal(input.positionWS);
                ClipCutout(input.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "SurfaceInput.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half Fragment(Varyings input) : SV_Target
            {
                ApplyReveal(input.positionWS);
                ClipCutout(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "SurfaceInput.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                ApplyReveal(input.positionWS);
                ClipCutout(input.uv);
                return half4(normalize(input.normalWS) * (isFront ? 1 : -1), 0);
            }
            ENDHLSL
        }
    }
}
