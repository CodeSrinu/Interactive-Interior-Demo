#ifndef LPT_LIT_PASSES_INCLUDED
#define LPT_LIT_PASSES_INCLUDED

// Vertex/fragment functions for every LowPolyToolkit/Lit pass. Include after LPT_LitInput.hlsl.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#if defined(LPT_META_PASS)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl" // Varyings, UniversalVertexMeta
#endif
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif
#if defined(LPT_MOTION_VECTORS_PASS)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl" // CalcNdcMotionVectorFromCsPositions
#endif

///////////////////////////////////////////////////////////////////////////////
// Shared vertex helpers
///////////////////////////////////////////////////////////////////////////////

// Per-frame inputs are parameters so the MotionVectors pass rebuilds last frame's position with the same chain.
float3 LPT_LitPositionWS(float3 positionOS, float4x4 objectToWorld, float time)
{
    float3 positionWS = mul(objectToWorld, float4(positionOS, 1.0)).xyz;
#if defined(_LPT_WIND)
    positionWS = LPT_ApplyWindAtTime(positionWS, positionOS, _WindWeight, _WindHeight, time);
#endif
    return positionWS;
}

float4 LPT_LitPositionCS(float3 positionWS, float4x4 viewProjection)
{
    float4 positionCS = mul(viewProjection, float4(positionWS, 1.0));
#if defined(_LPT_PSX)
    positionCS = LPT_PSXSnap(positionCS, _PSXResolution);
#endif
    return positionCS;
}

float3 LPT_LitPositionWS(float3 positionOS) { return LPT_LitPositionWS(positionOS, GetObjectToWorldMatrix(), _Time.y); }
float4 LPT_LitPositionCS(float3 positionWS) { return LPT_LitPositionCS(positionWS, GetWorldToHClipMatrix()); }

#if defined(_LPT_PSX)
    // Affine UVs: interpolate uv * w and w perspective-correct, divide per pixel.
    #define LPT_UV_VARYINGS(uvIndex, affineIndex) float2 uv : TEXCOORD##uvIndex; float3 affineUV : TEXCOORD##affineIndex;
    #define LPT_TRANSFER_UV(output, texcoord) output.uv = TRANSFORM_TEX(texcoord, _BaseMap); output.affineUV = float3(output.uv * output.positionCS.w, output.positionCS.w)
    #define LPT_FRAGMENT_UV(input) lerp(input.uv, input.affineUV.xy / input.affineUV.z, _PSXAffine)
#else
    #define LPT_UV_VARYINGS(uvIndex, affineIndex) float2 uv : TEXCOORD##uvIndex;
    #define LPT_TRANSFER_UV(output, texcoord) output.uv = TRANSFORM_TEX(texcoord, _BaseMap)
    #define LPT_FRAGMENT_UV(input) input.uv
#endif

///////////////////////////////////////////////////////////////////////////////
// UniversalForwardOnly
///////////////////////////////////////////////////////////////////////////////

struct LPTForwardAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 texcoord : TEXCOORD0;
    float2 staticLightmapUV : TEXCOORD1;
    float2 dynamicLightmapUV : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct LPTForwardVaryings
{
    LPT_UV_VARYINGS(0, 3)
    float3 positionWS : TEXCOORD1;
    half3 normalWS : TEXCOORD2;
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half4 fogFactorAndVertexLight : TEXCOORD5; // x: fogFactor, yzw: vertex light
#else
    half fogFactor : TEXCOORD5;
#endif
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD6;
#endif
    DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 7);
#ifdef DYNAMICLIGHTMAP_ON
    float2 dynamicLightmapUV : TEXCOORD8;
#endif
#ifdef USE_APV_PROBE_OCCLUSION
    float4 probeOcclusion : TEXCOORD9;
#endif
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

LPTForwardVaryings LPTForwardVertex(LPTForwardAttributes input)
{
    LPTForwardVaryings output = (LPTForwardVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs vertexInput = (VertexPositionInputs)0; // GetShadowCoord reads positionWS / positionCS only
    vertexInput.positionWS = LPT_LitPositionWS(input.positionOS.xyz);
    vertexInput.positionCS = LPT_LitPositionCS(vertexInput.positionWS);
    half3 normalWS = NormalizeNormalPerVertex(TransformObjectToWorldNormal(input.normalOS));

    output.positionWS = vertexInput.positionWS;
    output.positionCS = vertexInput.positionCS;
    output.normalWS = normalWS;
    LPT_TRANSFER_UV(output, input.texcoord);

#if defined(_FOG_FRAGMENT)
    half fogFactor = 0;
#else
    half fogFactor = ComputeFogFactor(output.positionCS.z);
#endif

    OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
#ifdef DYNAMICLIGHTMAP_ON
    output.dynamicLightmapUV = input.dynamicLightmapUV.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
#endif
    OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, output.probeOcclusion);

#ifdef _ADDITIONAL_LIGHTS_VERTEX
    output.fogFactorAndVertexLight = half4(fogFactor, VertexLighting(vertexInput.positionWS, normalWS));
#else
    output.fogFactor = fogFactor;
#endif

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(vertexInput);
#endif
    return output;
}

