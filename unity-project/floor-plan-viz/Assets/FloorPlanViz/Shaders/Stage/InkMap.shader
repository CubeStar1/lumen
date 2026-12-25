Shader "FloorPlanViz/Stage/InkMap"
{
    // Turns a photo of a plan into a height map of its walls: ink darker than the paper around it, without thin lines and lettering.
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }

    HLSLINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;

    float Luminance3(float2 uv, float lod)
    {
        return dot(tex2Dlod(_MainTex, float4(uv, 0, lod)).rgb, float3(0.3, 0.59, 0.11));
    }

    float4 Darkness(v2f_img input) : SV_Target
    {
        float paper = max(Luminance3(input.uv, 5), Luminance3(input.uv, 7));
        float ink = smoothstep(0.16, 0.42, paper - Luminance3(input.uv, 0));
        return ink;
    }

    float4 Thin(v2f_img input) : SV_Target
    {
        float ink = 1;
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
            ink = min(ink, tex2D(_MainTex, input.uv + float2(x, y) * _MainTex_TexelSize.xy).r);
        return ink;
    }

    float4 Thicken(v2f_img input) : SV_Target
    {
        float ink = 0;
        for (int y = -2; y <= 2; y++)
        for (int x = -2; x <= 2; x++)
            ink = max(ink, tex2D(_MainTex, input.uv + float2(x, y) * _MainTex_TexelSize.xy).r * (1 - 0.12 * length(float2(x, y))));
        return ink;
    }
    ENDHLSL

    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        Pass { HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Darkness
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Thin
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Thicken
            ENDHLSL }
    }
}
