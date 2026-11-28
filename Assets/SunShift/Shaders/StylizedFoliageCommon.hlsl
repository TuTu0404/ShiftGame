#ifndef STYLIZED_FOLIAGE_COMMON_INCLUDED
#define STYLIZED_FOLIAGE_COMMON_INCLUDED

// ------------------------------------------------------------
// 顶点风：对应 UE 材质里的 World Position Offset
//   · 整树摇摆：低频 + 大位移，从根部到树冠按高度递增
//   · 叶片抖动：高频 + 小位移，沿法线方向叠加在摇摆之上
// 返回世界空间位移增量；所有 Pass 共用同一套位移，阴影/深度才不会错位。
// ------------------------------------------------------------
float3 GetFoliageWindOffset(float3 positionOS, half4 vertexColor, float3 normalOS)
{
    float3 positionWS = TransformObjectToWorld(positionOS);
    float3 normalWS   = TransformObjectToWorldNormal(normalOS);

    // 高度权重：_WindRootY 以下完全不动，树冠处为 1
    float h = saturate((positionOS.y - _WindRootY) / max(_WindHeight, 1e-3));
    float heave = pow(h, max(_WindFalloff, 1e-3));

    // 用世界位置错开相位，同一棵树的树枝、以及实例化出的另一棵树都不同步
    float phase = dot(positionWS, float3(0.41, 0.27, 0.83));

    // ---------- 整树摇摆 ----------
    float t = _Time.y * _WindSpeed;
    float sway = sin(t + phase) * 0.65 + sin(t * 1.73 + phase * 1.31) * 0.35;
    float3 dirWS = normalize(float3(_WindDirection.x, 0.0, _WindDirection.y) + 1e-5);
    float3 offsetWS = dirWS * (sway * _WindStrength * heave);

    // ---------- 叶片抖动 ----------
    float flutterMask = heave;
    #ifdef _VERTEX_COLORS
    // 顶点色 B：0 表示完全不动的部位（树干、枝条根部）
    flutterMask *= vertexColor.b;
    #endif

    float ft = _Time.y * _FlutterSpeed;
    float3 fp = positionOS * _FlutterFrequency + phase;
    float f1 = sin(ft + fp.x) * cos(ft * 1.37 + fp.y);
    float f2 = sin(ft * 0.83 + fp.z) * 0.5;
    // 法线方向做主抖动，切向做副抖动，避免所有叶片朝同一方向平移
    float3 tangentWS = normalize(cross(normalWS, dirWS) + float3(1e-4, 0.0, 0.0));
    offsetWS += (normalWS * f1 + tangentWS * f2) * (flutterMask * _FlutterStrength);

    return offsetWS;
}

float3 ApplyFoliageWind(float3 positionOS, half4 vertexColor, float3 normalOS)
{
    return TransformObjectToWorld(positionOS) + GetFoliageWindOffset(positionOS, vertexColor, normalOS);
}

// ------------------------------------------------------------
// 卡片摆位：billboard（面朝相机）+ 每卡片缩放
//   pivotOS 由网格 uv3 烘入，一个四边形一个中心。
//   角点直接由 uv 还原（每张卡片的 uv 都是 0..1），所以不用再存角点坐标。
// ------------------------------------------------------------
float3 GetFoliageVertexWS(float3 positionOS, float3 normalOS, float2 uv, float4 pivotOS, half4 vertexColor)
{
    float3 pivot  = pivotOS.xyz;
    float3 offset = positionOS - pivot;
    float3 windWS = GetFoliageWindOffset(pivot, vertexColor, normalOS);

    #ifdef _BILLBOARD
    {
        float3 pivotWS = TransformObjectToWorld(pivot) + windWS;

        // pivotOS.w = 该卡片的半边尺寸（烘焙时算好），_CardScale 直接缩放
        float halfSide = pivotOS.w * _CardScale;
        float2 corner  = (uv - 0.5) * 2.0;

        float3 fwd = normalize(_WorldSpaceCameraPos - pivotWS);
        // 球面：直接用相机基；圆柱：保持竖直，只绕 Y 轴朝向相机
        float3 rightS = normalize(UNITY_MATRIX_V._m00_m01_m02);
        float3 upS    = normalize(UNITY_MATRIX_V._m10_m11_m12);
        float3 rightC = normalize(cross(float3(0, 1, 0), fwd) + float3(1e-4, 0, 0));
        float3 rightWS = normalize(lerp(rightC, rightS, _BillboardSpherical));
        float3 upWS    = normalize(lerp(float3(0, 1, 0), upS, _BillboardSpherical));

        return pivotWS + rightWS * (corner.x * halfSide) + upWS * (corner.y * halfSide);
    }
    #else
    {
        float3 posOS = pivot + offset * _CardScale;
        return TransformObjectToWorld(posOS) + windWS;
    }
    #endif
}

// ------------------------------------------------------------
// 树冠渐变：对应 UE 里的顶点色 R/G 两路渐变
//   x：下 → 上（决定受光色偏）
//   y：树冠内侧 → 外侧（决定内部压暗）
// 没刷顶点色时用对象空间高度和到树冠中心的距离近似，开箱即用。
// ------------------------------------------------------------
half2 GetFoliageGradients(float3 positionOS, half4 vertexColor)
{
    #ifdef _VERTEX_COLORS
    return vertexColor.rg;
    #else
    half heightGrad = saturate((positionOS.y - _CanopyBottomY) / max(_CanopyTopY - _CanopyBottomY, 1e-3));
    float3 toCenter = positionOS - _CanopyCenter.xyz;
    half outerGrad = saturate(length(toCenter) / max(_CanopyRadius, 1e-3));
    return half2(heightGrad, outerGrad);
    #endif
}

#endif // STYLIZED_FOLIAGE_COMMON_INCLUDED
