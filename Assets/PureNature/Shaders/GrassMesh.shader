Shader "Custom/GrassMesh"
{
    Properties
    {
        _Cutoff("Mask Clip Value", Float) = 0.29
        [Space(10)]_Color01("Color 01", Color) = (1,0.3215686,0,1)
        _Color02("Color 02", Color) = (1,0.3215686,0,1)
        [Space(10)]_MainTex("Texture", 2D) = "white" {}
        _ColorVariationPower("Color Variation Power", Range(0, 1)) = 1
        [Space(10)]_Noise("Noise", 2D) = "white" {}
        _NoiseTiling("Noise Tiling", Float) = 1.09
        [Space(30)][Toggle(_WINDDEBUGVIEW_ON)] _WindDebugView("WindDebugView", Float) = 0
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
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color01;
                float4 _Color02;
                float4 _MainTex_ST;
                float4 _Noise_ST;
                float _Cutoff;
                float _ColorVariationPower;
                float _NoiseTiling;
                float _WindDebugView;
            CBUFFER_END

            float MicroSpeed;
            float MicroFrequency;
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

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float wind = sin(_Time.y * max(MicroSpeed, 0.1) + positionWS.x * max(MicroFrequency, 0.1) + positionWS.z * 0.37);
                positionWS.xz += float2(wind, wind * 0.25) * MicroPower * input.uv.y * input.color.r * 0.06;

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

                float noise = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, input.positionWS.xz * _NoiseTiling * 0.05).r;
                float3 albedo = tex.rgb * lerp(_Color01.rgb, _Color02.rgb, noise * _ColorVariationPower);
                float3 normalWS = normalize(input.normalWS) * (isFrontFace ? 1.0 : -1.0);

                Light mainLight = GetMainLight();
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float3 color = albedo * (SampleSH(normalWS) + mainLight.color * (0.35 + 0.65 * ndl));

                if (_WindDebugView > 0.5)
                {
                    color = float3(input.color.r, input.uv.y, 0.0);
                }

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
