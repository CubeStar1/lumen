#ifndef FLOORPLANVIZ_SKY_BEHIND_INCLUDED
#define FLOORPLANVIZ_SKY_BEHIND_INCLUDED

// The colours behind the model, over the height of the picture, set by StageSky.cs.
TEXTURE2D(_PlanSky);
SAMPLER(sampler_PlanSky);

half3 SkyBehind(float3 positionWS)
{
    float4 clip = TransformWorldToHClip(positionWS);
    float up = clip.y * _ProjectionParams.x / clip.w * 0.5 + 0.5;
    return SAMPLE_TEXTURE2D_LOD(_PlanSky, sampler_PlanSky, float2(0.5, up), 0).rgb;
}

#endif
