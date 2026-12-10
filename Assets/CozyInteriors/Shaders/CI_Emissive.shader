// Unlit glow for bulbs, lamp shades and fire: palette cell A x lerp(off level, intensity, lamp level), so a shade reads as pale
// unlit fabric by day instead of a black hole; vertex G marks flame, which flickers.
// No ShadowCaster, so glowing parts never block their own lamp.
Shader "CozyInteriors/Emissive"
{
    Properties
    {
        _Intensity("Intensity", Range(0, 8)) = 2
        _OffLevel("Off Level", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #define CI_EMISSIVE
            #include "CI_SoftCommon.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(CIAttributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                // 0.75 to 1.15 from two sines at 3.3 and 5.7 Hz, phase per object so flames do not pulse together; at 0.9 to 1.1
                // the fire moved about 1% luma, too little to see at 1x
                float phase = dot(GetObjectToWorldMatrix()._m03_m13_m23, float3(12.9898, 7.233, 4.1414));
                float t = _Time.y * 6.2831853;
                half wave = (half)(0.6 * sin(3.3 * t + phase) + 0.4 * sin(5.7 * t + 1.7 * phase));
                half flicker = 1 + input.color.g * (0.2h * wave - 0.05h);
                // flames burn at 0.55 of the lamp intensity: at full they clipped to white at Night and the flicker never showed
                half lit = _Intensity * flicker * (1 - 0.45h * input.color.g);
                o.color = CI_Palette(input.uvCellA).rgb * lerp(_OffLevel, lit, (half)_CI_LampLevel);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
            #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.positionCS);
            #endif
                return half4(input.color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CIDepthVertex
            #pragma fragment CIDepthOnlyFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #define CI_EMISSIVE
            #include "CI_SoftCommon.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CIDepthVertex
            #pragma fragment CIDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #define CI_EMISSIVE
            #include "CI_SoftCommon.hlsl"
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
