// Low Poly Toolkit toon outline: inverted-hull pass, extruded in clip space for constant pixel width.
// Use as a second material on a single-submesh renderer. Extrusion normal = the vertex normal, or the UV3 normal written by SmoothNormalBaker when Baked Normals is on.
// UV3 is only declared with the keyword: a mesh without UV3 leaves that input unbound on Metal and the hull would slide in one direction.
Shader "LowPolyToolkit/Outline"
{
    Properties
    {
        _OutlineColor("Outline Color", Color) = (0.1, 0.08, 0.08, 1)
        _OutlineWidth("Outline Width (px)", Float) = 2
        [Toggle(_LPT_BAKED_NORMAL)] _BakedNormal("Baked Normals (UV3, see Bake Outline Normals)", Float) = 0
        [Toggle(_LPT_WIND)] _Wind("Wind", Float) = 0
        _WindWeight("Wind Weight", Range(0, 2)) = 1
        _WindHeight("Wind Height (m)", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Transparent-1" // after opaques: Depth Priming forces ZTest Equal on opaque queues, which would reject the hull
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 100

        Pass
        {
            Name "Outline"
            Tags
            {
                "LightMode" = "UniversalForwardOnly"
            }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local _LPT_WIND
            #pragma shader_feature_local _LPT_BAKED_NORMAL
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Include/LPT_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _Wind;
                float _BakedNormal;
                float _WindWeight;
                float _WindHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            #if defined(_LPT_BAKED_NORMAL)
                float3 smoothNormalOS : TEXCOORD3;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            #if defined(_LPT_WIND)
                positionWS = LPT_ApplyWind(positionWS, input.positionOS.xyz, _WindWeight, _WindHeight);
            #endif
                float4 positionCS = TransformWorldToHClip(positionWS);

                float3 normalOS = input.normalOS;
            #if defined(_LPT_BAKED_NORMAL)
                // Baked smooth normal when present (length > 0.001), else the vertex normal.
                normalOS = lerp(normalOS, input.smoothNormalOS, step(0.001, length(input.smoothNormalOS)));
            #endif
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                // Normalize in pixel space: clip-space x and y have different pixel scales on non-square screens.
                float2 dirPx = normalCS * _ScaledScreenParams.xy;
                float2 dir = dirPx * rsqrt(max(dot(dirPx, dirPx), 1e-8));

                positionCS.xy += dir * _OutlineWidth * 2.0 * positionCS.w / _ScaledScreenParams.xy;
                output.positionCS = positionCS;
                output.fogFactor = ComputeFogFactor(positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, input.fogFactor), _OutlineColor.a);
            }
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
