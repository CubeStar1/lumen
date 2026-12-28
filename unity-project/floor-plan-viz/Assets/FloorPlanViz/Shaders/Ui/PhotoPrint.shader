// Lays a photo out for a page: it covers the part that is clear to see, and beyond that its mirror image runs on, ever softer, for glass to
// lie over. Part of it, from the left, can show the view of the model it was made from.
Shader "FloorPlanViz/UI/PhotoPrint"
{
    Properties
    {
        _MainTex ("Photo", 2D) = "white" {}
        _ViewTex ("View", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            #define TAPS 24
            #define GOLDEN_ANGLE 2.39996

            sampler2D _MainTex;
            sampler2D _ViewTex;
            float4 _Clear;  // The corner and the size of the clear part.
            float4 _Fit;    // The share of the photo that shows in it, and of the view.
            float _Split;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            float2 Mirror(float2 spot)
            {
                return 1 - abs(1 - fmod(abs(spot), 2));
            }

            float3 Look(float2 spot)
            {
                float2 at = Mirror(spot) - 0.5;
                return spot.x < _Split
                    ? tex2Dlod(_ViewTex, float4(at * _Fit.zw + 0.5, 0, 0)).rgb
                    : tex2Dlod(_MainTex, float4(at * _Fit.xy + 0.5, 0, 0)).rgb;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 spot = (input.uv - _Clear.xy) / _Clear.zw;
                float2 past = max(max(-spot, spot - 1), 0);
                float reach = saturate(max(past.x, past.y) * 12) * 0.06;
                if (reach <= 0)
                    return float4(Look(spot), 1);
                float3 sum = 0;
                for (int i = 0; i < TAPS; i++)
                {
                    float angle = i * GOLDEN_ANGLE;
                    sum += Look(spot + float2(cos(angle), sin(angle)) * reach * sqrt((i + 0.5) / TAPS));
                }
                return float4(sum / TAPS, 1);
            }
            ENDHLSL
        }
    }
}
