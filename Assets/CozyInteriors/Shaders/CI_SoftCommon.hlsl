// Shared code for the Cozy Interiors shaders: pack globals, palette fetch, wall finishes, depth, shadow and motion passes.
// Define CI_SOFT or CI_EMISSIVE before the include for that shader's material buffer (same in every pass, for the
// SRP Batcher), plus CI_FORWARD_PASS for the Soft forward pass.
#ifndef CI_SOFT_COMMON_INCLUDED
#define CI_SOFT_COMMON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif
#if defined(CI_MOTION_VECTORS_PASS)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
#endif

// Pack globals, set by CIGlobals and the theme controller, never per material (keeps the SRP Batcher on).
TEXTURE2D(_CI_ThemePalette);
TEXTURE2D(_CI_ThemePaletteNext);
float _CI_ThemeBlend;
float _CI_LampLevel;
float _CI_PatternPeriods[16];  // metres per slice
float4 _CI_Finishes[16];       // finish i: [2i] upper zone, [2i + 1] lower zone; (slice, cell A, cell B, strength)
TEXTURE2D_ARRAY(_CI_PatternArray);
SAMPLER(sampler_CI_PatternArray);

#define CI_EDGE_LIGHT 0.10h
#define CI_AO_MIN 0.55h

struct CIAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    half4 color : COLOR;          // R AO, G slice / 15 (flame mask in Emissive), B pattern strength, A edge light
    float2 uvCellA : TEXCOORD0;   // palette cell A centre
    float2 uvPattern : TEXCOORD1; // metres from the pivot
    float2 uvCellB : TEXCOORD2;   // palette cell B centre in the fraction of x and y; whole part of x = finish zone
#if defined(CI_MOTION_VECTORS_PASS)
    float3 positionOld : TEXCOORD4;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// cell = row * 8 + column, row 0 at the bottom
float2 CI_CellUV(float cell) { return float2((fmod(cell, 8) + 0.5) / 8, (floor(cell / 8) + 0.5) / 8); }

// Point fetch at a cell centre from both theme palettes, blended; alpha is smoothness.
half4 CI_Palette(float2 uv)
{
    half4 a = SAMPLE_TEXTURE2D_LOD(_CI_ThemePalette, sampler_PointClamp, uv, 0);
    half4 b = SAMPLE_TEXTURE2D_LOD(_CI_ThemePaletteNext, sampler_PointClamp, uv, 0);
    return lerp(a, b, (half)_CI_ThemeBlend);
}

// Guard against an unset period array (0 would divide by zero).
float CI_Period(uint slice) { return max(_CI_PatternPeriods[min(slice, 15u)], 0.01); }

float3 _LightDirection;
float3 _LightPosition;

