Shader "Custom/StandardLayered"
{
    Properties
    {
        [HideInInspector] _EmissionColor("Emission Color", Color) = (1,1,1,1)
        [HideInInspector] _AlphaCutoff("Alpha Cutoff ", Range(0, 1)) = 0.5
        [Header(Mesh Maps)][Space(10)]_Color("Main Color", Color) = (1,1,1,1)
        _MainTex("Albedo", 2D) = "white" {}
        _BumpMap("Normal", 2D) = "gray" {}
        _NormalPower("Normal Power", Range(0, 1)) = 1
        _MetallicGlossMap("Metallic (R) Occlusion (G) Smoothness (A)", 2D) = "black" {}
        _MetallicPower("Metallic Power", Range(0, 1)) = 0
        _SmoothnessPower("Smoothness Power", Range(0, 1)) = 0
        _OcclusionPower("Occlusion Power", Range(0, 1)) = 0
        [Space(10)][Header(Second Maps)][Space(10)]_SecondAlbedo("Albedo", 2D) = "white" {}
        _DetailNormalMap1("Normal", 2D) = "bump" {}
        _SecondNormalPower("Normal Power", Range(0, 1)) = 1
        _DetailNormalMap2("Metallic (R) Occlusion (G) Smoothness (A)", 2D) = "bump" {}
        _Tiling2("Tiling", Float) = 1
        [Space(10)][Header(Layer)][Space(10)][Toggle]_UseVertexColor("Use Vertex Color", Float) = 0
        [KeywordEnum(R,G,B,A)] _VertexColorChannel("Vertex Color Channel", Float) = 2
        [Space(10)]_LayerPower("Layer Power", Range(0, 1)) = 0.5
        _LayerThreshold("Layer Threshold", Range(0, 50)) = 50
        _LayerPosition("Layer Position", Float) = 0
        _LayerContrast("Layer Contrast", Float) = 0
        [Space(10)][Toggle]_BlendNormals("Blend Normals", Float) = 1
        [Space(10)][Header(Layer Maps)][Space(10)]_2ndColor("Color", Color) = (1,1,1,1)
        _DetailAlbedoMap("Albedo", 2D) = "white" {}
        _DetailNormalMap("Normal", 2D) = "bump" {}
        _2ndNormalPower("Normal Power", Range(0, 1)) = 1
        _DetailMetallicGlossMap("Metallic (R) Occlusion (G) Smoothness (A)", 2D) = "black" {}
        _Tiling("Tiling", Float) = 1
        [Toggle(_SEEVERTEXCOLORS_ON)] _SeeVertexColors("See Vertex Colors", Float) = 0
        [HideInInspector] _texcoord("", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap);
            SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_SecondAlbedo);
            SAMPLER(sampler_SecondAlbedo);
            TEXTURE2D(_DetailAlbedoMap);
            SAMPLER(sampler_DetailAlbedoMap);
            TEXTURE2D(_DetailNormalMap);
            SAMPLER(sampler_DetailNormalMap);
            TEXTURE2D(_DetailMetallicGlossMap);
            SAMPLER(sampler_DetailMetallicGlossMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _EmissionColor;
                float4 _Color;
                float4 _MainTex_ST;
                float4 _BumpMap_ST;
                float4 _MetallicGlossMap_ST;
                float4 _SecondAlbedo_ST;
                float4 _DetailAlbedoMap_ST;
                float4 _DetailNormalMap_ST;
                float4 _DetailMetallicGlossMap_ST;
                float4 _2ndColor;
                float _AlphaCutoff;
                float _NormalPower;
                float _MetallicPower;
                float _SmoothnessPower;
                float _OcclusionPower;
                float _SecondNormalPower;
                float _Tiling2;
                float _UseVertexColor;
                float _VertexColorChannel;
                float _LayerPower;
                float _LayerThreshold;
                float _LayerPosition;
                float _LayerContrast;
                float _BlendNormals;
                float _2ndNormalPower;
                float _Tiling;
                float _SeeVertexColors;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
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

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv;
                float vertexLayer = VertexChannel(input.color, _VertexColorChannel);
                float heightLayer = saturate((input.positionWS.y - _LayerPosition) * max(_LayerContrast, 0.001) + 0.5);
                float layerMask = lerp(heightLayer, heightLayer * vertexLayer, saturate(_UseVertexColor));
                float width = max(1.0 / max(_LayerThreshold, 1.0), 0.001);
                float layer = smoothstep(saturate(_LayerPower) - width, saturate(_LayerPower) + width, layerMask);

                float4 baseSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color;
                float4 secondSample = SAMPLE_TEXTURE2D(_SecondAlbedo, sampler_SecondAlbedo, uv * _Tiling2);
                float4 detailSample = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, uv * _Tiling) * _2ndColor;
                float3 albedo = lerp(baseSample.rgb, secondSample.rgb * detailSample.rgb, layer);

                float3 normalA = DecodeNormalRGorAG(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv * _BumpMap_ST.xy + _BumpMap_ST.zw), _NormalPower);
                float3 normalB = DecodeNormalRGorAG(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, uv * _Tiling), _2ndNormalPower);
                float3 normalTS = normalize(lerp(normalA, normalB, layer * saturate(_BlendNormals)));
                float3 normalWS = normalize(input.normalWS);
                float3 tangentWS = normalize(input.tangentWS.xyz);
                float3 bitangentWS = normalize(cross(normalWS, tangentWS) * input.tangentWS.w);
                normalWS = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);

                float4 ormA = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv * _MetallicGlossMap_ST.xy + _MetallicGlossMap_ST.zw);
                float4 ormB = SAMPLE_TEXTURE2D(_DetailMetallicGlossMap, sampler_DetailMetallicGlossMap, uv * _Tiling);
                float metallic = lerp(ormA.r, ormB.r, layer) * _MetallicPower;
                float smoothness = lerp(ormA.a, ormB.a, layer) * _SmoothnessPower;
                float occlusion = lerp(1.0, lerp(ormA.g, ormB.g, layer), _OcclusionPower);

                Light mainLight = GetMainLight();
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float specular = pow(saturate(dot(normalWS, halfDir)), lerp(12.0, 96.0, smoothness)) * smoothness;
                float3 color = albedo * (SampleSH(normalWS) * occlusion + mainLight.color * ndl);
                color += mainLight.color * specular * (0.04 + metallic);
                color += _EmissionColor.rgb * 0.0;

                if (_SeeVertexColors > 0.5)
                {
                    color = input.color.rgb;
                }

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
