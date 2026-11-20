#ifndef TOON_LIT_INPUT_INCLUDED
#define TOON_LIT_INPUT_INCLUDED

// 所有 Pass 必须共用同一份 UnityPerMaterial 布局，否则会掉出 SRP Batcher。
// 修改属性时只改这里，不要在各 Pass 内单独声明。
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4  _BaseColor;
    half4  _ShadowColor;
    half   _ShadowThreshold;
    half   _ShadowSmoothness;
    half   _ShadowStrength;
    half   _ReceiveShadows;
    half   _AlphaClip;
    half   _Cutoff;
    half   _UseNormalMap;
    half   _NormalScale;
    half4  _SpecColor;
    half   _SpecSize;
    half   _SpecSmoothness;
    half   _SpecIntensity;
    half4  _RimColor;
    half   _RimPower;
    half   _RimSmoothness;
    half   _RimIntensity;
    half   _AmbientStrength;
    half4  _AmbientTint;
    half   _UseEmission;
    half4  _EmissionColor;
    half4  _OutlineColor;
    half   _OutlineWidth;
    half   _OutlineRefDistance;
    half   _OutlineSmoothNormal;
CBUFFER_END

#endif // TOON_LIT_INPUT_INCLUDED