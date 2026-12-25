Shader "FloorPlanViz/Stage/Sun"
{
    // The sun over a model: a disc with a white rim in a soft glow, on a quad turned to the viewer.
    Properties
    {
        _Colour ("Colour", Color) = (1, 0.7, 0.17, 1)
        _Radius ("Radius", Range(0, 1)) = 0.28
        _Rim ("Rim", Range(0, 0.2)) = 0.055
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Sun"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half _Radius;
                half _Rim;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv * 2 - 1;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half from = length(input.uv);
                half soft = fwidth(from);
                half disc = 1 - smoothstep(_Radius - soft, _Radius + soft, from);
                half rim = 1 - smoothstep(_Radius + _Rim - soft, _Radius + _Rim + soft, from);
                half glow = saturate(1 - from);
                half3 colour = lerp(lerp(_Colour.rgb, half3(1, 1, 1), rim), _Colour.rgb, disc);
                return half4(colour, max(rim, glow * glow * 0.75));
            }
            ENDHLSL
        }
    }
}
