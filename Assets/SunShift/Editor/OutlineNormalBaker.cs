using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 把「跨接缝的平均法线」烘焙进顶点色，供描边 Pass 外扩使用。
///
/// 为什么需要：硬边 / UV 接缝处的顶点在 Mesh 里是被拆开的，
/// 每个拆分顶点只有自己那一侧的法线。沿各自法线外扩时，
/// 相邻面会朝不同方向走，壳就裂开 —— 这就是描边断边。
///
/// 做法：按位置把顶点焊接成「空间点」，对每个空间点累加所有相邻面的
/// 面法线（未归一化叉积 = 面积加权），归一化后写入顶点色。
/// 这样同一空间位置的所有拆分顶点拿到的是同一个方向，外扩后严丝合缝。
///
/// 顶点色编码：color.rgb = normal * 0.5 + 0.5（因为顶点色是 0~1）
/// </summary>
public static class OutlineNormalBaker
{
    const string OutputFolder = "Assets/SunShift/Meshes/Outline";

    [MenuItem("Tools/模型/烘焙描边平滑法线", false, 20)]
    static void BakeSelected()
    {
        var targets = CollectTargets();
        if (targets.Count == 0)
        {
            EditorUtility.DisplayDialog("烘焙描边法线",
                "请先选中场景里的模型，或 Project 窗口里的 Mesh 资产。", "好");
            return;
        }

        EnsureFolder();

        int done = 0;
        try
        {
            for (int i = 0; i < targets.Count; i++)
            {
                var (renderer, srcMesh) = targets[i];
                EditorUtility.DisplayProgressBar("烘焙描边法线",
                    srcMesh.name, (float)i / targets.Count);

                Mesh baked = Bake(srcMesh, 1e-5f);
                if (baked == null) continue;

                string path = AssetDatabase.GenerateUniqueAssetPath(
                    $"{OutputFolder}/{Sanitize(srcMesh.name)}_outline.asset");
                AssetDatabase.CreateAsset(baked, path);
                AssetDatabase.SaveAssets();

                if (renderer != null)
                {
                    Undo.RecordObject(renderer, "Bake Outline Normal");
                    AssignMesh(renderer, baked);
                    EditorUtility.SetDirty(renderer);
                }

                Debug.Log($"[描边法线] {srcMesh.name} → {path}" +
                          $"（顶点 {srcMesh.vertexCount} → {baked.vertexCount}）");
                done++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("烘焙描边法线",
            $"完成 {done} 个。\n\n" +
            "材质上勾选 Outline → Use Baked Smooth Normal 即可生效。", "好");
    }

    // ------------------------------------------------------------------
    //  核心
    // ------------------------------------------------------------------

    public static Mesh Bake(Mesh src, float weldEpsilon)
    {
        if (src == null || src.vertexCount == 0) return null;

        Vector3[] verts = src.vertices;
        int vCount = verts.Length;

        // ---- 1. 位置量化焊接：同一空间位置 → 同一个 spatialId ----
        var map = new Dictionary<Vector3Int, int>(vCount);
        int[] spatialId = new int[vCount];
        var spatialPos = new List<Vector3>(vCount);

        for (int i = 0; i < vCount; i++)
        {
            var key = new Vector3Int(
                Mathf.RoundToInt(verts[i].x / weldEpsilon),
                Mathf.RoundToInt(verts[i].y / weldEpsilon),
                Mathf.RoundToInt(verts[i].z / weldEpsilon));

            if (!map.TryGetValue(key, out int id))
            {
                id = spatialPos.Count;
                map.Add(key, id);
                spatialPos.Add(verts[i]);
            }
            spatialId[i] = id;
        }

        // ---- 2. 参考法线：每个空间点上原始顶点法线的平均 ----
        // 两个用途：① 修正绕序不一致的面 ② 退化时的兜底方向
        Vector3[] normals = src.normals;
        bool hasNormals = normals != null && normals.Length == vCount;

        Vector3[] refNormal = new Vector3[spatialPos.Count];
        if (hasNormals)
        {
            for (int i = 0; i < vCount; i++)
                refNormal[spatialId[i]] += normals[i];

            for (int i = 0; i < refNormal.Length; i++)
            {
                float len = refNormal[i].magnitude;
                refNormal[i] = len > 1e-12f ? refNormal[i] / len : Vector3.zero;
            }
        }

        // ---- 3. 累加面法线（未归一化叉积自带面积权重）----
        Vector3[] accum = new Vector3[spatialPos.Count];

        for (int s = 0; s < src.subMeshCount; s++)
        {
            int[] tris = src.GetTriangles(s);
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);

                // 绕序不一致时面法线会朝内，正反面互相抵消会让平均法线退化成零。
                // 先对齐到参考法线再累加。
                Vector3 r = refNormal[spatialId[a]];
                if (r != Vector3.zero && Vector3.Dot(n, r) < 0f) n = -n;

                accum[spatialId[a]] += n;
                accum[spatialId[b]] += n;
                accum[spatialId[c]] += n;
            }
        }

        // ---- 4. 归一化，退化时回退到参考法线 ----
        int degenerate = 0;
        for (int i = 0; i < accum.Length; i++)
        {
            float len = accum[i].magnitude;
            if (len > 1e-12f)
            {
                accum[i] /= len;
            }
            else
            {
                degenerate++;
                accum[i] = refNormal[i] != Vector3.zero ? refNormal[i] : Vector3.up;
            }
        }

        if (degenerate > 0)
        {
            Debug.LogWarning($"[描边法线] {src.name}：{degenerate} 个空间点法线退化" +
                             "（薄壁或零面积面），已回退到原始法线。");
        }

        // ---- 5. 编码进顶点色 ----
        var colors = new Color[vCount];
        for (int i = 0; i < vCount; i++)
        {
            Vector3 n = accum[spatialId[i]];
            colors[i] = new Color(n.x * 0.5f + 0.5f,
                                  n.y * 0.5f + 0.5f,
                                  n.z * 0.5f + 0.5f, 1f);
        }

        // ---- 6. 复制一份再改（导入的 Mesh 是只读资产）----
        Mesh dst = Object.Instantiate(src);
        dst.name = src.name + "_outline";
        dst.colors = colors;
        dst.RecalculateBounds();
        return dst;
    }

    // ------------------------------------------------------------------
    //  辅助
    // ------------------------------------------------------------------

    static List<(Renderer, Mesh)> CollectTargets()
    {
        var list = new List<(Renderer, Mesh)>();

        foreach (var go in Selection.gameObjects)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = r switch
                {
                    SkinnedMeshRenderer smr => smr.sharedMesh,
                    MeshRenderer mr when mr.TryGetComponent(out MeshFilter mf) => mf.sharedMesh,
                    _ => null
                };
                if (m != null) list.Add((r, m));
            }
        }

        if (list.Count == 0)
        {
            foreach (var obj in Selection.objects)
            {
                if (obj is Mesh m) list.Add((null, m));
            }
        }

        return list;
    }

    static void AssignMesh(Renderer r, Mesh m)
    {
        switch (r)
        {
            case SkinnedMeshRenderer smr:
                smr.sharedMesh = m;
                break;
            case MeshRenderer mr when mr.TryGetComponent(out MeshFilter mf):
                mf.sharedMesh = m;
                break;
        }
    }

    static void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(OutputFolder)) return;

        string parent = "Assets";
        foreach (string part in OutputFolder.Split('/'))
        {
            if (part == "Assets") continue;
            string next = parent + "/" + part;
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(parent, part);
            parent = next;
        }
    }

    static string Sanitize(string name)
    {
        foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }
}