Shader "FloorPlanViz/Stage/Relief"
{
    // A floor plan drawing whose ink rises off the paper as walls of light. Its height map comes from InkMap.
    Properties
    {
        _Photo ("Drawing", 2D) = "white" {}
        _Ink ("Ink Height", 2D) = "black" {}
        _Rise ("Rise", Range(0, 1)) = 0
        _Height ("Height", Float) = 0.16
        _Scan ("Scanned Up To", Float) = -1
        _Beam ("Beam Position", Float) = -1
        _Fade ("Fade", Range(0, 1)) = 1
        [HDR] _Glow ("Glow", Color) = (0.25, 0.75, 2.2, 1)
        [HDR] _Crest ("Crest", Color) = (1.6, 2.6, 3.6, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Relief"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Photo);  SAMPLER(sampler_Photo);
            TEXTURE2D(_Ink);    SAMPLER(sampler_Ink);

            CBUFFER_START(UnityPerMaterial)
                float4 _Photo_ST;
                half4 _Glow;
                half4 _Crest;
                float _Rise;
                float _Height;
                float _Scan;
                float _Beam;
                half _Fade;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float lift : TEXCOORD1;
            };

            // Ink the beam has passed stays up; under the beam itself it leaps a little higher.
            float Lift(float2 uv)
            {
                float ink = SAMPLE_TEXTURE2D_LOD(_Ink, sampler_Ink, uv, 0).r;
                float passed = smoothstep(0.02, -0.06, uv.x - _Scan);
                float leap = exp(-abs(uv.x - _Beam) * 26) * 0.4;
                return ink * saturate(passed * _Rise + leap * _Rise);
            }

            Varyings Vertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.uv = uv;
                output.lift = Lift(uv);
                float ripple = sin(_Time.y * 2.2 + uv.x * 9 + uv.y * 7) * 0.05 + 1;
                positionOS.y += output.lift * _Height * ripple;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 paper = SAMPLE_TEXTURE2D(_Photo, sampler_Photo, input.uv).rgb;
                half luminance = dot(paper, half3(0.3, 0.59, 0.11));
                float2 border = min(input.uv, 1 - input.uv);
                half edge = smoothstep(0, 0.06, min(border.x, border.y));

                // The sheet itself darkens to blueprint once scanned, leaving its drawing as faint light lines.
                half scanned = smoothstep(0.01, -0.03, input.uv.x - _Scan) * saturate(_Rise * 2);
                half3 blueprint = half3(0.012, 0.03, 0.075) + _Glow.rgb * (1 - luminance) * 0.3;
                half3 sheet = lerp(paper * 0.72, blueprint, scanned);

                half height = saturate(input.lift);
                half bands = 0.75 + 0.25 * sin(input.lift * 70 - _Time.y * 5);
                half3 wall = lerp(_Glow.rgb * 0.45 * bands, _Crest.rgb, smoothstep(0.72, 1, height));
                half3 colour = lerp(sheet, wall, smoothstep(0.04, 0.2, height));

                half beam = exp(-abs(input.uv.x - _Beam) * 120) + 0.25 * exp(-abs(input.uv.x - _Beam) * 14);
                colour += _Crest.rgb * beam * step(0.001, _Rise);
                return half4(colour, edge * _Fade * lerp(1, 0.9, scanned));
            }
            ENDHLSL
        }
    }
}
