#ifndef LPT_COMMON_INCLUDED
#define LPT_COMMON_INCLUDED

// Shared Low Poly Toolkit functions (Lit, Water, Outline, Shader Graph).
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Scene globals pushed by LowPolyEnvironment. Outside UnityPerMaterial so SRP Batcher compatibility holds.
TEXTURE2D(_LPT_GlobalPalette);
float _LPT_GlobalPaletteSet; // 1 when a palette is pushed; the texture may be stale when 0
half _LPT_SnowAmount;
half4 _LPT_SnowColor;
half _LPT_Wetness;
float4 _LPT_WindParams; // xy: normalized XZ direction, z: strength (m), w: speed

half3 LPT_SamplePalette(TEXTURE2D_PARAM(baseMap, samplerBaseMap), float2 uv)
{
    half3 color = SAMPLE_TEXTURE2D(baseMap, samplerBaseMap, uv).rgb;
#if defined(_LPT_GLOBAL_PALETTE)
    color = lerp(color, SAMPLE_TEXTURE2D(_LPT_GlobalPalette, sampler_PointClamp, uv).rgb, (half)_LPT_GlobalPaletteSet);
#endif
    return color;
}

// Time is a parameter so motion vectors can evaluate last frame's sway too.
float3 LPT_ApplyWindAtTime(float3 positionWS, float3 positionOS, float weight, float heightMeters, float time)
{
    float amplitude = _LPT_WindParams.z * weight * saturate(positionOS.y / max(heightMeters, 1e-4));
    float phase = dot(positionWS.xz, float2(0.37, 0.23)) + time * _LPT_WindParams.w;
    float sway = 0.5 + 0.5 * sin(phase) + 0.15 * sin(phase * 3.1 + 1.7); // lean downwind plus flutter
    positionWS.xz += _LPT_WindParams.xy * (sway * amplitude);
    return positionWS;
}

float3 LPT_ApplyWind(float3 positionWS, float3 positionOS, float weight, float heightMeters)
{
    return LPT_ApplyWindAtTime(positionWS, positionOS, weight, heightMeters, _Time.y);
}

float4 LPT_PSXSnap(float4 positionCS, float resolution)
{
    if (abs(positionCS.w) < 1e-6) return positionCS;
    float2 halfGrid = float2(resolution * _ScreenParams.x / _ScreenParams.y, resolution) * 0.5; // NDC spans 2 units
    halfGrid = max(halfGrid, 1.0);
    positionCS.xy = round(positionCS.xy / positionCS.w * halfGrid) / halfGrid * positionCS.w;
    return positionCS;
}

half3 LPT_FlatNormalWS(float3 positionWS)
{
    float3 normal = normalize(cross(ddy(positionWS), ddx(positionWS)));
    // ddx/ddy handedness depends on render-target flip; orient toward the viewer instead.
    return (half3)(dot(normal, GetWorldSpaceViewDir(positionWS)) < 0 ? -normal : normal);
}

void LPT_ApplySnowWet(inout half3 albedo, inout half smoothness, half3 normalWS, half snowMask, half snowThreshold, half wetMask)
{
    half snow = smoothstep(snowThreshold, snowThreshold + half(0.15), normalWS.y) * _LPT_SnowAmount * snowMask;
    albedo = lerp(albedo, _LPT_SnowColor.rgb, snow);
    half w = _LPT_Wetness * wetMask;
    albedo *= lerp(half(1.0), half(0.6), w);
    smoothness = lerp(smoothness, half(0.9), w);
}

#endif
