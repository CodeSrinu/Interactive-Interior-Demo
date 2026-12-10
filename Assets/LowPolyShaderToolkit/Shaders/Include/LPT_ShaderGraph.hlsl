#ifndef LPT_SHADERGRAPH_INCLUDED
#define LPT_SHADERGRAPH_INCLUDED

// Low Poly Toolkit - Shader Graph Custom Function entry points.
//
// Usage: add a Custom Function node, set Type = File, Source = this file, and Name = the function name
// WITHOUT the _float / _half suffix (Shader Graph appends it for the graph precision). Add the inputs and
// outputs below in this exact order:
//
//   LPT_Wind        in: Vector3 PositionWS, Vector3 PositionOS, Float Weight, Float Height
//                   out: Vector3 Out                      (use in the vertex stage; Height in meters)
//   LPT_PSXSnap     in: Vector4 PositionCS, Float Resolution
//                   out: Vector4 Out                      (vertex stage, clip-space position)
//   LPT_SnowWet     in: Vector3 Albedo, Float Smoothness, Vector3 NormalWS, Float SnowMask, Float SnowThreshold, Float WetMask
//                   out: Vector3 AlbedoOut, Float SmoothnessOut
//   LPT_ScenePalette in: Vector2 UV, Vector3 Fallback
//                   out: Vector3 Out                      (global palette when a LowPolyEnvironment pushes one, else Fallback)
//
// Scene globals (wind, snow, wetness, palette) come from the LowPolyEnvironment component.

#if defined(SHADERGRAPH_PREVIEW)
// Node previews include Shader Graph's own ShaderVariables.hlsl, which clashes with URP's Core.hlsl: pass inputs through.
void LPT_Wind_float(float3 PositionWS, float3 PositionOS, float Weight, float Height, out float3 Out) { Out = PositionWS; }
void LPT_Wind_half(half3 PositionWS, half3 PositionOS, half Weight, half Height, out half3 Out) { Out = PositionWS; }
void LPT_PSXSnap_float(float4 PositionCS, float Resolution, out float4 Out) { Out = PositionCS; }
void LPT_PSXSnap_half(half4 PositionCS, half Resolution, out half4 Out) { Out = PositionCS; }
void LPT_SnowWet_float(float3 Albedo, float Smoothness, float3 NormalWS, float SnowMask, float SnowThreshold, float WetMask, out float3 AlbedoOut, out float SmoothnessOut) { AlbedoOut = Albedo; SmoothnessOut = Smoothness; }
void LPT_SnowWet_half(half3 Albedo, half Smoothness, half3 NormalWS, half SnowMask, half SnowThreshold, half WetMask, out half3 AlbedoOut, out half SmoothnessOut) { AlbedoOut = Albedo; SmoothnessOut = Smoothness; }
void LPT_ScenePalette_float(float2 UV, float3 Fallback, out float3 Out) { Out = Fallback; }
void LPT_ScenePalette_half(half2 UV, half3 Fallback, out half3 Out) { Out = Fallback; }
#else

#include "LPT_Common.hlsl"

void LPT_Wind_float(float3 PositionWS, float3 PositionOS, float Weight, float Height, out float3 Out)
{
    Out = LPT_ApplyWind(PositionWS, PositionOS, Weight, Height);
}

void LPT_Wind_half(half3 PositionWS, half3 PositionOS, half Weight, half Height, out half3 Out)
{
    Out = (half3)LPT_ApplyWind((float3)PositionWS, (float3)PositionOS, (float)Weight, (float)Height);
}

void LPT_PSXSnap_float(float4 PositionCS, float Resolution, out float4 Out)
{
    Out = LPT_PSXSnap(PositionCS, Resolution);
}

void LPT_PSXSnap_half(half4 PositionCS, half Resolution, out half4 Out)
{
    Out = (half4)LPT_PSXSnap((float4)PositionCS, (float)Resolution);
}

void LPT_SnowWet_float(float3 Albedo, float Smoothness, float3 NormalWS, float SnowMask, float SnowThreshold, float WetMask, out float3 AlbedoOut, out float SmoothnessOut)
{
    half3 a = (half3)Albedo;
    half s = (half)Smoothness;
    LPT_ApplySnowWet(a, s, (half3)NormalWS, (half)SnowMask, (half)SnowThreshold, (half)WetMask);
    AlbedoOut = a;
    SmoothnessOut = s;
}

void LPT_SnowWet_half(half3 Albedo, half Smoothness, half3 NormalWS, half SnowMask, half SnowThreshold, half WetMask, out half3 AlbedoOut, out half SmoothnessOut)
{
    AlbedoOut = Albedo;
    SmoothnessOut = Smoothness;
    LPT_ApplySnowWet(AlbedoOut, SmoothnessOut, NormalWS, SnowMask, SnowThreshold, WetMask);
}

void LPT_ScenePalette_float(float2 UV, float3 Fallback, out float3 Out)
{
    Out = lerp(Fallback, SAMPLE_TEXTURE2D_LOD(_LPT_GlobalPalette, sampler_PointClamp, UV, 0).rgb, _LPT_GlobalPaletteSet);
}

void LPT_ScenePalette_half(half2 UV, half3 Fallback, out half3 Out)
{
    Out = lerp(Fallback, (half3)SAMPLE_TEXTURE2D_LOD(_LPT_GlobalPalette, sampler_PointClamp, (float2)UV, 0).rgb, (half)_LPT_GlobalPaletteSet);
}

#endif // SHADERGRAPH_PREVIEW
#endif
