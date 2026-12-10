// Transparent glass and placement ghost: tint from a palette cell, low alpha, fresnel rim. The ghost colour comes in
// through _GhostTint (MaterialPropertyBlock); its alpha is how far it replaces the tint.
Shader "CozyInteriors/Glass"
{
    Properties
    {
        _TintCell("Tint Cell", Range(0, 63)) = 40
        _Alpha("Alpha", Range(0, 1)) = 0.25
        _Fresnel("Fresnel", Range(0, 1)) = 0.15
        _GhostTint("Ghost Tint", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include "CI_SoftCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _TintCell;
                half _Alpha;
                half _Fresnel;
                half4 _GhostTint;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half3 tint : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(CIAttributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tint = lerp(CI_Palette(CI_CellUV(round(_TintCell))).rgb, _GhostTint.rgb, _GhostTint.a);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
            #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.positionCS); // display counter and pastry case fronts fade with their LOD1, no pop
            #endif
                half3 n = normalize(input.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half3 light = SampleSH(n) + sun.color * saturate(dot(n, sun.direction));
                half rim = _Fresnel * pow(1 - saturate(abs(dot(n, v))), 3);
                return half4(input.tint * light + rim, saturate(_Alpha + rim));
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
