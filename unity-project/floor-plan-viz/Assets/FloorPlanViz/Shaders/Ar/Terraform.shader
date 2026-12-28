Shader "FloorPlanViz/Ar/Terraform"
{
    // Hexagonal columns that rise out of a surface as it is found, roll like terrain, and lie down flat where the model will stand.
    // Placed and driven by SurfaceScan.cs.
    Properties
    {
        _Deep ("Deep", Color) = (0, 0.32, 0.95, 1)
        _Bright ("Bright", Color) = (0.1, 0.62, 1, 1)
        _Peak ("Peak", Color) = (0.86, 0.97, 1, 1)
        _Relief ("Relief", Float) = 0.13
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Deep;
            half4 _Bright;
            half4 _Peak;
            float _Relief;
        CBUFFER_END

        // How far each cell has grown, from 0 to 1. The window of cells moves over the surface, so it wraps around the texture.
        TEXTURE2D(_Cells);
        float4 _Window;  // xy: first cell, z: cells each way, w: distance between cells
        float4 _Focus;   // xy: middle of the field, z: its radius, w: seconds since it began
        float4 _Pad;     // xy: middle of the landing pad, z: its radius, w: how flat it is
        float4 _Burst;   // xy: where the model was placed, z: how far the wave has got, w: 1 while it runs

        struct Attributes
        {
            float3 positionOS : POSITION;  // xz: corner of the cell, y: 0 at the foot and 1 at the top
            half3 normalOS : NORMAL;
            float2 cell : TEXCOORD0;
            half2 rim : TEXCOORD1;         // x: 0 in the middle of the top and 1 at its edge, y: 1 on the sides
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 rim : TEXCOORD0;         // zw: height up the column, how high the column is
            half4 glow : TEXCOORD1;        // x: flash, y: edge of the pad, z: inside the pad, w: shade of the side
        };

        float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

        float Noise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
        }

        float Bump(float distance, float width) { return exp(-distance * distance / (width * width)); }

        Varyings Vertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            float2 cell = input.cell + _Window.xy;
            float2 wrapped = cell - floor(cell / _Window.z) * _Window.z;
            float grown = LOAD_TEXTURE2D_LOD(_Cells, int2(wrapped), 0).r;

            float2 middle = float2(cell.x + 0.5 * fmod(abs(cell.y), 2), cell.y * 0.8660254) * _Window.w;
            float time = _Focus.w;
            float reach = 1 - smoothstep(0.62, 1, distance(middle, _Focus.xy) / _Focus.z);

            // Springs up past its height and settles.
            float back = grown - 1;
            float spring = 1 + 2.7 * back * back * back + 1.7 * back * back;

            float hills = Noise(middle * 4.2 + time * float2(0.32, 0.18)) * 0.7 + Noise(middle * 10 - time * float2(0.2, 0.36)) * 0.3;
            hills = smoothstep(0.28, 0.9, hills);
            float fromPad = distance(middle, _Pad.xy);
            float pulse = Bump(fromPad - frac(time * 0.42) * _Focus.z * 1.1, 0.07);
            float height = _Relief * (0.05 + hills + pulse * 0.45);

            float inside = (1 - smoothstep(_Pad.z, _Pad.z + 0.16, fromPad)) * _Pad.w;
            height = lerp(height, _Relief * (0.035 + pulse * 0.09), inside);
            float edge = Bump(fromPad - _Pad.z - 0.02, 0.035) * _Pad.w;
            height += edge * _Relief * 0.22;

            // The wave that carries the field away when the model is placed.
            float ahead = distance(middle, _Burst.xy) - _Burst.z;
            float kept = lerp(1, smoothstep(-0.14, 0.02, ahead), _Burst.w);
            float crest = Bump(ahead, 0.11) * _Burst.w;
            height += crest * _Relief * 1.5;

            float size = saturate(spring) * saturate(reach * 3) * kept;
            height *= spring * reach * kept;

            float3 position = float3(middle.x + input.positionOS.x * size, input.positionOS.y * height + 0.002, middle.y + input.positionOS.z * size);
            output.positionCS = TransformObjectToHClip(position);
            output.rim = half4(input.rim, input.positionOS.y, saturate(height / _Relief));
            half3 normal = TransformObjectToWorldNormal(input.normalOS);
            output.glow = half4(saturate((1 - grown) * 1.6) + crest, edge, inside, 0.72 + 0.28 * dot(normal, normalize(half3(0.5, 0.3, -0.8))));
            return output;
        }
        ENDHLSL

        // Fills in the depth first, so only the nearest side of each column shows through the glass.
        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Columns"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                half high = input.rim.w;
                half flash = saturate(input.glow.x);
                half blur = max(fwidth(input.rim.x), 0.001);
                half outline = smoothstep(0.86 - blur, 0.86 + blur, input.rim.x) * (1 - input.rim.y);

                half3 body = lerp(_Deep.rgb, _Bright.rgb, saturate(high * 1.4));
                half3 top = lerp(body, _Peak.rgb, smoothstep(0.45, 1, high));
                half topAlpha = 0.1 + 0.62 * smoothstep(0.02, 0.7, high);
                half4 colour = lerp(half4(top, topAlpha), half4(lerp(_Bright.rgb, _Peak.rgb, high * 0.85), 0.92), outline);

                half4 side = half4(lerp(_Deep.rgb * 0.8, body, input.rim.z) * input.glow.w, lerp(0.12, 0.8, input.rim.z));
                colour = lerp(colour, side, input.rim.y);

                colour.rgb = lerp(colour.rgb, _Bright.rgb, input.glow.z * 0.6 * (1 - input.rim.y));
                colour = lerp(colour, half4(_Bright.rgb, 0.95), saturate(input.glow.y * 1.2) * (1 - input.rim.y * 0.6));
                colour = lerp(colour, half4(_Peak.rgb, 0.95), flash * 0.75);
                return colour;
            }
            ENDHLSL
        }
    }
}
