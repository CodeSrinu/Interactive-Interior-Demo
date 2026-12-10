// Low Poly Toolkit gradient skybox: top/horizon/bottom colors, optional banding, crisp anti-aliased sun disc from the main light.
Shader "LowPolyToolkit/Skybox Gradient"
{
    Properties
    {
        _TopColor("Top Color", Color) = (0.25, 0.5, 0.9, 1)
        _HorizonColor("Horizon Color", Color) = (0.85, 0.9, 0.95, 1)
        _BottomColor("Bottom Color", Color) = (0.25, 0.3, 0.35, 1)
        _HorizonSharpness("Horizon Sharpness", Float) = 4
        _Bands("Bands (0 = smooth)", Float) = 0
        [HDR] _SunColor("Sun Color", Color) = (1, 0.95, 0.8, 1)
        _SunSize("Sun Size (radians)", Float) = 0.04
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "Queue" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _HorizonSharpness;
                half _Bands;
                half4 _SunColor;
                float _SunSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            half Quantize(half t)
            {
                half n = round(_Bands);
                return n <= 0 ? t : min(floor(t * n), n - 1) / max(n - 1, 1); // _Bands <= 0 stays smooth
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dir);
                half t = (half)pow(saturate(abs(dir.y)), rcp(max(_HorizonSharpness, 0.01h)));
                half3 sky = lerp(_HorizonColor.rgb, dir.y >= 0 ? _TopColor.rgb : _BottomColor.rgb, Quantize(t));

                // Directional main light only; no light leaves _MainLightPosition at 0 and the sun is skipped.
                float3 sunDir = _MainLightPosition.xyz;
                // URP leaves position (0,0,1,0) and black color when there is no main light.
                if (_MainLightPosition.w == 0 && dot(sunDir, sunDir) > 0.5 && dot(_MainLightColor.rgb, _MainLightColor.rgb) > 0)
                {
                    // Float math (cos(0.04) is lost in half); ~1.5 px smoothstep edge instead of a hard step.
                    float cosAngle = dot(dir, normalize(sunDir));
                    float cosSun = cos(_SunSize);
                    float aa = max(0.75 * fwidth(cosAngle), 1e-7);
                    half disc = (half)smoothstep(cosSun - aa, cosSun + aa, cosAngle);
                    sky = lerp(sky, _SunColor.rgb, disc * saturate(dir.y * 20));
                }
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
