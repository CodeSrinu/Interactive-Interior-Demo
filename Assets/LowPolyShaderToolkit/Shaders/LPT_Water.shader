// Low Poly Toolkit water: two vertex sine waves, flat-shaded facets, depth tint and foam, sun glint.
// Transparent single forward pass. Without _LPT_WATER_DEPTH the camera depth texture is never referenced.
Shader "LowPolyToolkit/Water"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.35, 0.85, 0.85, 0.6)
        _DeepColor("Deep Color", Color) = (0.05, 0.3, 0.55, 0.95)
        _DepthDistance("Depth Distance (m)", Float) = 3
        _FoamColor("Foam Color", Color) = (1, 1, 1, 1)
        _FoamDistance("Foam Distance (m)", Float) = 0.4
        _WaveAmplitude("Wave Amplitude (m)", Float) = 0.15
        _WaveLength("Wave Length (m)", Float) = 4
        _WaveSpeed("Wave Speed", Float) = 1
        _WaveDirection("Wave Direction (XZ)", Vector) = (1, 0, 0.3, 0)
        _Specular("Specular", Range(0, 1)) = 0.6
        _Gloss("Gloss", Float) = 32
        _LightInfluence("Light Influence", Range(0, 1)) = 1
        [Toggle(_LPT_WATER_DEPTH)] _UseDepth("Use Depth Texture", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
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

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local_fragment _LPT_WATER_DEPTH
            #pragma multi_compile_fog

            #include "Include/LPT_Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl" // SampleSH
            #if defined(_LPT_WATER_DEPTH)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #endif

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float4 _WaveDirection;
                float _DepthDistance;
                float _FoamDistance;
                float _WaveAmplitude;
                float _WaveLength;
                float _WaveSpeed;
                half _Specular;
                half _Gloss;
                half _LightInfluence;
                float _UseDepth; // drives the _LPT_WATER_DEPTH toggle; read by the material inspector, not the shader
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
            };

            float LPT_Wave(float2 xz, float2 dir, float length, float amplitude)
            {
                float k = 6.2831853 / max(length, 1e-3);
                return sin(dot(xz, dir) * k + _Time.y * _WaveSpeed * k) * amplitude;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float2 d1 = normalize(_WaveDirection.xz + float2(1e-5, 0));
                float2 d2 = float2(d1.x * 0.5 - d1.y * 0.8660254, d1.x * 0.8660254 + d1.y * 0.5); // +60 degrees
                positionWS.y += LPT_Wave(positionWS.xz, d1, _WaveLength, _WaveAmplitude)
                              + LPT_Wave(positionWS.xz, d2, _WaveLength * 0.6, _WaveAmplitude * 0.5);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.eyeDepth = -TransformWorldToView(positionWS).z;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = _DeepColor;
            #if defined(_LPT_WATER_DEPTH)
                float rawDepth = SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS));
                float sceneDepth = unity_OrthoParams.w == 1.0 ? LinearDepthToEyeDepth(rawDepth) : LinearEyeDepth(rawDepth, _ZBufferParams);
                float depthDiff = max(sceneDepth - input.eyeDepth, 0); // water-to-floor distance along the view ray
                color = lerp(_ShallowColor, _DeepColor, (half)saturate(depthDiff / max(_DepthDistance, 1e-3)));
                half foam = (half)(1.0 - saturate(depthDiff / max(_FoamDistance, 1e-3)));
                color = lerp(color, half4(_FoamColor.rgb, 1), foam * _FoamColor.a);
            #endif

                // Tint by scene light so water darkens at night; _LightInfluence = 0 keeps it fully self-lit.
                half3 sceneLight = _MainLightColor.rgb * saturate((half)_MainLightPosition.y) + SampleSH(half3(0, 1, 0));
                color.rgb *= lerp(half(1), saturate(sceneLight), _LightInfluence);

                half3 normalWS = LPT_FlatNormalWS(input.positionWS);
                half3 viewDirWS = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 halfDir = normalize((half3)_MainLightPosition.xyz + viewDirWS); // directional main light only
                half glint = pow(saturate(dot(normalWS, halfDir)), _Gloss) * _Specular * step(_MainLightPosition.w, 0.5h);
                color.rgb += glint * (half3)_MainLightColor.rgb;
                color.a = saturate(color.a + glint); // keep the glint visible over translucent shallow water

                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
