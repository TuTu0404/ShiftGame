// Transparent URP surface that still writes the shadow map. Alpha blending fades the surface, while
// the ShadowCaster pass clips on the same texture alpha, so a ghosted building keeps casting the shade
// the Sun Shift rules are built on. Opacity, cutoff and cull mode are all material properties.
Shader "SunShift/Transparent Shadow Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (0.62, 0.68, 0.76, 0.45)
        _Alpha ("Opacity", Range(0, 1)) = 0.45
        _Smoothness ("Smoothness", Range(0, 1)) = 0.25
        _Metallic ("Metallic", Range(0, 1)) = 0
        // Flat lift so the surface still reads while standing in shade - this city is mostly shadow.
        _SelfLight ("Self Light", Range(0, 1)) = 0.35
        // 1 casts, 0 stops writing the shadow map - no extra shader variant needed.
        _CastShadow ("Cast Shadow (0 / 1)", Range(0, 1)) = 1
        // Shadow coverage, independent of Opacity and Tint alpha: a surface faded to 0.1 still shades
        // the street. Below 1 the shadow is dithered instead of dropping out.
        _ShadowOpacity ("Shadow Opacity", Range(0, 1)) = 1
        // Alpha of the albedo texture below this casts no shadow, so holes in the map stay see-through.
        _ShadowCutoff ("Shadow Texture Cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        // Shadows.hlsl reaches for LerpWhiteTo, which lives in the core material library. The URP Lit
        // pass chain happens to pull it in; a hand-written shadow pass has to ask for it.
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Alpha;
            half _Smoothness;
            half _Metallic;
            half _SelfLight;
            half _CastShadow;
            half _ShadowOpacity;
            half _ShadowCutoff;
        CBUFFER_END

        // Opacity the camera sees. The shadow pass deliberately does not use this, so fading a surface
        // out never removes the shade it drops on the street.
        half SurfaceAlpha(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a * _Alpha;
        }

        // 4x4 ordered dither used to fade shadows: Shadow Opacity below 1 keeps that fraction of the
        // shadow-map texels, and PCF filtering turns the leftover noise into a softer edge.
        static const float BayerMatrix[16] =
        {
             0,  8,  2, 10,
            12,  4, 14,  6,
             3, 11,  1,  9,
            15,  7, 13,  5
        };

        half BayerThreshold(float2 pixelPosition)
        {
            int x = (int)fmod(abs(pixelPosition.x), 4.0);
            int y = (int)fmod(abs(pixelPosition.y), 4.0);
            return (BayerMatrix[y * 4 + x] + 0.5) / 16.0;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normals.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.shadowCoord = GetShadowCoord(positions);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = texel.a * _BaseColor.a * _Alpha;
                clip(alpha - 0.002h);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                Light mainLight = GetMainLight(input.shadowCoord);
                half3 diffuse = LightingLambert(mainLight.color, mainLight.direction, normalWS) * mainLight.shadowAttenuation;
                half3 specular = LightingSpecular(mainLight.color, mainLight.direction, normalWS, viewDirWS,
                    half4(_Smoothness, _Smoothness, _Smoothness, 1.0h), _Smoothness) * mainLight.shadowAttenuation;

                half3 albedo = texel.rgb * _BaseColor.rgb;
                half3 ambient = max(SampleSH(normalWS), _SelfLight.xxx);
                half3 color = albedo * (diffuse + ambient) + specular;
                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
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

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // Set by the pipeline each shadow pass; declared here because this shader does not use the
            // Lit ShaderLibrary that normally pulls them in.
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Discarding every fragment leaves the shadow map untouched, which is how the toggle
                // turns casting off without needing a second shader variant.
                if (_CastShadow < 0.5h) discard;

                // Only the texture alpha and Shadow Opacity decide coverage. The visual opacity is
                // skipped on purpose: a surface faded to 0.1 must keep shading the street, otherwise a
                // ghost block would stop being an occluder the moment it becomes see-through.
                half texelAlpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                half coverage = saturate((texelAlpha * _ShadowOpacity - _ShadowCutoff) / max(1e-4h, 1.0h - _ShadowCutoff));
                clip(coverage - BayerThreshold(input.positionCS.xy));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                clip(SurfaceAlpha(input.uv) - 0.002h);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
