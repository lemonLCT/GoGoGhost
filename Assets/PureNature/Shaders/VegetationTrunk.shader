Shader "Custom/VegetationTrunk"
{
    Properties
    {
        [Header(Main Maps)][Space(10)]_Color("Main Color", Color) = (1,1,1,1)
        _MainTex("Albedo", 2D) = "white" {}
        _BumpMap("Normal", 2D) = "bump" {}
        _NormalPower("Normal Power", Range(0, 1)) = 1
        _MetallicROcclusionGSmoothnessA("Metallic (R) Occlusion (G) Smoothness (A)", 2D) = "white" {}
        _MetallicPower("Metallic Power", Range(0, 1)) = 0.5
        _SmoothnessPower("Smoothness Power", Range(0, 1)) = 0.5
        _OcclusionPower("Occlusion Power", Range(0, 1)) = 1
        [Space(10)][Header(Deposit Maps)][Space(10)]_2ndColor("Color", Color) = (1,1,1,1)
        _DetailAlbedoMap("Albedo", 2D) = "white" {}
        _DetailNormalMap("Normal", 2D) = "bump" {}
        _2ndNormalPower("Normal Power", Range(0, 1)) = 1
        [Toggle]_BlendNormals("Blend Normals", Float) = 1
        _DetailMetallicGlossMap("Metallic (R) Occlusion (G) Smoothness (A)", 2D) = "black" {}
        _LayerMetallicPower("Layer Metallic Power", Range(0, 1)) = 0.5
        _LayerSmoothnessPower("Layer Smoothness Power", Range(0, 1)) = 0.5
        _LayerOcclusionPower("Layer Occlusion Power", Range(0, 1)) = 1
        _LayerMask("Layer Mask (R)", 2D) = "white" {}
        [Toggle(_INVERTMASK_ON)] _InvertMask("Invert Mask", Float) = 0
        [Space(10)][Header(Layer)][Space(10)][Toggle]_UseVertexColor("Use Vertex Color", Float) = 1
        [KeywordEnum(R,G,B,A)] _LayerChannel("Layer Channel", Float) = 1
        _LayerPower("Layer Power", Range(0, 1)) = 0.5
        _LayerThreshold("Layer Threshold", Range(0, 50)) = 50
        _LayerPosition("Layer Position", Float) = 0
        _LayerContrast("Layer Contrast", Float) = 0
        [Space(10)][Header(Wind)][Space(10)][KeywordEnum(R,G,B,A)] _BaseWindChannel("Base Wind Channel", Float) = 2
        _WindMultiplier("Wind Multiplier", Float) = 0
        _WindTrunkPosition("Wind Trunk Position", Float) = 0
        _WindTrunkContrast("Wind Trunk Contrast", Float) = 10
        [Space(10)][Header(Debug)][Space(10)][Toggle(_SEEVERTEXCOLOR_ON)] _SeeVertexColor("See Vertex Color", Float) = 0
        [KeywordEnum(RGBA,R,G,B,A)] _VertexColorChannel("Vertex Color Channel", Float) = 0
        [Toggle(_WINDDEBUGVIEW_ON)] _WindDebugView("WindDebugView", Float) = 0
        [HideInInspector] _texcoord("", 2D) = "white" {}
        [HideInInspector] __dirty("", Int) = 1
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
            TEXTURE2D(_MetallicROcclusionGSmoothnessA);
            SAMPLER(sampler_MetallicROcclusionGSmoothnessA);
            TEXTURE2D(_DetailAlbedoMap);
            SAMPLER(sampler_DetailAlbedoMap);
            TEXTURE2D(_DetailNormalMap);
            SAMPLER(sampler_DetailNormalMap);
            TEXTURE2D(_DetailMetallicGlossMap);
            SAMPLER(sampler_DetailMetallicGlossMap);
            TEXTURE2D(_LayerMask);
            SAMPLER(sampler_LayerMask);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _MainTex_ST;
                float4 _BumpMap_ST;
                float4 _MetallicROcclusionGSmoothnessA_ST;
                float4 _2ndColor;
                float4 _DetailAlbedoMap_ST;
                float4 _DetailNormalMap_ST;
                float4 _DetailMetallicGlossMap_ST;
                float4 _LayerMask_ST;
                float _NormalPower;
                float _MetallicPower;
                float _SmoothnessPower;
                float _OcclusionPower;
                float _2ndNormalPower;
                float _BlendNormals;
                float _LayerMetallicPower;
                float _LayerSmoothnessPower;
                float _LayerOcclusionPower;
                float _InvertMask;
                float _UseVertexColor;
                float _LayerChannel;
                float _LayerPower;
                float _LayerThreshold;
                float _LayerPosition;
                float _LayerContrast;
                float _BaseWindChannel;
                float _WindMultiplier;
                float _WindTrunkPosition;
                float _WindTrunkContrast;
                float _SeeVertexColor;
                float _VertexColorChannel;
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

            float LayerWeight(float4 color, float3 positionWS, float2 uv)
            {
                float mask = SAMPLE_TEXTURE2D(_LayerMask, sampler_LayerMask, uv * _LayerMask_ST.xy + _LayerMask_ST.zw).r;
                mask = lerp(mask, 1.0 - mask, saturate(_InvertMask));

                float vertexMask = VertexChannel(color, _LayerChannel);
                mask *= lerp(1.0, vertexMask, saturate(_UseVertexColor));

                float heightMask = saturate((positionWS.y - _LayerPosition) * max(_LayerContrast, 0.001) + 0.5);
                mask = lerp(mask, mask * heightMask, saturate(_LayerPower));

                float width = max(1.0 / max(_LayerThreshold, 1.0), 0.001);
                return smoothstep(saturate(_LayerPower) - width, saturate(_LayerPower) + width, mask);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float windMask = VertexChannel(input.color, _BaseWindChannel);
                float windStrength = _WindMultiplier * windMask * 0.03;
                float speed = _Time.y * max(WindSpeed, 0.1);
                float gust = sin(speed + positionWS.x * 0.17 + positionWS.z * 0.13);
                positionWS.xz += float2(gust, gust * 0.35) * WindPower * windStrength;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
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
                float2 mainUV = uv * _MainTex_ST.xy + _MainTex_ST.zw;
                float2 detailUV = uv * _DetailAlbedoMap_ST.xy + _DetailAlbedoMap_ST.zw;

                float layer = LayerWeight(input.color, input.positionWS, uv);
                float4 baseSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, mainUV) * _Color;
                float4 detailSample = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, detailUV) * _2ndColor;
                float3 albedo = lerp(baseSample.rgb, detailSample.rgb, layer);

                float3 normalA = DecodeNormalRGorAG(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv * _BumpMap_ST.xy + _BumpMap_ST.zw), _NormalPower);
                float3 normalB = DecodeNormalRGorAG(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, uv * _DetailNormalMap_ST.xy + _DetailNormalMap_ST.zw), _2ndNormalPower);
                float3 normalTS = normalize(lerp(normalA, normalB, layer * saturate(_BlendNormals)));

                float3 normalWS = normalize(input.normalWS);
                float3 tangentWS = normalize(input.tangentWS.xyz);
                float3 bitangentWS = normalize(cross(normalWS, tangentWS) * input.tangentWS.w);
                normalWS = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);

                float4 ormA = SAMPLE_TEXTURE2D(_MetallicROcclusionGSmoothnessA, sampler_MetallicROcclusionGSmoothnessA, uv * _MetallicROcclusionGSmoothnessA_ST.xy + _MetallicROcclusionGSmoothnessA_ST.zw);
                float4 ormB = SAMPLE_TEXTURE2D(_DetailMetallicGlossMap, sampler_DetailMetallicGlossMap, uv * _DetailMetallicGlossMap_ST.xy + _DetailMetallicGlossMap_ST.zw);
                float metallic = lerp(ormA.r * _MetallicPower, ormB.r * _LayerMetallicPower, layer);
                float smoothness = lerp(ormA.a * _SmoothnessPower, ormB.a * _LayerSmoothnessPower, layer);
                float occlusion = lerp(lerp(1.0, ormA.g, _OcclusionPower), lerp(1.0, ormB.g, _LayerOcclusionPower), layer);

                Light mainLight = GetMainLight();
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float specular = pow(saturate(dot(normalWS, halfDir)), lerp(12.0, 96.0, smoothness)) * smoothness;
                float3 ambient = SampleSH(normalWS) * occlusion;
                float3 color = albedo * (ambient + mainLight.color * ndl) + mainLight.color * specular * (0.04 + metallic);

                if (_SeeVertexColor > 0.5)
                {
                    if (_VertexColorChannel < 0.5) color = input.color.rgb;
                    else color = VertexChannel(input.color, _VertexColorChannel - 1.0).xxx;
                }

                if (_WindDebugView > 0.5)
                {
                    color = float3(VertexChannel(input.color, _BaseWindChannel), 0.0, 0.0);
                }

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
