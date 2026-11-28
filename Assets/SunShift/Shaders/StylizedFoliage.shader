Shader "SunShift/Stylized Foliage"
{
    Properties
    {
        [Header(Base)]
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor]   _BaseColor ("Base Color", Color) = (1,1,1,1)
        _ColorBottom        ("Bottom Tint", Color) = (0.72,0.85,0.62,1)
        _ColorTop           ("Top Tint", Color) = (1,1,1,1)
        _InnerTint          ("Inner Shadow Tint", Color) = (0.55,0.6,0.62,1)

        [Header(Lighting)]
        _ShadowColor        ("Shadow Tint", Color) = (0.55,0.62,0.78,1)
        _ShadowThreshold    ("Shadow Threshold", Range(-1,1)) = 0.05
        _ShadowSmoothness   ("Shadow Smoothness", Range(0,0.5)) = 0.06
        _ShadowStrength     ("Shadow Strength", Range(0,1)) = 1
        _LightWrap          ("Light Wrap", Range(0,1)) = 0.35
        _SubsurfaceColor    ("Transmission Color", Color) = (0.6,0.8,0.4,1)
        _SubsurfaceIntensity("Transmission Intensity", Range(0,2)) = 0.45
        _SubsurfacePower    ("Transmission Power", Range(1,16)) = 4
        _SubsurfaceDistortion("Transmission Distortion", Range(0,1)) = 0.2
        _AmbientStrength    ("Ambient Strength", Range(0,2)) = 1
        _AmbientTint        ("Ambient Tint", Color) = (1,1,1,1)
        [ToggleOff(_RECEIVE_SHADOWS_OFF)] _ReceiveShadows ("Receive Shadows", Float) = 1

        [Header(Foliage Shape)]
        [Toggle(_VERTEX_COLORS)] _UseVertexColors ("Use Vertex Color (R=Up G=Out B=Wind)", Float) = 0
        _CanopyCenter       ("Canopy Center (Object Space)", Vector) = (0,3,0,0)
        _CanopyRadius       ("Canopy Radius", Float) = 2
        _CanopyBottomY      ("Canopy Bottom Y (Object Space)", Float) = 0
        _CanopyTopY         ("Canopy Top Y (Object Space)", Float) = 5
        _CardVariation      ("Per-Card Variation", Range(0,0.3)) = 0.08
        _NormalBlend        ("Spherical Normal Blend", Range(0,1)) = 0.85
        _NormalUpBias       ("Normal Up Bias", Range(0,1)) = 0

        [Header(Wind)]
        _WindDirection      ("Wind Direction (XY)", Vector) = (1,0.35,0,0)
        _WindStrength       ("Sway Strength", Range(0,2)) = 0.12
        _WindSpeed          ("Sway Speed", Range(0,8)) = 1.2
        _WindFalloff        ("Sway Height Falloff", Range(0.5,6)) = 2
        _WindRootY          ("Wind Root Y (Object Space)", Float) = 0
        _WindHeight         ("Wind Height (Object Space)", Float) = 5
        _FlutterStrength    ("Flutter Strength", Range(0,0.3)) = 0.02
        _FlutterSpeed       ("Flutter Speed", Range(0,20)) = 6
        _FlutterFrequency   ("Flutter Frequency", Range(0,40)) = 12

        [Header(Alpha)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff             ("Alpha Cutoff", Range(0,1)) = 0.5
        [ToggleUI] _MaskFromRGB ("Mask From RGB Luminance", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0

        [Header(Leaf Cards)]
        [Toggle(_BILLBOARD)] _Billboard ("Billboard (Face Camera)", Float) = 0
        _BillboardSpherical ("Billboard Spherical", Range(0,1)) = 1
        _CardScale          ("Card Scale", Range(0.1,4)) = 1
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

        // 与 ToonLit 一致：刻意为 NPR 省略 SSAO / Decal / Light Cookies / 环境反射等 keyword。
        // _VERTEX_COLORS / _ALPHATEST_ON / _RECEIVE_SHADOWS_OFF 是材质级开关，不勾选就不编译。

        // ============================================================
        //  ForwardLit
        // ============================================================
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FoliageVert
            #pragma fragment FoliageFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #pragma shader_feature_local_fragment _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local _VERTEX_COLORS
            #pragma shader_feature_local _BILLBOARD
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Lighting.hlsl → Shadows.hlsl 依赖 CommonMaterial.hlsl 的 LerpWhiteTo
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "StylizedFoliageInput.hlsl"
            #include "StylizedFoliageCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 pivotOS    : TEXCOORD2;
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
                float3 positionOS : TEXCOORD3;
                float3 centerWS   : TEXCOORD4;
                half   fogFactor  : TEXCOORD5;
                #ifdef _VERTEX_COLORS
                half4  vertexColor: TEXCOORD6;
                #endif
                #ifdef LIGHTMAP_ON
                float2 lightmapUV : TEXCOORD7;
                #endif
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3  vertexLight: TEXCOORD8;
                #endif
                half   cardVar    : TEXCOORD9;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings FoliageVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // 卡片朝向 / 缩放 / 风位移都在这里完成，阴影和深度 Pass 用同一套逻辑
                float3 positionWS = GetFoliageVertexWS(input.positionOS.xyz, input.normalOS, input.uv,
                                                       input.pivotOS, input.color);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);

                o.positionCS = TransformWorldToHClip(positionWS);
                o.positionWS = positionWS;
                o.positionOS = input.positionOS.xyz;
                o.normalWS   = normalWS;
                o.centerWS   = TransformObjectToWorld(_CanopyCenter.xyz);
                o.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor  = ComputeFogFactor(o.positionCS.z);

                // 每张卡片一个稳定随机值：同一卡片的 4 个顶点共享 pivot，所以取值一致
                o.cardVar = frac(sin(dot(input.pivotOS.xyz, float3(12.9898, 78.233, 37.719))) * 43758.5453);

                #ifdef _VERTEX_COLORS
                o.vertexColor = input.color;
                #endif

                #ifdef LIGHTMAP_ON
                // URP 约定：lightmap UV 在顶点阶段完成 ST 变换，SampleLightmap 内部不再变换
                o.lightmapUV = input.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                #endif

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half sSmoothV = max(_ShadowSmoothness, 1e-4h);
                half3 vertexLight = half3(0, 0, 0);
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light l = GetAdditionalLight(i, positionWS);
                    half a  = l.shadowAttenuation * l.distanceAttenuation;
                    half nl = saturate((dot(normalWS, l.direction) + _LightWrap) / (1.0h + _LightWrap)) * a;
                    half r  = smoothstep(_ShadowThreshold - sSmoothV,
                                         _ShadowThreshold + sSmoothV,
                                         nl);
                    vertexLight += l.color * r;
                }
                o.vertexLight = vertexLight;
                #endif

                return o;
            }

            half4 FoliageFrag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half faceSign = IS_FRONT_VFACE(facing, 1.0h, -1.0h);

                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                // _MaskFromRGB：灰度 mask 图（叶形白、背景黑）用亮度当 alpha，RGB 不参与上色
                half  maskLum = dot(baseMap.rgb, half3(0.299h, 0.587h, 0.114h));
                half  alpha   = lerp(baseMap.a, maskLum, _MaskFromRGB) * _BaseColor.a;

                #ifdef _ALPHATEST_ON
                clip(alpha - _Cutoff);
                #endif

                half3 albedo = lerp(baseMap.rgb, half3(1, 1, 1), _MaskFromRGB) * _BaseColor.rgb;

                // ---------- 顶点色 / 程序化渐变 ----------
                #ifdef _VERTEX_COLORS
                half2 grad = GetFoliageGradients(input.positionOS, input.vertexColor);
                #else
                half2 grad = GetFoliageGradients(input.positionOS, half4(1, 1, 1, 1));
                #endif

                albedo *= lerp(_ColorBottom.rgb, _ColorTop.rgb, saturate(grad.x));
                albedo *= lerp(_InnerTint.rgb, half3(1, 1, 1), saturate(grad.y));

                // 每张卡片 ±_CardVariation 的明度差，避免整片树冠一个色
                albedo *= lerp(1.0h - _CardVariation, 1.0h + _CardVariation, input.cardVar);

                // ---------- 法线：球体法线 / 朝上法线 ----------
                // 双面朝向先翻转几何法线；再混向“从树冠中心向外”的方向，
                // 这样整团树叶受光均匀，不会出现一片片卡片各自的硬边。
                half3 geoN    = normalize(input.normalWS) * faceSign;
                half3 radialN = normalize(input.positionWS - input.centerWS + float3(0, 1e-4, 0));
                radialN = normalize(lerp(radialN, half3(0, 1, 0), _NormalUpBias));
                // 两种法线完全相反时 lerp 会得到零向量，补一个极小量避免 normalize 出 NaN
                half3 N = normalize(lerp(geoN, radialN, _NormalBlend) + half3(0, 1e-4, 0));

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

                // Light Wrap：把背光面往亮部拉一点，树叶比硬表面更柔
                half wrapped = saturate((dot(N, L) + _LightWrap) / (1.0h + _LightWrap));
                half lit  = wrapped * atten;
                half ramp = smoothstep(_ShadowThreshold - sSmooth,
                                       _ShadowThreshold + sSmooth,
                                       lit);
                ramp = lerp(1.0h, ramp, _ShadowStrength);

                half3 shadowCol = albedo * _ShadowColor.rgb;
                half3 litCol    = albedo * mainLight.color;
                half3 color     = lerp(shadowCol, litCol, ramp);

                // ---------- 透光（叶片背光透出的绿色） ----------
                if (_SubsurfaceIntensity > 0.0h)
                {
                    half3 H    = normalize(-L + N * _SubsurfaceDistortion);
                    half  trans = pow(saturate(dot(V, -H)), _SubsurfacePower) * atten;
                    color += albedo * _SubsurfaceColor.rgb * trans * _SubsurfaceIntensity;
                }

                // ---------- 附加光（Per Pixel） ----------
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light l = GetAdditionalLight(i, input.positionWS);
                    half a  = l.shadowAttenuation * l.distanceAttenuation;
                    half nl = saturate((dot(N, l.direction) + _LightWrap) / (1.0h + _LightWrap)) * a;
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

                // ---------- 环境光 / 烘焙 GI ----------
                #ifdef LIGHTMAP_ON
                half3 bakedGI = SampleLightmap(input.lightmapUV, N);
                #else
                half3 bakedGI = SampleSH(N);
                #endif
                color += albedo * bakedGI * _AmbientStrength * _AmbientTint.rgb;

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // ============================================================
        //  ShadowCaster（风位移 + Alpha Clip，树叶阴影才不会和网格错开）
        // ============================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FoliageShadowVert
            #pragma fragment FoliageShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local _VERTEX_COLORS
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Shadows.hlsl 内部用到 LerpWhiteTo，它定义在 CommonMaterial.hlsl 中
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            #include "StylizedFoliageInput.hlsl"
            #include "StylizedFoliageCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 pivotOS    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings FoliageShadowVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);

                float3 positionWS = GetFoliageVertexWS(input.positionOS.xyz, input.normalOS, input.uv,
                                                       input.pivotOS, input.color);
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

            half4 FoliageShadowFrag(Varyings input) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half  maskLum = dot(baseMap.rgb, half3(0.299h, 0.587h, 0.114h));
                clip(lerp(baseMap.a, maskLum, _MaskFromRGB) * _BaseColor.a - _Cutoff);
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

            Cull [_Cull]
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FoliageDepthVert
            #pragma fragment FoliageDepthFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _VERTEX_COLORS
            #pragma shader_feature_local _BILLBOARD
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "StylizedFoliageInput.hlsl"
            #include "StylizedFoliageCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 pivotOS    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings FoliageDepthVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 positionWS = GetFoliageVertexWS(input.positionOS.xyz, input.normalOS, input.uv,
                                                       input.pivotOS, input.color);

                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 FoliageDepthFrag(Varyings input) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half  maskLum = dot(baseMap.rgb, half3(0.299h, 0.587h, 0.114h));
                clip(lerp(baseMap.a, maskLum, _MaskFromRGB) * _BaseColor.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        // ============================================================
        //  DepthNormals（SSAO / 深度法线特效需要）
        // ============================================================
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FoliageDepthNormalsVert
            #pragma fragment FoliageDepthNormalsFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _VERTEX_COLORS
            #pragma shader_feature_local _BILLBOARD
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "StylizedFoliageInput.hlsl"
            #include "StylizedFoliageCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 pivotOS    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings FoliageDepthNormalsVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);

                float3 positionWS = GetFoliageVertexWS(input.positionOS.xyz, input.normalOS, input.uv,
                                                       input.pivotOS, input.color);

                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                o.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 FoliageDepthNormalsFrag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half  maskLum = dot(baseMap.rgb, half3(0.299h, 0.587h, 0.114h));
                clip(lerp(baseMap.a, maskLum, _MaskFromRGB) * _BaseColor.a - _Cutoff);
                #endif

                half faceSign = IS_FRONT_VFACE(facing, 1.0h, -1.0h);
                half3 normalWS = NormalizeNormalPerPixel(input.normalWS) * faceSign;
                return half4(normalWS, 0.0h);
            }
            ENDHLSL
        }

        // ============================================================
        //  Meta（烘焙 GI / lightmap；静态树不参与风位移）
        // ============================================================
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }

            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex UniversalVertexMeta
            #pragma fragment UniversalFragmentMeta
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ EDITOR_VISUALIZATION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "StylizedFoliageInput.hlsl"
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
                half maskLum = dot(baseMap.rgb, half3(0.299h, 0.587h, 0.114h));
                clip(lerp(baseMap.a, maskLum, _MaskFromRGB) * _BaseColor.a - _Cutoff);
                #endif

                MetaInput metaInput = (MetaInput)0;
                metaInput.Albedo = baseMap.rgb * _BaseColor.rgb;
                return MetaFragment(metaInput);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
