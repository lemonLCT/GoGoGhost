Shader "Custom/VegetationLeaves02"
{
    Properties
    {
        [Toggle(_HIDESIDES_ON)] _HideSides("Hide Sides", Float) = 0
        _HidePower("Hide Power", Float) = 2.5
        _Cutoff("Mask Clip Value", Float) = 0.5
        [Header(Main Maps)][Space(10)]_MainColor("Main Color", Color) = (1,1,1,0)
        _Diffuse("Diffuse", 2D) = "white" {}
        [Space(10)][Header(Gradient Parameters)][Space(10)]_GradientColor("Gradient Color", Color) = (1,1,1,0)
        _GradientFalloff("Gradient Falloff", Range(0, 2)) = 2
        _GradientPosition("Gradient Position", Range(0, 1)) = 0.5
        [Toggle(_INVERTGRADIENT_ON)] _InvertGradient("Invert Gradient", Float) = 0
        [Space(10)][Header(Color Variation)][Space(10)]_ColorVariation("Color Variation", Color) = (1,0,0,0)
        _ColorVariationPower("Color Variation Power", Range(0, 1)) = 1
        _ColorVariationNoise("Color Variation Noise", 2D) = "white" {}
        _NoiseScale("Noise Scale", Float) = 0.5
        [Space(10)][Header(Multipliers)][Space(10)]_WindMultiplier("BaseWind Multiplier", Float) = 0
        _MicroWindMultiplier("MicroWind Multiplier", Float) = 1
        [Space(10)][KeywordEnum(R,G,B,A)] _BaseWindChannel("Base Wind Channel", Float) = 2
        [KeywordEnum(R,G,B,A)] _MicroWindChannel("Micro Wind Channel", Float) = 0
        [Space(10)]_WindTrunkPosition("Wind Trunk Position", Float) = 0
        _WindTrunkContrast("Wind Trunk Contrast", Float) = 10
        [Toggle(_WINDDEBUGVIEW_ON)] _WindDebugView("WindDebugView", Float) = 0
        [Toggle(_SEEVERTEXCOLOR_ON)] _SeeVertexColor("See Vertex Color", Float) = 0
        [Header(Translucency)]
        _Translucency("Strength", Range(0, 50)) = 1
        _TransNormalDistortion("Normal Distortion", Range(0, 1)) = 0.1
        _TransScattering("Scaterring Falloff", Range(1, 50)) = 2
        _TransDirect("Direct", Range(0, 1)) = 1
        _TransAmbient("Ambient", Range(0, 1)) = 0.2
        _TransShadow("Shadow", Range(0, 1)) = 0.9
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

            TEXTURE2D(_Diffuse);
            SAMPLER(sampler_Diffuse);
            TEXTURE2D(_ColorVariationNoise);
            SAMPLER(sampler_ColorVariationNoise);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainColor;
                float4 _Diffuse_ST;
                float4 _GradientColor;
                float4 _ColorVariation;
                float4 _ColorVariationNoise_ST;
                float _HideSides;
                float _HidePower;
                float _Cutoff;
                float _GradientFalloff;
                float _GradientPosition;
                float _InvertGradient;
                float _ColorVariationPower;
                float _NoiseScale;
                float _WindMultiplier;
                float _MicroWindMultiplier;
                float _BaseWindChannel;
                float _MicroWindChannel;
                float _WindTrunkPosition;
                float _WindTrunkContrast;
                float _WindDebugView;
                float _SeeVertexColor;
                float _Translucency;
                float _TransNormalDistortion;
                float _TransScattering;
                float _TransDirect;
                float _TransAmbient;
                float _TransShadow;
            CBUFFER_END

            float WindSpeed;
            float WindPower;
            float WindBurstsSpeed;
            float WindBurstsScale;
            float WindBurstsPower;
            float MicroFrequency;
            float MicroSpeed;
            float MicroPower;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float VertexChannel(float4 color, float channel)
            {
                if (channel < 0.5) return color.r;
                if (channel < 1.5) return color.g;
                if (channel < 2.5) return color.b;
                return color.a;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float baseMask = VertexChannel(input.color, _BaseWindChannel);
                float microMask = VertexChannel(input.color, _MicroWindChannel);
                float baseWind = sin(_Time.y * max(WindSpeed, 0.1) + positionWS.x * 0.19 + positionWS.z * 0.11);
                float microWind = sin(_Time.y * max(MicroSpeed, 0.1) + positionWS.x * max(MicroFrequency, 0.1));
                positionWS.xz += float2(baseWind, baseWind * 0.35) * WindPower * _WindMultiplier * baseMask * 0.04;
                positionWS.xyz += normalize(float3(1.0, 0.25, 0.2)) * microWind * MicroPower * _MicroWindMultiplier * microMask * 0.02;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv * _Diffuse_ST.xy + _Diffuse_ST.zw;
                float4 tex = SAMPLE_TEXTURE2D(_Diffuse, sampler_Diffuse, uv);
                clip(tex.a - _Cutoff);

                float3 normalWS = normalize(input.normalWS) * (isFrontFace ? 1.0 : -1.0);
                float vertical = saturate((input.positionWS.y * 0.15) + _GradientPosition);
                vertical = pow(vertical, max(_GradientFalloff, 0.001));
                vertical = lerp(vertical, 1.0 - vertical, saturate(_InvertGradient));

                float2 noiseUV = input.positionWS.xz * max(_NoiseScale, 0.001) * 0.05;
                float noise = SAMPLE_TEXTURE2D(_ColorVariationNoise, sampler_ColorVariationNoise, noiseUV).r;
                float3 tint = lerp(_MainColor.rgb, _GradientColor.rgb, vertical);
                tint = lerp(tint, _ColorVariation.rgb, noise * _ColorVariationPower);
                float3 albedo = tex.rgb * tint;

                Light mainLight = GetMainLight();
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float backLight = pow(saturate(dot(-normalWS, mainLight.direction)), max(_TransScattering, 1.0));
                float3 ambient = SampleSH(normalWS) * (1.0 + _TransAmbient * 0.5);
                float3 color = albedo * (ambient + mainLight.color * ndl);
                color += albedo * mainLight.color * backLight * _Translucency * 0.08 * _TransDirect;

                if (_HideSides > 0.5)
                {
                    float hide = pow(saturate(abs(dot(normalize(GetWorldSpaceViewDir(input.positionWS)), normalWS))), max(_HidePower, 0.001));
                    color *= lerp(0.35, 1.0, hide);
                }

                if (_SeeVertexColor > 0.5)
                {
                    color = input.color.rgb;
                }

                if (_WindDebugView > 0.5)
                {
                    color = float3(VertexChannel(input.color, _BaseWindChannel), VertexChannel(input.color, _MicroWindChannel), 0.0);
                }

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
