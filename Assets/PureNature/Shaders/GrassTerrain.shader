Shader "Hidden/TerrainEngine/Details/WavingDoublePass"
{
    Properties
    {
        _WavingTint("WavingTint", Color) = (1,0.3215686,0,1)
        _MainTex("MainTex", 2D) = "white" {}
        _Cutoff("Mask Clip Value", Float) = 0.5
        _WaveAndDistance("WaveAndDistance", Vector) = (12,3.6,1,1)
        _ColorVariationPower("Color Variation Power", Range(0, 1)) = 1
        _NoiseScale("Noise Scale", Float) = 2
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _WavingTint;
                float4 _MainTex_ST;
                float4 _WaveAndDistance;
                float _Cutoff;
                float _ColorVariationPower;
                float _NoiseScale;
                float _WindDebugView;
            CBUFFER_END

            float MicroFrequency;
            float MicroSpeed;
            float MicroPower;
            float GrassRenderDist;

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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float sway = sin(_Time.y * max(MicroSpeed, 0.1) + positionWS.x * max(MicroFrequency, 0.1) + positionWS.z * 0.31);
                float3 offset = float3(sway, sway * 0.3, sway * 0.08) * _WaveAndDistance.xyz * MicroPower * input.color.a * 0.01;
                positionWS += offset;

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

                float2 uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                clip(tex.a - _Cutoff);

                float variation = Hash21(floor(input.positionWS.xz * max(_NoiseScale, 0.001))) * _ColorVariationPower;
                float3 albedo = tex.rgb * lerp(_WavingTint.rgb, _WavingTint.rgb * 1.25, variation);
                float3 normalWS = normalize(input.normalWS) * (isFrontFace ? 1.0 : -1.0);
                Light mainLight = GetMainLight();
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float3 color = albedo * (SampleSH(normalWS) + mainLight.color * (0.35 + 0.65 * ndl));

                if (_WindDebugView > 0.5)
                {
                    color = float3(input.color.a, input.uv.y, 0.0);
                }

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
