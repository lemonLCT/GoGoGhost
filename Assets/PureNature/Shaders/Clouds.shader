Shader "Custom/Clouds"
{
    Properties
    {
        _ViewDistance("View Distance", Float) = 5000
        _DirectionSpeed("Direction / Speed", Vector) = (20,5,10,-5)
        [Header(Main)][Space(10)]_Noise01("Noise 01", 2D) = "white" {}
        _Tiling01("Tiling", Float) = 0.02
        _Noise01Power("Power", Range(0, 1)) = 0.75
        [Space(30)]_Noise02("Noise 02", 2D) = "white" {}
        _Tiling02("Tiling", Float) = 0.03
        _Noise02Power("Power", Range(0, 1)) = 0.3
        [Space(10)][Header(Clouds)][Space(10)]_ScatteringColor("Color", Color) = (1,1,1,1)
        _Coverage("Coverage", Range(0, 1)) = 0.3
        _Softness("Softness", Range(0, 1)) = 0.25
        [Toggle(_USEFOG_ON)] _UseFog("Use Fog", Float) = 1
        [Space(10)][Header(Scattering)][Space(10)]_CloudsColor("Color", Color) = (0.1843137,0.3568628,0.4627451,1)
        [HideInInspector]_cloudsPosition("cloudsPosition", Float) = 1
        _ScatteringPower("Absorption", Range(0, 50)) = 10
        [HideInInspector]_cloudsHeight("cloudsHeight", Float) = 1
        [HideInInspector] __dirty("", Int) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "ForceNoShadowCasting" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            TEXTURE2D(_Noise01);
            SAMPLER(sampler_Noise01);
            TEXTURE2D(_Noise02);
            SAMPLER(sampler_Noise02);

            CBUFFER_START(UnityPerMaterial)
                float4 _DirectionSpeed;
                float4 _ScatteringColor;
                float4 _CloudsColor;
                float4 _Noise01_ST;
                float4 _Noise02_ST;
                float _ViewDistance;
                float _Tiling01;
                float _Noise01Power;
                float _Tiling02;
                float _Noise02Power;
                float _Coverage;
                float _Softness;
                float _UseFog;
                float _cloudsPosition;
                float _ScatteringPower;
                float _cloudsHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 worldUV = input.positionWS.xz;
                float2 uv1 = worldUV * (_Tiling01 / 10000.0) + _DirectionSpeed.xy * _Time.y * 0.001;
                float2 uv2 = worldUV * (_Tiling02 / 10000.0) + _DirectionSpeed.zw * _Time.y * 0.001;
                float noise1 = SAMPLE_TEXTURE2D(_Noise01, sampler_Noise01, uv1).r * _Noise01Power;
                float noise2 = SAMPLE_TEXTURE2D(_Noise02, sampler_Noise02, uv2).r;
                float noise = saturate(lerp(noise1, max(noise1, noise2), _Noise02Power));

                float height = max(_cloudsHeight, 0.001);
                float heightFade = 1.0 - pow(saturate(abs(_cloudsPosition - input.positionWS.y) / height), 1.0 - saturate(_Coverage));
                float coverageEdge = saturate(1.0 - _Coverage / 0.98);
                float cloud = saturate((noise * heightFade - coverageEdge) / max(1.0 - coverageEdge, 0.001));
                cloud = pow(cloud, max(_Softness, 0.001));

                float distanceFade = 1.0 - saturate(distance(GetCameraPositionWS(), input.positionWS) / max(_ViewDistance, 1.0));
                float alpha = saturate(cloud * distanceFade);

                float scatter = saturate(pow(alpha, 1.0 / max(_ScatteringPower, 0.001)));
                float3 color = lerp(_CloudsColor.rgb, _ScatteringColor.rgb, scatter);
                if (_UseFog > 0.5)
                {
                    color = MixFog(color, input.fogFactor);
                }

                return float4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
