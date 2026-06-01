Shader "BK/Billboards"
{
    Properties
    {
        _Cutoff("Mask Clip Value", Float) = 0.5
        [Header(Main Maps)][Space(10)]_MainColor("Leaves Color", Color) = (1,1,1,0)
        _TrunkColor("Trunk Color", Color) = (0,0,0,0)
        _DetailColor("Detail Color", Color) = (1,1,1,1)
        _ColorID("Color ID", 2D) = "white" {}
        _Normal("Normal", 2D) = "bump" {}
        _NormalPower("Normal Power", Range(0, 1)) = 1
        [Space(10)][Header(Gradient Parameters)][Space(10)]_GradientColor("Gradient Color", Color) = (1,1,1,0)
        _GradientFalloff("Gradient Falloff", Range(0, 2)) = 2
        _GradientPosition("Gradient Position", Range(0, 1)) = 0.5
        [Toggle(_INVERTGRADIENT_ON)] _InvertGradient("Invert Gradient", Float) = 0
        [Space(10)][Header(Color Variation)][Space(10)]_ColorVariation("Color Variation", Color) = (1,0,0,0)
        _ColorVariationPower("Color Variation Power", Range(0, 1)) = 1
        _ColorVariationNoise("Color Variation Noise", 2D) = "white" {}
        _NoiseScale("Noise Scale", Float) = 0.5
        [Space(10)][Header(Wind)][Space(10)]_WindMultiplier("Wind Multiplier", Float) = 0
        [Toggle(_WINDDEBUGVIEW_ON)] _WindDebugView("WindDebugView", Float) = 0
        [HideInInspector] _texcoord("", 2D) = "white" {}
        [HideInInspector] __dirty("", Int) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            AlphaToMask On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_ColorID);
            SAMPLER(sampler_ColorID);
            TEXTURE2D(_Normal);
            SAMPLER(sampler_Normal);
            TEXTURE2D(_ColorVariationNoise);
            SAMPLER(sampler_ColorVariationNoise);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainColor;
                float4 _TrunkColor;
                float4 _DetailColor;
                float4 _ColorID_ST;
                float4 _Normal_ST;
                float4 _GradientColor;
                float4 _ColorVariation;
                float4 _ColorVariationNoise_ST;
                float _Cutoff;
                float _NormalPower;
                float _GradientFalloff;
                float _GradientPosition;
                float _InvertGradient;
                float _ColorVariationPower;
                float _NoiseScale;
                float _WindMultiplier;
                float _WindDebugView;
            CBUFFER_END

            float WindSpeed;
            float WindPower;
            float WindBurstsSpeed;
            float WindBurstsScale;
            float WindBurstsPower;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 DecodeNormalRGorAG(float4 packedNormal, float strength)
            {
                float3 normalTS;
                #if defined(UNITY_NO_DXT5nm)
                    normalTS.xy = packedNormal.xy * 2.0 - 1.0;
                #else
                    normalTS.xy = packedNormal.wy * 2.0 - 1.0;
                #endif
                normalTS.xy *= strength;
                normalTS.z = sqrt(saturate(1.0 - dot(normalTS.xy, normalTS.xy)));
                return normalize(normalTS);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 centerWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float sway = sin(_Time.y * max(WindSpeed, 0.1) + centerWS.x * 0.17 + centerWS.z * 0.11);
                positionWS.xz += float2(sway, sway * 0.35) * WindPower * _WindMultiplier * input.uv.y * 0.04;

                float3 viewDir = SafeNormalize(GetCameraPositionWS() - centerWS);
                float3 rightWS = SafeNormalize(cross(float3(0.0, 1.0, 0.0), viewDir));
                float3 upWS = float3(0.0, 1.0, 0.0);
                float3 localOffset = input.positionOS.xyz;
                float3 billboardWS = centerWS + rightWS * localOffset.x + upWS * localOffset.y;
                billboardWS.z += localOffset.z;
                positionWS = lerp(positionWS, billboardWS, 0.85);

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = -viewDir;
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv * _ColorID_ST.xy + _ColorID_ST.zw;
                float4 colorId = SAMPLE_TEXTURE2D(_ColorID, sampler_ColorID, uv);
                clip(colorId.a - _Cutoff);

                float trunkMask = saturate(colorId.r);
                float detailMask = saturate(colorId.b);
                float gradient = saturate(input.uv.y + _GradientPosition - 0.5);
                gradient = pow(gradient, max(_GradientFalloff, 0.001));
                gradient = lerp(gradient, 1.0 - gradient, saturate(_InvertGradient));
                float variation = SAMPLE_TEXTURE2D(_ColorVariationNoise, sampler_ColorVariationNoise, input.positionWS.xz * max(_NoiseScale, 0.001) * 0.05).r;

                float3 leafTint = lerp(_MainColor.rgb, _GradientColor.rgb, gradient);
                leafTint = lerp(leafTint, _ColorVariation.rgb, variation * _ColorVariationPower);
                float3 albedo = lerp(leafTint, _TrunkColor.rgb, trunkMask);
                albedo = lerp(albedo, albedo * _DetailColor.rgb, detailMask);
                albedo *= max(colorId.g, 0.35);

                float3 normalWS = normalize(input.normalWS) * (isFrontFace ? 1.0 : -1.0);
                Light mainLight = GetMainLight();
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float3 color = albedo * (SampleSH(normalWS) + mainLight.color * (0.35 + 0.65 * ndl));

                if (_WindDebugView > 0.5)
                {
                    color = float3(input.uv.y, _WindMultiplier, 0.0);
                }

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
