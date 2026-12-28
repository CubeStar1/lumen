Shader "FloorPlanViz/UI/GlassPanel"
{
    // A sheet of clear glass over a picture. It is one material throughout: the picture, a little evened out, bends more and more towards the
    // edge, where there is a hairline of light.
    // GlassPanel.cs packs each sheet's shape and look into its vertices, so all sheets over one picture draw together. Lengths are in points.
    Properties
    {
        [PerRendererData] _MainTex ("Picture behind", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            static const float3 Luma = float3(0.2126, 0.7152, 0.0722);
            static const float2 TowardsLight = float2(-0.5, 0.866);
            static const float Saturation = 1.4;
            static const float Split = 0.05;
            static const float ShadowDrop = 7;

            Texture2D _MainTex;
            SamplerState sampler_MainTex;
            float4 _ClipRect;

            struct Input
            {
                float4 position : POSITION;
                float4 colour : COLOR;
                float4 shape : TEXCOORD0;    // point from the middle, half size
                float4 behind : TEXCOORD1;   // the picture's spot at the middle, and how far it goes per point
                float4 bend : TEXCOORD2;     // corner radius, bevel, bend, two blur levels (or minus the opacity, with no picture)
                float4 look : TEXCOORD3;     // packed wash and calm, shine, shadow, packed tint
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 colour : COLOR;
                float4 shape : TEXCOORD0;
                nointerpolation float4 behind : TEXCOORD1;
                nointerpolation float4 bend : TEXCOORD2;
                nointerpolation float4 look : TEXCOORD3;   // wash, shine, shadow, calm
                nointerpolation float3 tint : TEXCOORD4;
                float2 place : TEXCOORD5;
            };

            float3 Unpack(float packed)
            {
                return float3(fmod(packed, 256), fmod(floor(packed / 256), 256), floor(packed / 65536)) / 255;
            }

            Varyings Vert(Input input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.colour = input.colour;
                output.shape = input.shape;
                output.behind = input.behind;
                output.bend = input.bend;
                output.look = float4(fmod(input.look.x, 256) / 255, input.look.yz, floor(input.look.x / 256) / 255);
                output.tint = Unpack(input.look.w);
                output.place = input.position.xy;
                return output;
            }

            // The way out of a rounded box whose corners are wide enough for the bend to turn smoothly round them.
            float2 WayOut(float2 at, float2 halfSize, float radius)
            {
                radius = min(radius, min(halfSize.x, halfSize.y));
                float2 outer = max(abs(at) - halfSize + radius, 0);
                return outer / max(length(outer), 0.001) * (at < 0 ? -1 : 1);
            }

            // The distance to the edge of a rounded box, negative inside, and the way out of it.
            float3 Box(float2 at, float2 halfSize, float radius)
            {
                float2 corner = abs(at) - halfSize + radius;
                float2 outer = max(corner, 0);
                float away = length(outer);
                float2 way = away > 0.001 ? outer / away : (corner.x > corner.y ? float2(1, 0) : float2(0, 1));
                return float3(away + min(max(corner.x, corner.y), 0) - radius, way * (at < 0 ? -1 : 1));
            }

            // Four taps that together weigh sixteen texels, as a mip level on its own looks blocky when it is stretched.
            float3 Smooth(float2 spot, float level)
            {
                float width, height, levels;
                _MainTex.GetDimensions((uint)level, width, height, levels);
                float2 size = float2(width, height);
                float2 texel = spot * size - 0.5;
                float2 f = frac(texel);
                texel -= f;
                float2 f2 = f * f, f3 = f2 * f;
                float2 w0 = (1 - f) * (1 - f) * (1 - f) / 6;
                float2 w1 = (4 - 6 * f2 + 3 * f3) / 6;
                float2 w3 = f3 / 6;
                float2 w2 = 1 - w0 - w1 - w3;
                float2 a = w0 + w1, b = w2 + w3;
                float2 u = (texel - 0.5 + w1 / a) / size;
                float2 v = (texel + 1.5 + w3 / b) / size;
                float3 below = _MainTex.SampleLevel(sampler_MainTex, float2(u.x, u.y), level).rgb * a.x + _MainTex.SampleLevel(sampler_MainTex, float2(v.x, u.y), level).rgb * b.x;
                float3 above = _MainTex.SampleLevel(sampler_MainTex, float2(u.x, v.y), level).rgb * a.x + _MainTex.SampleLevel(sampler_MainTex, float2(v.x, v.y), level).rgb * b.x;
                return below * a.y + above * b.y;
            }

            // The colours are worked with as they look, and handed on as the light they are.
            float3 Seen(float3 light) { return LinearToGammaSpace(light); }
            float3 Light(float3 seen) { return GammaToLinearSpace(seen); }

            float3 Behind(Varyings input, float2 shift)
            {
                float level = fmod(input.bend.w, 16);
                float2 spot = input.behind.xy + (input.shape.xy + shift) * input.behind.zw;
                float3 colour = Smooth(spot, level);
                if (dot(shift, shift) > 1)
                {
                    float2 apart = shift * Split * input.behind.zw;
                    colour.r = Smooth(spot + apart, level).r;
                    colour.b = Smooth(spot - apart, level).b;
                }
                colour = Seen(colour);
                if (input.look.w > 0)
                    colour = lerp(colour, Seen(Smooth(spot, floor(input.bend.w / 16))), input.look.w);
                return saturate(lerp(dot(colour, Luma), colour, Saturation));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 at = input.shape.xy, halfSize = input.shape.zw;
                float radius = input.bend.x, bevel = input.bend.y;
                float pixel = max(length(float2(ddx(at.x), ddy(at.y))) * 0.7071, 0.0001);
                float3 box = Box(at, halfSize, radius);
                float cover = saturate(0.5 - box.x / pixel);
                float inside = max(-box.x, 0);

                bool isPlain = input.bend.w < 0;
                float3 colour = input.tint;
                if (!isPlain)
                {
                    float rise = 1 - saturate(inside / bevel);
                    float2 shift = -WayOut(at, halfSize, max(radius, bevel * 1.5)) * input.bend.z * (1 - sqrt(max(1 - rise * rise, 0)));
                    colour = lerp(Behind(input, shift), input.tint, input.look.x);
                }

                float side = dot(box.yz, TowardsLight);
                float lit = 0.22 + 0.78 * pow(abs(side), 1.6) * (side > 0 ? 1 : 0.7);
                float rimAt = (inside - 0.45) / 0.42;
                float rim = exp(-rimAt * rimAt) * 0.95 + exp(-inside / 2.6) * 0.16;
                colour += (1 - colour) * saturate(rim * lit * input.look.y);

                float fall = 1 / (1 + exp(Box(at + float2(0, ShadowDrop), halfSize, radius).x / 6));
                float lineAt = (box.x - 0.4) / 0.45;
                float shade = saturate(fall * input.look.z + exp(-lineAt * lineAt) * 0.5 * input.look.z);
                shade = 1 - pow(1 - shade, 2.2);

                float solid = cover * (isPlain ? -input.bend.w : 1);
                float4 result = float4(Light(colour) * solid, solid + shade * (1 - cover));
                result.rgb *= input.colour.rgb;
                result *= input.colour.a;
                #ifdef UNITY_UI_CLIP_RECT
                result *= UnityGet2DClipping(input.place, _ClipRect);
                #endif
                return result;
            }
            ENDHLSL
        }
    }
}
