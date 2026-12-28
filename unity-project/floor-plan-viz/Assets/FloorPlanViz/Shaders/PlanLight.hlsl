#ifndef FLOORPLANVIZ_PLAN_LIGHT_INCLUDED
#define FLOORPLANVIZ_PLAN_LIGHT_INCLUDED

#include "SkyBehind.hlsl"

// Light baked for the plan on show, set for all shaders by PlanLight.cs. Levels are stacked along the texture's y axis.
#define MAX_PLAN_LEVELS 8

// Matches ModelEffects.RevealSlope.
#define REVEAL_SLOPE 0.35

TEXTURE3D(_PlanLightColour);
TEXTURE3D(_PlanLightDirection);
SAMPLER(sampler_PlanLightColour);

float4x4 _PlanFromWorld;
float4 _PlanLightArea;      // xy: smallest corner, zw: extent
float4 _PlanLightGrid;      // xyz: probes per level, w: number of levels (0 when there is no bake)
float4 _PlanLevels[MAX_PLAN_LEVELS]; // x: height of the level's floor, y: height of its walls
float4 _PlanLightTint;      // rgb: brightness of the real surroundings, w: how much of the sky's reflection is hidden indoors

// The build-up effect: x height the model has risen to, y width of the glowing edge, z strength of the glow, w 1 while running.
float4 _PlanReveal;
float4 _PlanRevealColour;

// A band of light that sweeps along the plan while it is being worked on: x its position, y its width, z its strength.
float4 _PlanScan;

// One room picked out from the rest, set by RoomFocus.cs. The map holds the room shown before (r) and now (g).
TEXTURE2D(_PlanFocusMap);
SAMPLER(sampler_PlanFocusMap);
float4 _PlanFocusArea;      // xy: smallest corner, zw: extent
float4 _PlanFocusBand;      // xy: heights of the room before, zw: heights of the room now
float4 _PlanFocus;          // x: 1 while in use, y: how far the change from one to the other has got

struct PlanLight
{
    half3 irradiance;
    half openness;
};

PlanLight SamplePlanLight(float3 positionWS, half3 normalWS)
{
    PlanLight light;
    if (_PlanLightGrid.w < 0.5)
    {
        light.irradiance = SampleSH(normalWS);
        light.openness = 1;
        return light;
    }

    float3 position = mul(_PlanFromWorld, float4(positionWS, 1)).xyz;
    half3 normal = normalize(mul((float3x3)_PlanFromWorld, normalWS));

    int levels = (int)_PlanLightGrid.w;
    int level = 0;
    for (int i = 1; i < levels; i++)
        level = position.y > _PlanLevels[i].x - 0.05 ? i : level;

    // Reading one probe spacing off the surface keeps the light of the room behind a wall out of this one.
    float3 grid = _PlanLightGrid.xyz;
    float3 cell = float3(position.x - _PlanLightArea.x, position.y - _PlanLevels[level].x, position.z - _PlanLightArea.y)
        / float3(_PlanLightArea.z, _PlanLevels[level].y, _PlanLightArea.w) * grid;
    cell += normal * float3(1, 0.6, 1);
    cell.y = clamp(cell.y, 0.5, grid.y - 0.5) + level * grid.y;
    float3 uvw = cell / float3(grid.x, grid.y * levels, grid.z);

    half4 colour = SAMPLE_TEXTURE3D_LOD(_PlanLightColour, sampler_PlanLightColour, uvw, 0);
    half3 direction = SAMPLE_TEXTURE3D_LOD(_PlanLightDirection, sampler_PlanLightColour, uvw, 0).xyz;
    light.irradiance = colour.rgb * max(0.08, 1 + dot(direction, normal)) * _PlanLightTint.rgb;
    light.openness = lerp(1, saturate(colour.a), _PlanLightTint.w);
    return light;
}

// Fades whatever is outside the room picked out towards the background.
half3 ApplyFocus(half3 colour, float3 positionWS)
{
    if (_PlanFocus.x < 0.5)
        return colour;
    float3 position = mul(_PlanFromWorld, float4(positionWS, 1)).xyz;
    half2 inside = SAMPLE_TEXTURE2D_LOD(_PlanFocusMap, sampler_PlanFocusMap, (position.xz - _PlanFocusArea.xy) / _PlanFocusArea.zw, 0).rg;
    inside.x *= step(_PlanFocusBand.x, position.y) * step(position.y, _PlanFocusBand.y);
    inside.y *= step(_PlanFocusBand.z, position.y) * step(position.y, _PlanFocusBand.w);
    half3 faded = lerp(dot(colour, half3(0.3, 0.59, 0.11)).xxx, SkyBehind(positionWS), 0.72);
    return lerp(faded, colour, lerp(inside.x, inside.y, _PlanFocus.y));
}

float RevealNoise(float3 p)
{
    return frac(sin(dot(floor(p * 14), float3(12.9898, 78.233, 37.719))) * 43758.5453);
}

// Cuts away everything above the rising edge and returns the glow of the edge itself.
half3 ApplyReveal(float3 positionWS)
{
    if (_PlanReveal.w < 0.5 && _PlanScan.z <= 0)
        return 0;
    float3 position = mul(_PlanFromWorld, float4(positionWS, 1)).xyz;
    float behind = _PlanScan.x - position.x;
    float band = max(_PlanScan.y, 1e-3);
    half3 scan = _PlanRevealColour.rgb * _PlanScan.z * (exp(-abs(behind) / band * 14) + 0.22 * step(0, behind) * exp(-behind / band * 1.6));
    if (_PlanReveal.w < 0.5)
        return scan;
    // The edge is a cone rather than a level, so the plan spreads out from its middle as it rises.
    float spread = distance(position.xz, _PlanLightArea.xy + _PlanLightArea.zw * 0.5) * REVEAL_SLOPE;
    float below = _PlanReveal.x + (RevealNoise(position) - 0.5) * _PlanReveal.y * 0.35 - position.y - spread;
    clip(below);
    return scan + _PlanRevealColour.rgb * _PlanReveal.z * exp(-below / max(_PlanReveal.y, 1e-3) * 5);
}

#endif
