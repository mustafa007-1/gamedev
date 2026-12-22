// Animated-feature-film style lighting for URP 8.x (Unity 2020.1).
//
// Look goals (modern CG feature animation):
//   * soft, wrapped light falloff instead of hard physically-based terminators
//   * coloured (cool lavender) shadows instead of grey/black ones
//   * a warm "subsurface" glow where light turns into shadow
//   * a soft rim light that separates characters from the background
//   * small, soft painted highlights instead of sharp reflections
//
// Property names match "Universal Render Pipeline/Lit" (_BaseMap, _BaseColor, _BumpMap,
// _EmissionColor, _Cutoff, _Smoothness, _Cull ...) so a material can be switched to this
// shader and back to URP/Lit without losing its textures or colours.
Shader "Stylized/Animated Film Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)

        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

        [Normal][NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1

        [Toggle(_EMISSION)] _EmissionEnabled ("Emission", Float) = 0
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}

        [Header(Animated Film Shading)]
        _ShadowColor ("Shadow Tint", Color) = (0.36, 0.33, 0.55, 1)
        _Wrap ("Light Wrap", Range(0, 1)) = 0.35
        _RampThreshold ("Light To Shadow Threshold", Range(0, 1)) = 0.42
        _RampSoftness ("Light To Shadow Softness", Range(0.01, 0.5)) = 0.2
        _TerminatorColor ("Terminator Glow Color", Color) = (1, 0.42, 0.28, 1)
        _TerminatorStrength ("Terminator Glow", Range(0, 1)) = 0.35
        _AmbientStrength ("Sky Light Strength", Range(0, 2)) = 1

        [Header(Highlights)]
        _Smoothness ("Highlight Tightness", Range(0, 1)) = 0.5
        _SpecularStrength ("Highlight Strength", Range(0, 1)) = 0.3
        _RimColor ("Rim Light Color", Color) = (1, 0.93, 0.82, 1)
        _RimPower ("Rim Light Width", Range(0.5, 8)) = 3.5
        _RimStrength ("Rim Light Strength", Range(0, 2)) = 0.45

        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // Every per-material value lives in this buffer so the SRP Batcher can batch these materials.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            half _BumpScale;
            half4 _EmissionColor;
            half4 _ShadowColor;
            half _Wrap;
            half _RampThreshold;
            half _RampSoftness;
            half4 _TerminatorColor;
            half _TerminatorStrength;
            half _AmbientStrength;
            half _Smoothness;
            half _SpecularStrength;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
        CBUFFER_END

        TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);     SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        // Shared by the shadow and depth passes, which only need position and alpha.
        struct SimpleAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct SimpleVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv         : TEXCOORD0;
        };

        half4 AlphaClipFragment(SimpleVaryings input) : SV_Target
        {
            #if defined(_ALPHATEST_ON)
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
            #endif
            return 0;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0

            #pragma shader_feature _ALPHATEST_ON
            #pragma shader_feature _EMISSION

            // URP 17 (Unity 6) keyword sets. The project renders with the Forward path, so the
            // classic additional-light loop below is the one URP feeds.
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS    : TEXCOORD2;
                half3 tangentWS   : TEXCOORD3;
                half3 bitangentWS : TEXCOORD4;
                half fogFactor    : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = normalInputs.normalWS;
                output.tangentWS = normalInputs.tangentWS;
                output.bitangentWS = normalInputs.bitangentWS;
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            // Lights one light in the animated-film style.
            // shadowFloor: what the unlit side is multiplied by (coloured shadow for the key light, black for extra lights).
            half3 ShadeLight(Light light, half3 albedo, half3 normalWS, half3 viewDirWS, half3 shadowFloor, half terminatorStrength)
            {
                half nDotL = dot(normalWS, light.direction);
                half wrapped = saturate((nDotL + _Wrap) / (1.0 + _Wrap));
                half ramp = smoothstep(_RampThreshold - _RampSoftness, _RampThreshold + _RampSoftness, wrapped);
                half lit = ramp * light.shadowAttenuation;

                half3 tint = lerp(shadowFloor, half3(1.0, 1.0, 1.0), lit);

                // Peaks halfway through the light-to-shadow ramp: a cheap stand-in for subsurface scattering.
                half terminator = ramp * (1.0 - ramp) * 4.0 * light.shadowAttenuation;
                tint += _TerminatorColor.rgb * terminator * terminatorStrength;

                half3 halfDir = SafeNormalize(light.direction + viewDirWS);
                half nDotH = saturate(dot(normalWS, halfDir));
                half specularPower = exp2(_Smoothness * 10.0 + 1.0);
                half highlight = smoothstep(0.3, 0.7, pow(nDotH, specularPower)) * _SpecularStrength * lit;

                half3 radiance = light.color * light.distanceAttenuation;
                return (albedo * tint + highlight) * radiance;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(baseSample.a - _Cutoff);
                #endif
                half3 albedo = baseSample.rgb;

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                half3 normalWS = normalize(
                    TransformTangentToWorld(normalTS, half3x3(input.tangentWS, input.bitangentWS, input.normalWS)));
                half3 viewDirWS = SafeNormalize(_WorldSpaceCameraPos.xyz - input.positionWS);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 color = ShadeLight(mainLight, albedo, normalWS, viewDirWS, _ShadowColor.rgb, _TerminatorStrength);

                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint lightIndex = 0u; lightIndex < lightCount; ++lightIndex)
                    {
                        Light light = GetAdditionalLight(lightIndex, input.positionWS);
                        color += ShadeLight(light, albedo, normalWS, viewDirWS, half3(0.0, 0.0, 0.0), 0.0);
                    }
                #endif

                // Sky light from the scene's ambient (trilight gradient): blue from above, warm bounce from below.
                color += albedo * SampleSH(normalWS) * _AmbientStrength;

                // Soft rim light, brighter on the side facing the key light.
                half halfLambert = dot(normalWS, mainLight.direction) * 0.5 + 0.5;
                half fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half3 rimTint = _RimColor.rgb * lerp(half3(1.0, 1.0, 1.0), albedo, 0.35);
                color += rimTint * fresnel * _RimStrength * lerp(0.35, 1.0, halfLambert);

                #if defined(_EMISSION)
                    color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            #pragma shader_feature _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #pragma vertex ShadowVert
            #pragma fragment AlphaClipFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection; // set by URP for a directional light rendering shadows
            float3 _LightPosition;  // set by URP for a spot or point light rendering shadows

            SimpleVaryings ShadowVert(SimpleAttributes input)
            {
                SimpleVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            #pragma shader_feature _ALPHATEST_ON
            #pragma multi_compile_instancing

            #pragma vertex DepthVert
            #pragma fragment AlphaClipFragment

            SimpleVaryings DepthVert(SimpleAttributes input)
            {
                SimpleVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
