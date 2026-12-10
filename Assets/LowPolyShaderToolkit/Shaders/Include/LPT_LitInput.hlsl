#ifndef LPT_LIT_INPUT_INCLUDED
#define LPT_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl" // _BaseMap, sampler_BaseMap, Alpha()
#include "LPT_Common.hlsl"

// Every material property, identical in all passes (SRP Batcher).
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _UseGlobalPalette;
    half _FlatShading;
    half _Smoothness;
    half _SnowMask;
    half _SnowThreshold;
    half _WetMask;
    half _Wind;
    half _WindWeight;
    float _WindHeight;
    half _PSX;
    float _PSXResolution;
    half _PSXAffine;
    half _AlphaClip;
    half _Cutoff;
    half _Cull;
CBUFFER_END

#endif