struct CIDepthVaryings
{
    float4 positionCS : SV_POSITION;
    float3 normalWS : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CIDepthVaryings CIShadowVertex(CIAttributes input)
{
    CIDepthVaryings o = (CIDepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
    return o;
}

CIDepthVaryings CIDepthVertex(CIAttributes input)
{
    CIDepthVaryings o = (CIDepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    o.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return o;
}

half4 CIEmptyFragment(CIDepthVaryings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif
    return 0;
}

half CIDepthOnlyFragment(CIDepthVaryings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif
    return input.positionCS.z;
}

void CIDepthNormalsFragment(CIDepthVaryings input, out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif
    float3 normalWS = normalize(input.normalWS);
#if defined(_GBUFFER_NORMALS_OCT)
    outNormalWS = half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(normalWS) * 0.5 + 0.5)), 0.0);
#else
    outNormalWS = half4(normalWS, 0.0);
#endif
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#if defined(CI_MOTION_VECTORS_PASS)
struct CIMotionVaryings
{
    float4 positionCS : SV_POSITION;
    float4 positionCSNoJitter : POSITION_CS_NO_JITTER;
    float4 previousPositionCSNoJitter : PREV_POSITION_CS_NO_JITTER;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CIMotionVaryings CIMotionVectorsVertex(CIAttributes input)
{
    CIMotionVaryings o = (CIMotionVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(positionWS);
    o.positionCSNoJitter = mul(_NonJitteredViewProjMatrix, float4(positionWS, 1));
    float3 previousOS = (unity_MotionVectorsParams.x == 1) ? input.positionOld : input.positionOS.xyz;
    o.previousPositionCSNoJitter = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, float4(previousOS, 1)));
    return o;
}

float4 CIMotionVectorsFragment(CIMotionVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    if (unity_MotionVectorsParams.y == 0.0) return float4(0, 0, 0, 0); // renderer set to force no motion
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif
    return float4(CalcNdcMotionVectorFromCsPositions(input.positionCSNoJitter, input.previousPositionCSNoJitter), 0, 0);
}
#endif

#if defined(CI_SOFT)
CBUFFER_START(UnityPerMaterial)
    float _Cull;
    float4 _Tint;
CBUFFER_END
#elif defined(CI_EMISSIVE)
CBUFFER_START(UnityPerMaterial)
    half _Intensity;
    half _OffLevel;
CBUFFER_END
#endif

#if defined(CI_SOFT) && defined(CI_FORWARD_PASS)
struct CIForwardVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    half4 cellA : TEXCOORD2;          // rgb colour, a smoothness
    half4 cellB : TEXCOORD3;
    float3 patternUVSlice : TEXCOORD4;
    half4 aoEdgeStrength : TEXCOORD5; // x AO, y edge, z strength
    half3 vertexSH : TEXCOORD6;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CIForwardVaryings CIForwardVertex(CIAttributes input)
{
    CIForwardVaryings o = (CIForwardVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(input.normalOS);

    float zone = floor(input.uvCellB.x);
    float2 uvA = input.uvCellA;
    float2 uvB = float2(input.uvCellB.x - zone, input.uvCellB.y);
    float slice = round(input.color.g * 15);
    half strength = input.color.b;
    if (zone > 0.5)
    {
        uint finish = min(unity_RendererUserValue, 7u);
        float4 f = _CI_Finishes[finish * 2 + (uint)min(zone, 2) - 1];
        slice = f.x; uvA = CI_CellUV(f.y); uvB = CI_CellUV(f.z); strength = f.w;
    }
    o.cellA = CI_Palette(uvA);
    o.cellB = CI_Palette(uvB);
    o.patternUVSlice = float3(input.uvPattern / CI_Period((uint)slice), slice);
    o.aoEdgeStrength = half4(input.color.r, input.color.a, strength, 0);
    o.vertexSH = SampleSH(o.normalWS);
    return o;
}

void CIForwardFragment(CIForwardVaryings input, out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif
    // the only fragment texture sample: pattern grey 0 selects cell A, 1 selects cell B
    half pattern = SAMPLE_TEXTURE2D_ARRAY(_CI_PatternArray, sampler_CI_PatternArray, input.patternUVSlice.xy, input.patternUVSlice.z).r;
    half4 cell = lerp(input.cellA, input.cellB, pattern * input.aoEdgeStrength.z);
    half ao = input.aoEdgeStrength.x;
    half3 albedo = cell.rgb * lerp(CI_AO_MIN, 1.0h, ao * ao * (3 - 2 * ao)) * (half3)_Tint.rgb;
    half value = max(max(albedo.r, albedo.g), max(albedo.b, 0.02h));
    albedo *= 1 + CI_EDGE_LIGHT * input.aoEdgeStrength.y / value;

    half3 normalWS = normalize(input.normalWS);
    SurfaceData s = (SurfaceData)0;
    s.albedo = saturate(albedo);
    s.alpha = 1;
    s.smoothness = cell.a;
    s.normalTS = half3(0, 0, 1);
    s.occlusion = 1;

    InputData d = (InputData)0;
    d.positionWS = input.positionWS;
    d.positionCS = input.positionCS;
    d.normalWS = normalWS;
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    d.bakedGI = SampleSHPixel(input.vertexSH, normalWS);
    d.shadowMask = half4(1, 1, 1, 1);

    half4 color = UniversalFragmentPBR(d, s);
    // Painted look: warm on the lit side, cool in shade; fabric cells (smoothness <= 0.06) wrap further.
    Light mainLight = GetMainLight();
    half wrap = cell.a <= 0.06h ? 0.35h : 0.15h;
    half lit = saturate((dot(normalWS, mainLight.direction) + wrap) / (1 + wrap));
    color.rgb *= lerp(half3(0.94h, 0.97h, 1.04h), half3(1.03h, 1.00h, 0.95h), lit);
    outColor = half4(color.rgb, 1);
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}
#endif
#endif