void LPTForwardFragment(
    LPTForwardVaryings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    float2 uv = LPT_FRAGMENT_UV(input);
    // Same texture and uv as LPT_SamplePalette: the compiler merges the two fetches.
    half alpha = Alpha(SampleAlbedoAlpha(uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

#if defined(_LPT_FLAT_SHADING)
    half3 normalWS = LPT_FlatNormalWS(input.positionWS);
#else
    half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
#endif

    half3 albedo = LPT_SamplePalette(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), uv) * _BaseColor.rgb;
    half smoothness = _Smoothness;
    LPT_ApplySnowWet(albedo, smoothness, normalWS, _SnowMask, _SnowThreshold, _WetMask);

    SurfaceData surfaceData = (SurfaceData)0;
    surfaceData.albedo = albedo;
    surfaceData.alpha = alpha;
    surfaceData.specular = smoothness * smoothness; // matte stays matte, wet gets a tight highlight
    surfaceData.smoothness = smoothness;
    surfaceData.normalTS = half3(0, 0, 1);
    surfaceData.occlusion = 1;

    InputData inputData = (InputData)0;
    inputData.positionWS = input.positionWS;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    inputData.shadowCoord = input.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
#else
    inputData.shadowCoord = float4(0, 0, 0, 0);
#endif
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    inputData.fogCoord = InitializeInputDataFog(float4(inputData.positionWS, 1.0), input.fogFactorAndVertexLight.x);
    inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
#else
    inputData.fogCoord = InitializeInputDataFog(float4(inputData.positionWS, 1.0), input.fogFactor);
#endif
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

#if defined(_SCREEN_SPACE_IRRADIANCE)
    inputData.bakedGI = SAMPLE_GI(_ScreenSpaceIrradiance, input.positionCS.xy, inputData.normalWS);
#elif defined(DYNAMICLIGHTMAP_ON)
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.dynamicLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
#elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
    inputData.bakedGI = SAMPLE_GI(input.vertexSH,
        GetAbsolutePositionWS(inputData.positionWS),
        inputData.normalWS,
        inputData.viewDirectionWS,
        input.positionCS.xy,
        input.probeOcclusion,
        inputData.shadowMask);
#else
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
#endif

    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
    outColor = half4(MixFog(color.rgb, inputData.fogCoord), 1); // opaque only

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

///////////////////////////////////////////////////////////////////////////////
// ShadowCaster, DepthOnly, DepthNormalsOnly
///////////////////////////////////////////////////////////////////////////////

// Set by URP ShadowUtils for shadow normal bias.
float3 _LightDirection;
float3 _LightPosition;

struct LPTDepthAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 texcoord : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct LPTDepthVaryings
{
    float4 positionCS : SV_POSITION;
#if defined(_ALPHATEST_ON)
    LPT_UV_VARYINGS(0, 1)
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

struct LPTDepthNormalsVaryings
{
    float4 positionCS : SV_POSITION;
#if defined(_ALPHATEST_ON)
    LPT_UV_VARYINGS(0, 1)
#endif
    float3 positionWS : TEXCOORD2;
    half3 normalWS : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

LPTDepthVaryings LPTShadowVertex(LPTDepthAttributes input)
{
    LPTDepthVaryings output = (LPTDepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 positionWS = LPT_LitPositionWS(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif
    // No PSX snap here: its grid is the camera screen, not the shadow map.
    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
#if defined(_ALPHATEST_ON)
    LPT_TRANSFER_UV(output, input.texcoord);
#endif
    return output;
}

LPTDepthVaryings LPTDepthOnlyVertex(LPTDepthAttributes input)
{
    LPTDepthVaryings output = (LPTDepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.positionCS = LPT_LitPositionCS(LPT_LitPositionWS(input.positionOS.xyz));
#if defined(_ALPHATEST_ON)
    LPT_TRANSFER_UV(output, input.texcoord);
#endif
    return output;
}

void LPTDepthClip(LPTDepthVaryings input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
#if defined(_ALPHATEST_ON)
    Alpha(SampleAlbedoAlpha(LPT_FRAGMENT_UV(input), TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);
#endif
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif
}

half4 LPTShadowFragment(LPTDepthVaryings input) : SV_TARGET
{
    LPTDepthClip(input);
    return 0;
}

half LPTDepthOnlyFragment(LPTDepthVaryings input) : SV_TARGET
{
    LPTDepthClip(input);
    return input.positionCS.z;
}

LPTDepthNormalsVaryings LPTDepthNormalsVertex(LPTDepthAttributes input)
{
    LPTDepthNormalsVaryings output = (LPTDepthNormalsVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.positionWS = LPT_LitPositionWS(input.positionOS.xyz);
    output.positionCS = LPT_LitPositionCS(output.positionWS);
    output.normalWS = NormalizeNormalPerVertex(TransformObjectToWorldNormal(input.normalOS));
#if defined(_ALPHATEST_ON)
    LPT_TRANSFER_UV(output, input.texcoord);
#endif
    return output;
}

void LPTDepthNormalsFragment(
    LPTDepthNormalsVaryings input
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
#if defined(_ALPHATEST_ON)
    Alpha(SampleAlbedoAlpha(LPT_FRAGMENT_UV(input), TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);
#endif
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif

#if defined(_LPT_FLAT_SHADING)
    float3 normalWS = LPT_FlatNormalWS(input.positionWS);
#else
    float3 normalWS = normalize(input.normalWS);
#endif

#if defined(_GBUFFER_NORMALS_OCT)
    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);           // [-1, 1], fp32 on some platforms
    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);   // [0, 1]
    outNormalWS = half4(PackFloat2To888(remappedOctNormalWS), 0.0);
#else
    outNormalWS = half4(normalWS, 0.0);
#endif

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

///////////////////////////////////////////////////////////////////////////////
// MotionVectors (URP ObjectMotionVectors.hlsl, with wind and PSX applied to both frames)
///////////////////////////////////////////////////////////////////////////////

#if defined(LPT_MOTION_VECTORS_PASS)
struct LPTMotionVectorsAttributes
{
    float4 positionOS : POSITION;
    float2 texcoord : TEXCOORD0;
    float3 positionOld : TEXCOORD4; // last frame's object-space position, filled for skinned meshes
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct LPTMotionVectorsVaryings
{
    float4 positionCS : SV_POSITION;
    float4 positionCSNoJitter : POSITION_CS_NO_JITTER;
    float4 previousPositionCSNoJitter : PREV_POSITION_CS_NO_JITTER;
#if defined(_ALPHATEST_ON)
    LPT_UV_VARYINGS(0, 1)
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

LPTMotionVectorsVaryings LPTMotionVectorsVertex(LPTMotionVectorsAttributes input)
{
    LPTMotionVectorsVaryings output = (LPTMotionVectorsVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = LPT_LitPositionWS(input.positionOS.xyz);
    output.positionCS = LPT_LitPositionCS(positionWS); // jittered: matches the depth prepass
    output.positionCSNoJitter = LPT_LitPositionCS(positionWS, _NonJitteredViewProjMatrix);

    float3 previousPositionOS = (unity_MotionVectorsParams.x == 1) ? input.positionOld : input.positionOS.xyz;
    float3 previousPositionWS = LPT_LitPositionWS(previousPositionOS, UNITY_PREV_MATRIX_M, _LastTimeParameters.x);
    output.previousPositionCSNoJitter = LPT_LitPositionCS(previousPositionWS, _PrevViewProjMatrix);

#if defined(_ALPHATEST_ON)
    LPT_TRANSFER_UV(output, input.texcoord);
#endif
    return output;
}

float4 LPTMotionVectorsFragment(LPTMotionVectorsVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
#if defined(_ALPHATEST_ON)
    Alpha(SampleAlbedoAlpha(LPT_FRAGMENT_UV(input), TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);
#endif
#if defined(LOD_FADE_CROSSFADE)
    LODFadeCrossFade(input.positionCS);
#endif
    // Returns zero when unity_MotionVectorsParams.y forces no motion.
    return float4(CalcNdcMotionVectorFromCsPositions(input.positionCSNoJitter, input.previousPositionCSNoJitter), 0, 0);
}
#endif

///////////////////////////////////////////////////////////////////////////////
// Meta (lightmap baking; vertex is URP's UniversalVertexMeta, lightmap-UV space, so no wind/PSX)
///////////////////////////////////////////////////////////////////////////////

#if defined(LPT_META_PASS)
half4 LPTMetaFragment(Varyings input) : SV_Target
{
    MetaInput metaInput = (MetaInput)0;
    metaInput.Albedo = LPT_SamplePalette(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), input.uv) * _BaseColor.rgb;
    return UniversalFragmentMeta(input, metaInput);
}
#endif

#endif
