using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SunShift.Editor;

// 导入树模型时，把每张叶片卡片的中心与半边尺寸烘到 uv3（shader 里的 TEXCOORD2）。
// SunShift/Stylized Foliage 的 billboard 与 Card Scale 都靠这份数据，
// 烘进导入网格后，从 Project 里直接拖模型出来就能得到和场景里一致的效果。
// 只处理下面这一个目录，其它模型完全不受影响。
public class FoliageCardPivotImporter : AssetPostprocessor
{
    const string TargetFolder = "Assets/SunShift/Meshes/Scene/SM_Tree/";

    void OnPostprocessModel(GameObject model)
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(TargetFolder)) return;

        Mesh shadeMesh = null;
        if (path == TreeShadeRegistration.ModelPath)
        {
            context.DependsOnArtifact(TreeShadeRegistration.ShadeMeshPath);
            shadeMesh = AssetDatabase.LoadAssetAtPath<Mesh>(TreeShadeRegistration.ShadeMeshPath);
        }
        foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
        {
            Bake(mf.sharedMesh);
            if (shadeMesh != null) TreeShadeRegistration.AddToTree(mf, shadeMesh, false);
        }

        foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            Bake(smr.sharedMesh);
    }

    static void Bake(Mesh mesh)
    {
        if (mesh == null) return;

        Vector3[] verts = mesh.vertices;
        Vector2[] uvs = mesh.uv;
        if (verts.Length == 0 || uvs.Length != verts.Length) return;

        // 默认每点的 pivot = 自身、halfSide = 1，非卡片几何不受影响
        Vector4[] pivots = new Vector4[verts.Length];
        for (int i = 0; i < verts.Length; i++)
            pivots[i] = new Vector4(verts[i].x, verts[i].y, verts[i].z, 1f);

        // 按「连续 4 个顶点」分组，再用 uv 四个角 + 空间范围校验。
        // 不依赖三角形索引顺序，导入阶段的索引buffer重排不会影响结果。
        int baked = 0;
        int i2 = 0;
        while (i2 + 3 < verts.Length)
        {
            Vector3 ctr;
            float half;
            if (TryCard(i2, verts, uvs, out ctr, out half))
            {
                Vector4 p = new Vector4(ctr.x, ctr.y, ctr.z, half);
                pivots[i2] = p;
                pivots[i2 + 1] = p;
                pivots[i2 + 2] = p;
                pivots[i2 + 3] = p;
                baked++;
                i2 += 4;
            }
            else
            {
                i2++;
            }
        }

        if (baked == 0) return;
        mesh.SetUVs(2, new List<Vector4>(pivots));
    }

    static bool TryCard(int start, Vector3[] verts, Vector2[] uvs, out Vector3 ctr, out float half)
    {
        ctr = Vector3.zero;
        half = 0f;

        bool[] seen = new bool[4];
        for (int c = 0; c < 4; c++)
        {
            Vector2 uv = uvs[start + c];
            if (!Near(uv.x, 0f) && !Near(uv.x, 1f)) return false;
            if (!Near(uv.y, 0f) && !Near(uv.y, 1f)) return false;

            int slot = (uv.x > 0.5f ? 1 : 0) + (uv.y > 0.5f ? 2 : 0);
            if (seen[slot]) return false;
            seen[slot] = true;
        }

        Vector3 c0 = verts[start];
        Vector3 c1 = verts[start + 1];
        Vector3 c2 = verts[start + 2];
        Vector3 c3 = verts[start + 3];

        float span = Mathf.Max(
            Mathf.Max(Vector3.Distance(c0, c1), Vector3.Distance(c1, c2)),
            Mathf.Max(Vector3.Distance(c2, c3), Vector3.Distance(c3, c0)));
        if (span > 1.5f) return false;

        ctr = (c0 + c1 + c2 + c3) * 0.25f;
        float radius = ((c0 - ctr).magnitude + (c1 - ctr).magnitude
                      + (c2 - ctr).magnitude + (c3 - ctr).magnitude) * 0.25f;
        half = radius * 0.70710678f;
        return true;
    }

    static bool Near(float v, float target)
    {
        return Mathf.Abs(v - target) < 0.02f;
    }
}
