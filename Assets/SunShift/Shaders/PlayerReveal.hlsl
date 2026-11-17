#ifndef SUN_SHIFT_PLAYER_REVEAL_INCLUDED
#define SUN_SHIFT_PLAYER_REVEAL_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

// World-space center and radius, supplied by the occluder's PlayerReveal component.
float4 _PlayerRevealTarget;

void ClipPlayerReveal(float4 pixelPosition)
{
    if (_PlayerRevealTarget.w <= 0.0)
        return;

    float3 targetVS = TransformWorldToView(_PlayerRevealTarget.xyz);
    if (targetVS.z >= -_ProjectionParams.y)
        return;

    float4 targetCS = mul(UNITY_MATRIX_P, float4(targetVS, 1.0));
    float3 targetNDC = targetCS.xyz / targetCS.w;
    float2 targetUV = targetNDC.xy * 0.5 + 0.5;
    float targetDepth = targetNDC.z;

    // SV_POSITION uses window coordinates, including the graphics API's origin and depth range.
    #if UNITY_UV_STARTS_AT_TOP
        targetUV.y = 1.0 - targetUV.y;
    #endif
    #if UNITY_REVERSED_Z
        if (pixelPosition.z <= targetDepth)
            return;
    #else
        targetDepth = (targetDepth - UNITY_NEAR_CLIP_VALUE) / (1.0 - UNITY_NEAR_CLIP_VALUE);
        if (pixelPosition.z >= targetDepth)
            return;
    #endif

    float2 screenSize = GetScaledScreenParams().xy;
    float distanceInPixels = length(pixelPosition.xy - targetUV * screenSize);
    float radiusInPixels = 0.5 * abs(UNITY_MATRIX_P._m11) * _PlayerRevealTarget.w * screenSize.y / targetCS.w;
    float feather = min(radiusInPixels, max(1.5, radiusInPixels * 0.25));
    float coverage = smoothstep(radiusInPixels - feather, radiusInPixels, distanceInPixels);

    // Match coverage in the color, depth and normals passes so the edge can stay depth-writing.
    float threshold = max(1e-4, InterleavedGradientNoise(pixelPosition.xy, 0));
    clip(coverage - threshold);
}

#endif
