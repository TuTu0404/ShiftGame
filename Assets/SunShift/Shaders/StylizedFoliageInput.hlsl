#ifndef STYLIZED_FOLIAGE_INPUT_INCLUDED
#define STYLIZED_FOLIAGE_INPUT_INCLUDED

// 所有 Pass 必须共用同一份 UnityPerMaterial 布局，否则会掉出 SRP Batcher。
// 修改属性时只改这里，不要在各 Pass 内单独声明。
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4  _BaseColor;
    half4  _ColorBottom;
    half4  _ColorTop;
    half4  _InnerTint;
    half   _CardVariation;

    half4  _ShadowColor;
    half   _ShadowThreshold;
    half   _ShadowSmoothness;
    half   _ShadowStrength;
    half   _LightWrap;
    half4  _SubsurfaceColor;
    half   _SubsurfaceIntensity;
    half   _SubsurfacePower;
    half   _SubsurfaceDistortion;
    half   _AmbientStrength;
    half4  _AmbientTint;
    half   _ReceiveShadows;

    half4  _CanopyCenter;
    half   _CanopyRadius;
    half   _CanopyBottomY;
    half   _CanopyTopY;
    half   _NormalBlend;
    half   _NormalUpBias;

    half4  _WindDirection;
    half   _WindStrength;
    half   _WindSpeed;
    half   _WindFalloff;
    half   _WindRootY;
    half   _WindHeight;
    half   _FlutterStrength;
    half   _FlutterSpeed;
    half   _FlutterFrequency;

    half   _AlphaClip;
    half   _Cutoff;
    half   _MaskFromRGB;
    half   _Billboard;
    half   _BillboardSpherical;
    half   _CardScale;
    half   _Cull;
CBUFFER_END

#endif // STYLIZED_FOLIAGE_INPUT_INCLUDED
