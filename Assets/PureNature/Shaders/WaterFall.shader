Shader "Custom/WaterFall"
{
    Properties
    {
        [Space(10)][Header(Main Parameters)][Space(10)]_NormalMap("Normal Map", 2D) = "bump" {}
        _NormalPower("Normal Power", Range(0, 1)) = 1
        _RefractionPower("Refraction Power", Range(0, 5)) = 1
        _NormalScale("Normal Scale", Float) = 1
        _NormalSpeed("Normal Speed", Float) = 1
        [Space(10)][Header(Foam)][Space(10)]_FoamMask("Foam Mask", 2D) = "white" {}
        _FoamNormal("Foam Normal Map", 2D) = "bump" {}
        _DepthColor("Depth Color (RGBA)", Color) = (0, 0.6810271, 0.6886792, 1)
        _FoamPower("Foam Power", Range(0, 1)) = 0
        _DepthColor1("Foam Color", Color) = (0, 0.6810271, 0.6886792, 1)
        _FoamScale("Foam Scale", Float) = 1
        _FoamSpeed("Foam Speed", Float) = 1
        [Space(10)][Header(Metallic Smoothness)][Space(10)]_MetallicPower("Metallic Power", Range(0, 1)) = 1
        _SmoothnessPower("Smoothness Power", Range(0, 1)) = 1
        _Fade("Fade", Float) = -0.03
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
                float4 _DepthColor;
                float4 _DepthColor1;
                float _NormalPower;
                float _RefractionPower;
                float _NormalScale;
                float _NormalSpeed;
                float _FoamPower;
                float _FoamScale;
                float _FoamSpeed;
                float _MetallicPower;
                float _SmoothnessPower;
                float _Fade;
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
                float3 tangentWS : TEXCOORD2;
                float tangentSign : TEXCOORD3;
                float2 uv : TEXCOORD4;
                float4 color : TEXCOORD5;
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

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.tangentSign = input.tangentOS.w;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float time = _Time.y;
                float2 baseUV = input.uv * max(_NormalScale, 0.001);
                float normalSpeed = _NormalSpeed * 0.1;
                float2 normalUvA = baseUV + float2(0.02, normalSpeed) * time;
                float2 normalUvB = baseUV + float2(-0.02, normalSpeed * 0.7) * time;

                float3 normalA = DecodeNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, normalUvA), _NormalPower);
                float3 normalB = DecodeNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, normalUvB), _NormalPower);
                float3 normalTS = normalize(float3(normalA.xy + normalB.xy, normalA.z * normalB.z));

                float3 normalWS = normalize(input.normalWS);
                float3 tangentWS = normalize(input.tangentWS);
                float3 bitangentWS = normalize(cross(normalWS, tangentWS) * input.tangentSign);
                normalWS = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);

                float foamSpeed = _FoamSpeed * 0.1;
                float2 foamUV = input.uv * max(_FoamScale, 0.001);
                float foamA = SAMPLE_TEXTURE2D(_FoamMask, sampler_FoamMask, foamUV + float2(0.02, foamSpeed) * time).r;
                float foamB = SAMPLE_TEXTURE2D(_FoamMask, sampler_FoamMask, foamUV + float2(-0.02, foamSpeed * 0.7) * time).r;
                float vertexFoam = 1.0 - saturate(input.color.r);
                float foam = saturate(foamA * foamB + vertexFoam * 0.4);
                float foamWidth = max(_FoamPower, 0.12);
                foam = saturate((foam - (1.0 - foamWidth)) / foamWidth);

                Light mainLight = GetMainLight();
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 2.0);

                float3 baseColor = lerp(_DepthColor.rgb, _DepthColor1.rgb, foam);
                baseColor = lerp(baseColor, _DepthColor.rgb + fresnel * 0.2, saturate(_RefractionPower * 0.08));

                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float specular = pow(saturate(dot(normalWS, halfDir)), lerp(16.0, 96.0, saturate(_SmoothnessPower)));
                float3 litColor = baseColor * (0.5 + 0.5 * ndl * mainLight.color) + specular * mainLight.color * _SmoothnessPower;

                float alpha = saturate(0.58 + foam * 0.35 + fresnel * 0.18 + _Fade);
                return float4(saturate(litColor), alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
