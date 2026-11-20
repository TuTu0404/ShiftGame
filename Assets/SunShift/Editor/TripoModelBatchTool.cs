using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 批量处理 Assets/TripoModels 下的模型：
///   1. 法线改为「按角度计算」，平滑角 60°
///   2. 材质 shader 改为 SunShift/Toon Lit（保留 _BaseMap / _BaseColor）
/// </summary>
public static class TripoModelBatchTool
{
    const string RootFolder   = "Assets/TripoModels";
    const string TargetShader = "SunShift/Toon Lit";
    const float  SmoothAngle  = 60f;

    [MenuItem("Tools/模型/批量设置 Tripo 模型（法线60 + ToonLit）")]
    public static void Run()
    {
        var shader = Shader.Find(TargetShader);
        if (shader == null)
        {
            Debug.LogError($"[Tripo批量] 找不到 shader：{TargetShader}");
            return;
        }

        if (!AssetDatabase.IsValidFolder(RootFolder))
        {
            Debug.LogError($"[Tripo批量] 文件夹不存在：{RootFolder}");
            return;
        }

        var report = new StringBuilder();
        report.AppendLine("[Tripo批量] 开始处理 " + RootFolder);

        // ---------- 1. 模型导入设置：按角度计算法线 ----------
        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { RootFolder });
        int modelCount = 0;

        foreach (string guid in modelGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase))
                continue;

            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            importer.importNormals          = ModelImporterNormals.Calculate;
            importer.normalSmoothingSource  = ModelImporterNormalSmoothingSource.FromAngle;
            importer.normalSmoothingAngle   = SmoothAngle;
            importer.SaveAndReimport();

            modelCount++;
            report.AppendLine($"  法线  {path}  → Calculate / FromAngle / {SmoothAngle}°");
        }

        // ---------- 2. 材质 shader 改为 ToonLit ----------
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { RootFolder });
        int matCount = 0;

        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            if (mat.shader == shader)
            {
                report.AppendLine($"  材质  {path}  已是 ToonLit，跳过");
                continue;
            }

            // 换 shader 前先取出贴图与颜色，换完再写回
            Texture baseMap = null;
            Color   baseCol = Color.white;
            Vector2 tiling  = Vector2.one;
            Vector2 offset  = Vector2.zero;

            if (mat.HasProperty("_BaseMap"))
            {
                baseMap = mat.GetTexture("_BaseMap");
                tiling  = mat.GetTextureScale("_BaseMap");
                offset  = mat.GetTextureOffset("_BaseMap");
            }
            if (mat.HasProperty("_BaseColor"))
                baseCol = mat.GetColor("_BaseColor");

            mat.shader = shader;

            if (baseMap != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTextureScale("_BaseMap", tiling);
                mat.SetTextureOffset("_BaseMap", offset);
            }
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", baseCol);

            EditorUtility.SetDirty(mat);
            matCount++;
            report.AppendLine($"  材质  {path}  → {TargetShader}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        report.AppendLine($"[Tripo批量] 完成：模型 {modelCount} 个，材质 {matCount} 个");
        Debug.Log(report.ToString());
    }
}