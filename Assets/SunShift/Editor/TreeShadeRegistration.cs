using UnityEditor;
using UnityEngine;

namespace SunShift.Editor
{
    internal static class TreeShadeRegistration
    {
        internal const string ModelPath = "Assets/SunShift/Meshes/Scene/SM_Tree/SM_Tree_A_03.fbx";
        internal const string ShadeMeshPath = "Assets/SunShift/Meshes/Scene/TreeShadeMesh.asset";

        // The same local-space mesh is shared by imported trees and unpacked copies.
        internal static void AddToTree(MeshFilter tree, Mesh shadeMesh, bool recordUndo)
        {
            if (shadeMesh == null || !tree.TryGetComponent<MeshRenderer>(out _)) return;
            int layer = LayerMask.NameToLayer(SunShiftPrototype.TreeShadowLayer);
            if (layer < 0) return;
            foreach (Transform child in tree.transform)
                if (child.gameObject.layer == layer && child.TryGetComponent<MeshCollider>(out var existing)
                    && existing.sharedMesh == shadeMesh) return;

            var shadow = new GameObject("Tree Shade", typeof(MeshCollider));
            shadow.transform.SetParent(tree.transform, false);
            shadow.layer = layer;
            var collider = shadow.GetComponent<MeshCollider>();
            collider.excludeLayers = ~0;
            collider.sharedMesh = shadeMesh;
            if (recordUndo) Undo.RegisterCreatedObjectUndo(shadow, "添加树影检测");
        }

        internal static void ConfigureSceneTrees(SunShiftPrototype city)
        {
            var shadeMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShadeMeshPath);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (shadeMesh == null || model == null) return;
            var treeMesh = model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
            foreach (var root in city.gameObject.scene.GetRootGameObjects())
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh == treeMesh) AddToTree(filter, shadeMesh, true);
        }
    }
}
