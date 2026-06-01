Shader "Custom/Water"
{
    Properties
    {
        _DistanceFade("Distance Fade", Float) = 1000
        _DistanceFadeOffset("Distance Fade Offset", Float) = 500
        [Space(10)][Header(Main Parameters)][Space(10)]_NormalMap("Normal", 2D) = "bump" {}
        _NormalPower("Normal Power", Range(0, 1)) = 1
        _RefractionPower("Refraction Power", Range(0, 5)) = 1
        _NormalScale("Normal Scale", Float) = 1
        _NormalSpeed("Normal Speed", Float) = 0.1
        _NormalDirection("Normal Direction", Vector) = (1, 0, -1, 0.2)
        [Space(10)][Header(Foam)][Space(10)]_FoamMask("Foam Mask", 2D) = "white" {}
        _FoamNormal("Foam Normal", 2D) = "bump" {}
        _FoamDistance("Foam Distance", Range(0, 100)) = 1
        _FoamPower("Foam Power", Range(0, 1)) = 1
        _FoamScale("Foam Scale", Float) = 1
        _FoamContrast("Foam Contrast", Float) = 0
        _FoamSpeed("Foam Speed", Float) = 0.1
        [Space(30)]_EdgesFade("Edges Fade", Float) = 0.1
        _DepthColor1("Shallow Color (RGBA)", Color) = (0, 0.6810271, 0.6886792, 1)
        _DepthColor("Depth Color (RGBA)", Color) = (0, 0.6810271, 0.6886792, 1)
        _Depth("Depth", Float) = 1
        [Space(30)]_CausticsColor("Caustics Color", Color) = (0.5404058, 0.8679245, 0.8414827, 1)
        _CausticsScale("Caustics Scale", Float) = 0.5
        _CausticsSpeed("Caustics Speed", Float) = 2
        _CousticOffset("Coustic Offset", Float) = 0
        [Space(10)][Header(Waves)][Space(10)]_WavesHeight("Waves Height", Float) = 25
        _WavesSpeed("Waves Speed", Float) = 5
        _WavesScale("Waves Scale", Float) = 10
        [Space(10)][Header(Tesselation)][Space(10)]_TesselationPower("Tesselation Power", Range(1, 64)) = 16
        _DistanceMin("Distance Min", Float) = 10
        _DistanceMax("Distance Max", Float) = 50
        [Space(10)][Header(Metallic Smoothness)][Space(10)]_MetallicPower("Metallic Power", Range(0, 1)) = 1
        _SmoothnessPower("Smoothness Power", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FoamMask);
            SAMPLER(sampler_FoamMask);
            TEXTURE2D(_FoamNormal);
            SAMPLER(sampler_FoamNormal);

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                float4 _FoamMask_ST;
                float4 _FoamNormal_ST;
                float4 _NormalDirection;
                float4 _DepthColor1;
                float4 _DepthColor;
                float4 _CausticsColor;
                float _DistanceFade;
                float _DistanceFadeOffset;
                float _NormalPower;
                float _RefractionPower;
                float _NormalScale;
                float _NormalSpeed;
                float _FoamDistance;
                float _FoamPower;
                float _FoamScale;
                float _FoamContrast;
                float _FoamSpeed;
                float _EdgesFade;
                float _Depth;
                float _CausticsScale;
                float _CausticsSpeed;
                float _CousticOffset;
                float _WavesHeight;
                float _WavesSpeed;
                float _WavesScale;
                float _TesselationPower;
                float _DistanceMin;
                float _DistanceMax;
                float _MetallicPower;
                float _SmoothnessPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 tangentWS : TEXCOORD2;
                float tangentSign : TEXCOORD3;
                float2 uv : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 DecodeNormal(float4 packedNormal, float scale)
            {
                float3 normalTS;
                #if defined(UNITY_NO_DXT5nm)
                    normalTS.xy = packedNormal.xy * 2.0 - 1.0;
                #else
                    normalTS.xy = packedNormal.wy * 2.0 - 1.0;
                #endif
                normalTS.xy *= scale;
                normalTS.z = sqrt(saturate(1.0 - dot(normalTS.xy, normalTS.xy)));
                return normalize(normalTS);
            }

            float WaveHeight(float3 positionWS)
            {
                float speed = _Time.y * _WavesSpeed;
                float scale = max(_WavesScale, 0.001) * 0.1;
                float waveA = sin((positionWS.x + speed) * scale);
                float waveB = cos((positionWS.z - speed * 0.7) * scale * 1.37);
                return (waveA + waveB) * 0.5 * _WavesHeight;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS += normalWS * WaveHeight(positionWS);

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = normalWS;
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.tangentSign = input.tangentOS.w;
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float time = _Time.y;
                float2 normalUV = input.positionWS.xz * (0.01 * max(_NormalScale, 0.001));
                float2 dirA = normalize(_NormalDirection.xy + float2(0.001, 0.0));
                float2 dirB = normalize(_NormalDirection.zw + float2(0.0, 0.001));
                float normalSpeed = _NormalSpeed * 0.02;
                float2 normalUvA = normalUV + dirA * time * normalSpeed;
                float2 normalUvB = normalUV * 1.23 + dirB * time * normalSpeed * 1.6;

                float3 normalA = DecodeNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, normalUvA), _NormalPower);
                float3 normalB = DecodeNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, normalUvB), _NormalPower);
                float3 normalTS = normalize(float3(normalA.xy + normalB.xy, normalA.z * normalB.z));

                float3 normalWS = normalize(input.normalWS);
                float3 tangentWS = normalize(input.tangentWS);
                float3 bitangentWS = normalize(cross(normalWS, tangentWS) * input.tangentSign);
                normalWS = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);

                float foamSpeed = _FoamSpeed * 0.03;
                float2 foamUV = input.positionWS.xz * (0.015 * max(_FoamScale, 0.001));
                float foamA = SAMPLE_TEXTURE2D(_FoamMask, sampler_FoamMask, foamUV + time * foamSpeed).r;
                float foamB = SAMPLE_TEXTURE2D(_FoamMask, sampler_FoamMask, foamUV * 1.31 - time * foamSpeed * 0.7).r;
                float foam = saturate(foamA * foamB);
                float foamWidth = max(_FoamPower, 0.08);
                foam = saturate((foam - (1.0 - foamWidth)) / foamWidth);
                foam = saturate((foam - 0.5) * (_FoamContrast + 1.0) + 0.5);

                Light mainLight = GetMainLight();
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 3.0);

                float3 baseColor = lerp(_DepthColor1.rgb, _DepthColor.rgb, saturate(fresnel + _RefractionPower * 0.08));
                float caustic = (sin((input.positionWS.x + input.positionWS.z) * _CausticsScale + time * _CausticsSpeed) + 1.0) * 0.5;
                baseColor = lerp(baseColor, _CausticsColor.rgb, caustic * 0.12);
                baseColor = lerp(baseColor, float3(1.0, 1.0, 1.0), foam);

                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float specular = pow(saturate(dot(normalWS, halfDir)), lerp(24.0, 128.0, saturate(_SmoothnessPower)));
                float3 litColor = baseColor * (0.45 + 0.55 * ndl * mainLight.color) + specular * mainLight.color * _SmoothnessPower;
                litColor += fresnel * 0.25;

                float alpha = lerp(0.48, 0.74, saturate(fresnel + foam * 0.5));
                return float4(saturate(litColor), alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
