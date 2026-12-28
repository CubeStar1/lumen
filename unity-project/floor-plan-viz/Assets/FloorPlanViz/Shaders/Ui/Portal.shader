Shader "FloorPlanViz/UI/Portal"
{
    // The page of a plan as it grows out of what was tapped: a rounded window on the sky with a still of the model in it. A still's own plain
    // background turns into the sky as the window opens, so it has no edges to see. Set by PagePortal.cs, with lengths in points.
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Under ("Still", 2D) = "white" {}
        _Over ("Still over it", 2D) = "white" {}
        _Sky ("Sky", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            static const float ShadowReach = 14;

            sampler2D _Under, _Over, _Sky;
            float4 _UnderPlace, _OverPlace;   // smallest corner and size
            float4 _UnderPaper, _OverPaper;   // the colour the still stands on, and 1 if it does
            float4 _Strength;                 // of the still, and of the one over it
            float4 _Window;                   // middle and half size
            float4 _Screen;                   // foot and height
            float4 _Look;                     // corner radius, how far the paper has turned into sky, shadow

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 colour : COLOR;
                float2 at : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION, float4 colour : COLOR)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(position);
                output.colour = colour;
                output.at = position.xy;
                return output;
            }

            float Box(float2 at, float2 halfSize, float radius)
            {
                float2 corner = abs(at) - halfSize + radius;
                return length(max(corner, 0)) + min(max(corner.x, corner.y), 0) - radius;
            }

            float Mean(float3 colour) { return dot(colour, 1.0 / 3); }

            // How much a colour is of the paper, or of a shadow on it.
            float OnPaper(float3 colour, float3 paper)
            {
                float light = Mean(colour);
                float3 apart = abs(colour / max(light, 0.01) - paper / Mean(paper));
                return saturate(1 - dot(apart, 1) * 7) * saturate((light - 0.24) / 0.35) * saturate((Mean(paper) + 0.02 - light) / 0.02);
            }

            float3 Lay(float3 below, sampler2D still, float4 place, float4 paper, float strength, float2 at, float3 sky)
            {
                float2 spot = (at - place.xy) / place.zw;
                float inside = all(spot >= 0 && spot <= 1);
                float3 colour = LinearToGammaSpace(tex2Dlod(still, float4(spot, 0, 0)).rgb);
                if (paper.a > 0)
                    colour = lerp(colour, colour * sky / paper.rgb, OnPaper(colour, paper.rgb) * _Look.y);
                return lerp(below, colour, inside * strength);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float away = Box(input.at - _Window.xy, _Window.zw, _Look.x);
                float cover = saturate(0.5 - away / max(fwidth(away), 0.0001));
                float3 sky = LinearToGammaSpace(tex2Dlod(_Sky, float4(0.5, (input.at.y - _Screen.x) / _Screen.y, 0, 0)).rgb);
                float3 paper = lerp(_UnderPaper.rgb, _OverPaper.rgb, _Strength.y * _OverPaper.a);
                float3 colour = lerp(paper, sky, _Look.y);
                colour = Lay(colour, _Under, _UnderPlace, _UnderPaper, _Strength.x, input.at, sky);
                colour = Lay(colour, _Over, _OverPlace, _OverPaper, _Strength.y, input.at, sky);
                float shadow = _Look.z / (1 + exp(Box(input.at - _Window.xy + float2(0, 10), _Window.zw, _Look.x) / ShadowReach));
                float4 result = float4(GammaToLinearSpace(colour) * cover, cover + shadow * (1 - cover));
                return result * input.colour.a;
            }
            ENDHLSL
        }
    }
}
