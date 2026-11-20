Shader "SunShift/Toon Lit"
{
    Properties
    {
        [Header(Base)]
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor]   _BaseColor ("Base Color", Color) = (1,1,1,1)
        _ShadowColor        ("Shadow Tint", Color) = (0.55,0.62,0.78,1)
        _ShadowThreshold    ("Shadow Threshold", Range(-1,1)) = 0.1
        _ShadowSmoothness   ("Shadow Smoothness", Range(0,0.5)) = 0
        _ShadowStrength     ("Shadow Strength", Range(0,1)) = 1
        [ToggleOff(_RECEIVE_SHADOWS_OFF)] _ReceiveShadows ("Receive Shadows", Float) = 1

        [Header(Alpha)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff             ("Alpha Cutoff", Range(0,1)) = 0.5

        [Header(Normal Map)]
        [Toggle(_NORMALMAP)] _UseNormalMap ("Use Normal Map", Float) = 0
        [NoScaleOffset][Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalScale        ("Normal Scale", Range(0,2)) = 1

        [Header(Specular)]
        _SpecColor          ("Spec Color", Color) = (1,1,1,1)
        _SpecSize           ("Spec Size", Range(0,1)) = 0.2
        _SpecSmoothness     ("Spec Smoothness", Range(0.001,0.5)) = 0.02
        _SpecIntensity      ("Spec Intensity", Range(0,2)) = 0

        [Header(Rim)]
        _RimColor           ("Rim Color", Color) = (1,1,1,1)
        _RimPower           ("Rim Power", Range(0.5,8)) = 3
        _RimSmoothness      ("Rim Smoothness", Range(0.001,0.5)) = 0.05
        _RimIntensity       ("Rim Intensity", Range(0,2)) = 0

        [Header(Ambient)]
        _AmbientStrength    ("Ambient Strength", Range(0,2)) = 1
        _AmbientTint        ("Ambient Tint", Color) = (1,1,1,1)

        [Header(Emission)]
        [Toggle(_EMISSION)] _UseEmission ("Use Emission", Float) = 0
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)

        [Header(Outline)]
        _OutlineColor       ("Outline Color", Color) = (0.1,0.1,0.12,1)
        _OutlineWidth       ("Outline Width", Range(0,0.05)) = 0
        _OutlineRefDistance ("Outline Ref Distance", Range(0.1,100)) = 10
        [Toggle(_OUTLINE_SMOOTH_NORMAL)] _OutlineSmoothNormal ("Use Baked Smooth Normal", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }

        // 本 shader 面向 NPR，刻意不声明以下 URP keyword（避免变体膨胀）：
        //   _SCREEN_SPACE_OCCLUSION     SSAO 会污染色块
        //   _DBUFFER                    Decal 在 NPR 中很少用
        //   _LIGHT_COOKIES              同上
        //   _LIGHT_LAYERS               同上
        //   _ENVIRONMENTREFLECTIONS_OFF NPR 无环境反射
        //   _SPECULARHIGHLIGHTS_OFF     NPR 的 spec 是自定义的
        //   _SHADOWS_SOFT               NPR 通常硬阴影
        // 若项目后续需要，再按需补回。

        // ============================================================
        //  ForwardLit
        // ============================================================
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonVert
            #pragma fragment ToonFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            // 材质级开关：不勾选就不编译，不占变体
            #pragma shader_feature_local_fragment _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Lighting.hlsl → Shadows.hlsl 依赖 CommonMaterial.hlsl 的 LerpWhiteTo
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "ToonLitInput.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            #ifdef _NORMALMAP
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                #ifdef _NORMALMAP
                float4 tangentOS  : TANGENT;
                #endif
                float2 uv         : TEXCOORD0;
                #ifdef LIGHTMAP_ON
                float2 lightmapUV : TEXCOORD1;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                #ifdef LIGHTMAP_ON
                float2 lightmapUV : TEXCOORD4;
                #endif
                #ifdef _NORMALMAP
                float3 tangentWS  : TEXCOORD5;
                float3 bitangentWS: TEXCOORD6;
                #endif
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3  vertexLight: TEXCOORD7;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ToonVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                #ifdef _NORMALMAP
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                #else
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS);
                #endif

                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS   = nrm.normalWS;
                o.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor  = ComputeFogFactor(pos.positionCS.z);

                #ifdef LIGHTMAP_ON
                // URP 约定：lightmap UV 在顶点阶段完成 ST 变换，SampleLightmap 内部不再变换
                o.lightmapUV = input.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                #endif

                #ifdef _NORMALMAP
                o.tangentWS   = nrm.tangentWS;
                o.bitangentWS = nrm.bitangentWS;
                #endif

                // Per Vertex 附加光：在顶点算好 ramp，片元直接叠加
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half sSmooth = max(_ShadowSmoothness, 1e-4h);
                half3 vertexLight = half3(0, 0, 0);
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light l = GetAdditionalLight(i, pos.positionWS);
                    half a  = l.shadowAttenuation * l.distanceAttenuation;
                    half nl = dot(nrm.normalWS, l.direction) * a;
                    half r  = smoothstep(_ShadowThreshold - sSmooth,
                                         _ShadowThreshold + sSmooth,
                                         nl);
                    vertexLight += l.color * r;
                }
                o.vertexLight = vertexLight;
                #endif

                return o;
            }

            half4 ToonFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                #ifdef _ALPHATEST_ON
                clip(baseMap.a * _BaseColor.a - _Cutoff);
                #endif

                half3 albedo = baseMap.rgb * _BaseColor.rgb;

                // ---------- 法线 ----------
                #ifdef _NORMALMAP
                half3 normalTS = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv), _NormalScale);
                half3 N = normalize(TransformTangentToWorld(
                    normalTS, half3x3(input.tangentWS, input.bitangentWS, input.normalWS)));
                #else
                half3 N = normalize(input.normalWS);
                #endif

                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // ---------- 主光 ----------
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 L = mainLight.direction;

                #ifdef _RECEIVE_SHADOWS_OFF
                half atten = 1.0h;
                #else
                half atten = mainLight.shadowAttenuation;
                #endif

                // smoothstep 的 edge0 == edge1 是未定义行为，宽度为 0 时给一个极小值
                half sSmooth = max(_ShadowSmoothness, 1e-4h);

                half lit  = dot(N, L) * atten;
                half ramp = smoothstep(_ShadowThreshold - sSmooth,
                                       _ShadowThreshold + sSmooth,
                                       lit);
                ramp = lerp(1.0h, ramp, _ShadowStrength);

                half3 shadowCol = albedo * _ShadowColor.rgb;
                half3 litCol    = albedo * mainLight.color;
                half3 color     = lerp(shadowCol, litCol, ramp);

                // ---------- 附加光（Per Pixel） ----------
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light l = GetAdditionalLight(i, input.positionWS);
                    half a  = l.shadowAttenuation * l.distanceAttenuation;
                    half nl = dot(N, l.direction) * a;
                    half r  = smoothstep(_ShadowThreshold - sSmooth,
                                         _ShadowThreshold + sSmooth,
                                         nl);
                    color += albedo * l.color * r;
                }
                #endif

                // ---------- 附加光（Per Vertex，已在顶点算好） ----------
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                color += albedo * input.vertexLight;
                #endif

                // ---------- 高光（硬边小块） ----------
                // 强度为 0 时整段跳过，结果与乘 0 完全一致
                if (_SpecIntensity > 0.0h)
                {
                    half3 H  = normalize(L + V);
                    half  nh = saturate(dot(N, H));
                    half  specMask = smoothstep(1.0h - _SpecSize - _SpecSmoothness,
                                                1.0h - _SpecSize + _SpecSmoothness,
                                                nh);
                    specMask *= ramp;
                    color += _SpecColor.rgb * specMask * _SpecIntensity;
                }

                // ---------- 边缘光 ----------
                if (_RimIntensity > 0.0h)
                {
                    half rimRaw = pow(1.0h - saturate(dot(N, V)), _RimPower);
                    half rim    = smoothstep(0.5h - _RimSmoothness,
                                             0.5h + _RimSmoothness,
                                             rimRaw);
                    rim *= ramp;
                    color += _RimColor.rgb * rim * _RimIntensity;
                }

                // ---------- 环境光 / 烘焙 GI ----------
                #ifdef LIGHTMAP_ON
                half3 bakedGI = SampleLightmap(input.lightmapUV, N);
                #else
                half3 bakedGI = SampleSH(N);
                #endif
                half3 ambient = bakedGI * _AmbientStrength * _AmbientTint.rgb;
                color += albedo * ambient;

                // ---------- 自发光 ----------
                #ifdef _EMISSION
                color += _EmissionColor.rgb;
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // ============================================================
        //  ShadowCaster
        // ============================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Shadows.hlsl 内部用到 LerpWhiteTo，它定义在 CommonMaterial.hlsl 中
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            #include "ToonLitInput.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(
                    ApplyShadowBias(positionWS, normalWS, lightDirWS));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        // ============================================================
        //  DepthOnly
        // ============================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "ToonLitInput.hlsl"

            // DepthOnlyPass.hlsl 依赖 SurfaceInput.hlsl 的 Alpha / SampleAlbedoAlpha，
            // 以及 CommonMaterial.hlsl 的 LerpWhiteTo（经 Shadows.hlsl 间接引入）
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        // ============================================================
        //  DepthNormals
        // ============================================================
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "ToonLitInput.hlsl"

            // DepthNormalsPass.hlsl 依赖 SurfaceInput.hlsl 的 Alpha / SampleAlbedoAlpha，
            // 以及 CommonMaterial.hlsl 的 LerpWhiteTo（经 Shadows.hlsl 间接引入）
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }

        // ============================================================
        //  Meta（烘焙 GI / lightmap）
        // ============================================================
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }

            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex UniversalVertexMeta
            #pragma fragment UniversalFragmentMeta
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma multi_compile _ EDITOR_VISUALIZATION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ToonLitInput.hlsl"
            // MetaInput.hlsl → Shadows.hlsl 依赖 CommonMaterial.hlsl 的 LerpWhiteTo
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0        : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                float2 uv2        : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                #ifdef EDITOR_VISUALIZATION
                float2 vizUV      : TEXCOORD1;
                float4 lightCoord : TEXCOORD2;
                #endif
            };

            Varyings UniversalVertexMeta(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = UnityMetaVertexPosition(input.positionOS.xyz, input.uv1, input.uv2);
                output.uv = TRANSFORM_TEX(input.uv0, _BaseMap);
                #ifdef EDITOR_VISUALIZATION
                UnityEditorVizData(input.positionOS.xyz, input.uv0, input.uv1, input.uv2,
                                   output.vizUV, output.lightCoord);
                #endif
                return output;
            }

            half4 UniversalFragmentMeta(Varyings input) : SV_Target
            {
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                #ifdef _ALPHATEST_ON
                clip(baseMap.a * _BaseColor.a - _Cutoff);
                #endif

                MetaInput metaInput = (MetaInput)0;
                metaInput.Albedo = baseMap.rgb * _BaseColor.rgb;
                #ifdef _EMISSION
                metaInput.Emission = _EmissionColor.rgb;
                #endif
                return MetaFragment(metaInput);
            }
            ENDHLSL
        }

        // ============================================================
        //  Outline（反向外扩，_OutlineWidth = 0 时自动失效）
        // ============================================================
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _OUTLINE_SMOOTH_NORMAL
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "ToonLitInput.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                // 只有烘焙平滑法线时才需要顶点色，避免白占一个顶点输入通道
                #ifdef _OUTLINE_SMOOTH_NORMAL
                float4 color      : COLOR;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings OutlineVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);

                // 宽度为 0 时把顶点推到裁剪空间外，等于关闭描边
                if (_OutlineWidth <= 0.0001h)
                {
                    o.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                    return o;
                }

                #ifdef _OUTLINE_SMOOTH_NORMAL
                    // 顶点色存的是跨接缝平均法线，编码为 n * 0.5 + 0.5
                    float3 normalOS = input.color.rgb * 2.0 - 1.0;
                    // 未烘焙时顶点色为白色，解码后是 (1,1,1)，方向恒定会导致描边随视角消失。
                    // 长度接近 0 或接近 sqrt(3) 都视为无效，回退到原始法线。
                    float nLen = length(normalOS);
                    if (nLen < 0.1 || nLen > 1.6)
                        normalOS = input.normalOS;
                #else
                    float3 normalOS = input.normalOS;
                #endif

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(normalOS);

                // 相机距离补偿：世界空间宽度随视距线性增长，使屏幕上的描边宽度近似恒定。
                // 以 _OutlineRefDistance 为基准，该距离处宽度仍等于 _OutlineWidth，
                // 因此已有材质在常规视距下观感不变。
                // 正交相机的屏幕尺寸与视距无关，不做补偿（unity_OrthoParams.w == 1）。
                float viewDepth  = max(-TransformWorldToView(positionWS).z, 1e-4);
                float widthScale = lerp(viewDepth / max(_OutlineRefDistance, 1e-4),
                                        1.0, unity_OrthoParams.w);

                positionWS += normalWS * _OutlineWidth * widthScale;

                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                #endif
                return _OutlineColor;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}