// Low Poly Toolkit lit shader: palette texturing, flat shading, vertex wind, PSX snap, scene snow and wetness.
// Forward pass is UniversalForwardOnly so it renders in Forward, Forward+ and Deferred.
Shader "LowPolyToolkit/Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette Map", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [Toggle(_LPT_GLOBAL_PALETTE)] _UseGlobalPalette("Use Global Palette", Float) = 1
        [Toggle(_LPT_FLAT_SHADING)] _FlatShading("Flat Shading", Float) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.1

        _SnowMask("Snow Mask", Range(0, 1)) = 1
        _SnowThreshold("Snow Threshold", Range(0, 1)) = 0.5
        _WetMask("Wet Mask", Range(0, 1)) = 1

        [Toggle(_LPT_WIND)] _Wind("Wind", Float) = 0
        _WindWeight("Wind Weight", Range(0, 2)) = 1
        _WindHeight("Wind Height (m)", Float) = 2

        [Toggle(_LPT_PSX)] _PSX("PSX Vertex Snap", Float) = 0
        _PSXResolution("PSX Resolution", Float) = 160
        _PSXAffine("PSX Affine UV", Range(0, 1)) = 1

        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForwardOnly"
            }

            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex LPTForwardVertex
            #pragma fragment LPTForwardFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local_fragment _LPT_GLOBAL_PALETTE
            #pragma shader_feature_local_fragment _LPT_FLAT_SHADING
            #pragma shader_feature_local _LPT_WIND
            #pragma shader_feature_local _LPT_PSX
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            // -------------------------------------
            // Universal Pipeline keywords (from URP 17.6 SimpleLit ForwardLit)
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            //--------------------------------------
            // Defines
            #define _SPECULAR_COLOR 1 // Blinn-Phong highlight driven by _Smoothness / wetness

            // -------------------------------------
            // Includes
            #include "Include/LPT_LitInput.hlsl"
            #include "Include/LPT_LitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex LPTShadowVertex
            #pragma fragment LPTShadowFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _LPT_WIND

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // Directional vs punctual light shadows use different normal bias formulas
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            // -------------------------------------
            // Includes
            #include "Include/LPT_LitInput.hlsl"
            #include "Include/LPT_LitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            ZWrite On
            ColorMask R
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex LPTDepthOnlyVertex
            #pragma fragment LPTDepthOnlyFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _LPT_WIND
            #pragma shader_feature_local _LPT_PSX

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // -------------------------------------
            // Includes
            #include "Include/LPT_LitInput.hlsl"
            #include "Include/LPT_LitPasses.hlsl"
            ENDHLSL
        }

        // Normals for SSAO / decals in Forward, Forward+ and Deferred (forward-only material).
        Pass
        {
            Name "DepthNormalsOnly"
            Tags
            {
                "LightMode" = "DepthNormalsOnly"
            }

            ZWrite On
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex LPTDepthNormalsVertex
            #pragma fragment LPTDepthNormalsFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _LPT_WIND
            #pragma shader_feature_local _LPT_PSX
            #pragma shader_feature_local_fragment _LPT_FLAT_SHADING

            // -------------------------------------
            // Universal Pipeline keywords
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT // forward-only variant
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // -------------------------------------
            // Includes
            #include "Include/LPT_LitInput.hlsl"
            #include "Include/LPT_LitPasses.hlsl"
            ENDHLSL
        }

        // Per-object motion vectors (TAA, STP, motion blur) that include wind sway and PSX snapping.
        Pass
        {
            Name "MotionVectors"
            Tags
            {
                "LightMode" = "MotionVectors"
            }

            ColorMask RG
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            // -------------------------------------
            // Shader Stages
            #pragma vertex LPTMotionVectorsVertex
            #pragma fragment LPTMotionVectorsFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _LPT_WIND
            #pragma shader_feature_local _LPT_PSX

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // -------------------------------------
            // Other pragmas (from URP 17.6 ObjectMotionVectors.hlsl)
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"

            // -------------------------------------
            // Includes
            #define LPT_MOTION_VECTORS_PASS
            #include "Include/LPT_LitInput.hlsl"
            #include "Include/LPT_LitPasses.hlsl"
            ENDHLSL
        }

        // Lightmap baking only.
        Pass
        {
            Name "Meta"
            Tags
            {
                "LightMode" = "Meta"
            }

            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex UniversalVertexMeta
            #pragma fragment LPTMetaFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local_fragment _LPT_GLOBAL_PALETTE
            #pragma shader_feature EDITOR_VISUALIZATION

            // -------------------------------------
            // Includes
            #define LPT_META_PASS
            #include "Include/LPT_LitInput.hlsl"
            #include "Include/LPT_LitPasses.hlsl"
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
    CustomEditor "LowPolyToolkit.LitShaderGUI"
}
