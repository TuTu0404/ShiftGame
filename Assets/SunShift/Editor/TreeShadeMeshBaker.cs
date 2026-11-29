using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    // Static physics silhouette of this model's ShadowCaster pass (the pass omits BILLBOARD).
    public static class TreeShadeMeshBaker
    {
        const string Source = "Assets/SunShift/Meshes/Scene/SM_Tree/SM_Tree_A_03.fbx";
        const string LeafMaterial = "Assets/SunShift/Materials/SM_Tree/SM_Tree_A_03-default_material.mat";
        const string Output = "Assets/SunShift/Meshes/Scene/TreeShadeMesh.asset";
        const int Cells = 10, Samples = 16;

        [MenuItem("Sun Shift/Debug/重新烘焙行道树遮光网格")]
        public static void Bake()
        {
            var model = AssetDatabase.LoadAllAssetsAtPath(Source).OfType<Mesh>().Single();
            var leaves = AssetDatabase.LoadAssetAtPath<Material>(LeafMaterial);
            var rectangles = ReadMask(leaves);
            var verts = new List<Vector3>();
            var indices = new List<int>();
            var vertexIds = new Dictionary<Vector3, int>();
            var patterns = new Dictionary<int, List<Vector2>>();
            float scale = leaves.GetFloat("_CardScale");
            using (var data = MeshUtility.AcquireReadOnlyMeshData(model))
            using (var pos = new NativeArray<Vector3>(model.vertexCount, Allocator.Temp))
            using (var uv = new NativeArray<Vector2>(model.vertexCount, Allocator.Temp))
            using (var pivot = new NativeArray<Vector4>(model.vertexCount, Allocator.Temp))
            {
                data[0].GetVertices(pos);
                data[0].GetUVs(0, uv);
                data[0].GetUVs(2, pivot);
                for (int sub = 0; sub < model.subMeshCount; sub++)
                using (var src = new NativeArray<int>((int)model.GetIndexCount(sub), Allocator.Temp))
                {
                    data[0].GetIndices(src, sub);
                    for (int i = 0; i < src.Length; i += 3)
                    {
                        int a = src[i], b = src[i+1], c = src[i+2];
                        if (sub == 0)
                        {
                            Face(Vertex(pos[a], verts, vertexIds), Vertex(pos[b], verts, vertexIds),
                                Vertex(pos[c], verts, vertexIds), indices);
                            continue;
                        }

                        Vector2 ua = uv[a], ub = uv[b], uc = uv[c];
                        int key = Corner(ua) * 16 + Corner(ub) * 4 + Corner(uc);
                        if (!patterns.TryGetValue(key, out var region))
                            patterns.Add(key, region = ClipMask(rectangles, ua, ub, uc));
                        Vector3 va = Vector3.LerpUnclamped((Vector3)pivot[a], pos[a], scale);
                        Vector3 vb = Vector3.LerpUnclamped((Vector3)pivot[b], pos[b], scale);
                        Vector3 vc = Vector3.LerpUnclamped((Vector3)pivot[c], pos[c], scale);
                        float determinant = Cross(ub-ua, uc-ua);
                        for (int j = 0; j < region.Count; j += 3)
                        {
                            int Map(Vector2 point)
                            {
                                Vector2 d = point - ua;
                                Vector3 p = va + (vb-va) * (Cross(d, uc-ua) / determinant)
                                    + (vc-va) * (Cross(ub-ua, d) / determinant);
                                return Vertex(p, verts, vertexIds);
                            }
                            Face(Map(region[j]), Map(region[j+1]), Map(region[j+2]), indices);
                        }
                    }
                }
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Output);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = "TreeShadeMesh" };
            mesh.Clear();
            mesh.indexFormat = verts.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetTriangles(indices, 0);
            if (create) AssetDatabase.CreateAsset(mesh, Output);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            Debug.Log($"树影已烘焙：{verts.Count} 顶点，{indices.Count / 3} 个双面总三角形");
        }

        static int Vertex(Vector3 p, List<Vector3> verts, Dictionary<Vector3, int> ids)
        {
            if (ids.TryGetValue(p, out int id)) return id;
            ids[p] = id = verts.Count;
            verts.Add(p);
            return id;
        }

        static void Face(int a, int b, int c, List<int> triangles)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(c); triangles.Add(b); triangles.Add(a);
        }

        static int Corner(Vector2 p) => (p.x > .5f ? 1 : 0) + (p.y > .5f ? 2 : 0);
        static float Cross(Vector2 a, Vector2 b) => a.x*b.y - a.y*b.x;

        // Each leaf triangle occupies half of the UV square. The two halves of a bent
        // card must be interpolated independently to preserve its imported shape.
        static List<Vector2> ClipMask(List<Rect> rectangles, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2[] corners = { a, b, c };
            int k = Array.FindIndex(corners, p => corners.Any(q => p.x != q.x && p.y != q.y));
            Vector2 u = corners[k], v = corners.First(q => q.x != u.x && q.y != u.y);
            Vector2 inside = corners.First(q => q != u && q != v);
            float sign = Mathf.Sign(Cross(v-u, inside-u));
            float Distance(Vector2 p) => sign * Cross(v-u, p-u);
            var result = new List<Vector2>();
            foreach (var r in rectangles)
            {
                Vector2[] box = {r.min, new Vector2(r.xMax,r.yMin), r.max, new Vector2(r.xMin,r.yMax)};
                var clipped = new List<Vector2>(5);
                for (int j = 0; j < box.Length; j++)
                {
                    Vector2 start = box[(j+3)%4], end = box[j];
                    float ds = Distance(start), de = Distance(end);
                    if ((ds < 0 && de > 0) || (ds > 0 && de < 0))
                        clipped.Add(Vector2.LerpUnclamped(start, end, ds/(ds-de)));
                    if (de >= 0) clipped.Add(end);
                }
                for (int j = 2; j < clipped.Count; j++)
                {
                    if (Mathf.Abs(Cross(clipped[j-1]-clipped[0],clipped[j]-clipped[0])) < .00001f) continue;
                    result.Add(clipped[0]); result.Add(clipped[j-1]); result.Add(clipped[j]);
                }
            }
            return result;
        }

        static List<Rect> ReadMask(Material mat)
        {
            // Read the imported texture in shader sample space, including sRGB decoding,
            // without changing its import settings. Retain cells with majority coverage.
            int size = Cells * Samples;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            var mask = new bool[Cells,Cells];
            try
            {
                Graphics.Blit(mat.GetTexture("_BaseMap"), rt, mat.GetTextureScale("_BaseMap"), mat.GetTextureOffset("_BaseMap"));
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0,0,size,size),0,0);
                var pixels = image.GetPixels32();
                float mix = mat.GetFloat("_MaskFromRGB");
                float alpha = mat.GetColor("_BaseColor").a, cutoff = mat.GetFloat("_Cutoff");
                for (int y = 0; y < Cells; y++)
                for (int x = 0; x < Cells; x++)
                {
                    int covered = 0;
                    for (int j = 0; j < Samples; j++)
                    for (int i = 0; i < Samples; i++)
                    {
                        Color p = pixels[(y*Samples+j)*size+x*Samples+i];
                        if (Mathf.Lerp(p.a, p.grayscale, mix)*alpha >= cutoff) covered++;
                    }
                    mask[x,y] = covered*2 >= Samples*Samples;
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }

            // Merge contiguous cells before instancing the UV shape across thousands of cards.
            var rectangles = new List<Rect>();
            for (int y = 0; y < Cells; y++)
            for (int x = 0; x < Cells; x++)
            {
                if (!mask[x,y]) continue;
                int right = x+1, top = y+1;
                while (right < Cells && mask[right,y]) right++;
                while (top < Cells && Enumerable.Range(x, right-x).All(i => mask[i,top])) top++;
                for (int j=y; j<top; j++) for (int i=x; i<right; i++) mask[i,j]=false;
                rectangles.Add(Rect.MinMaxRect((float)x/Cells, (float)y/Cells, (float)right/Cells, (float)top/Cells));
            }
            return rectangles;
        }
    }
}

