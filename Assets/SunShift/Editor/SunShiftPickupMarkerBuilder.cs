using UnityEditor;
using UnityEngine;

namespace SunShift.Editor
{
    public static class SunShiftPickupMarkerBuilder
    {
        const string Folder = "Assets/SunShift/UI";

        [MenuItem("Sun Shift/美化选中送达点")]
        public static void BuildDestinationSelected()
        {
            if (Selection.activeGameObject != null) BuildDestination(Selection.activeGameObject.transform);
        }

        public static void BuildDestination(Transform target)
        {
            if (target == null || target.GetComponent<BoxCollider>() == null) return;
            Undo.RegisterFullObjectHierarchyUndo(target.gameObject, "Style destination marker");
            var renderer = target.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.enabled = false;
            target.GetComponent<BoxCollider>().isTrigger = true;
            var old = target.Find("Destination Visual");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var visual = new GameObject("Destination Visual").transform;
            Undo.RegisterCreatedObjectUndo(visual.gameObject, "Style destination marker");
            visual.SetParent(target, false);
            var mint = Material("Destination Mint", new Color(.1f, .9f, .74f));
            var white = Material("Pickup Cream", new Color(1, .94f, .72f));
            var ring = new GameObject("Arrival Ring", typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(visual, false);
            ring.transform.localPosition = Vector3.up * .035f;
            ring.GetComponent<MeshFilter>().sharedMesh = Ring();
            ring.GetComponent<MeshRenderer>().sharedMaterial = mint;
            var flag = new GameObject("Floating Destination").transform;
            flag.SetParent(visual, false);
            flag.localPosition = Vector3.up * .65f;
            Part(flag, "Pole", new Vector3(-.12f, 0, 0), new Vector3(.025f, .48f, .025f), white);
            Part(flag, "Flag", new Vector3(.025f, .12f, 0), new Vector3(.28f, .2f, .035f), mint);
            Part(flag, "Check Short", new Vector3(-.015f, .105f, -.025f), new Vector3(.025f, .075f, .018f), white);
            flag.Find("Check Short").localRotation = Quaternion.Euler(0, 0, 40);
            Part(flag, "Check Long", new Vector3(.04f, .125f, -.025f), new Vector3(.025f, .125f, .018f), white);
            flag.Find("Check Long").localRotation = Quaternion.Euler(0, 0, -40);
            var marker = target.GetComponent<SunShiftPickupMarker>();
            if (marker == null) marker = Undo.AddComponent<SunShiftPickupMarker>(target.gameObject);
            marker.floatingBag = flag;
            EditorUtility.SetDirty(marker);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        }

        [MenuItem("Sun Shift/美化选中取餐点")]
        public static void Build()
        {
            var target = Selection.activeGameObject;
            if (target == null || target.GetComponent<BoxCollider>() == null) return;
            Undo.RegisterFullObjectHierarchyUndo(target, "Style pickup marker");
            var renderer = target.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.enabled = false;
            target.GetComponent<BoxCollider>().isTrigger = true;
            var old = target.transform.Find("Pickup Visual");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var visual = new GameObject("Pickup Visual").transform;
            Undo.RegisterCreatedObjectUndo(visual.gameObject, "Style pickup marker");
            visual.SetParent(target.transform, false);
            var gold = Material("Pickup Gold", new Color(1f, .68f, .05f));
            var dark = Material("Pickup Ink", new Color(.12f, .17f, .22f));
            var cream = Material("Pickup Cream", new Color(1f, .94f, .72f));
            var ring = new GameObject("Ground Ring", typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(visual, false);
            ring.transform.localPosition = Vector3.up * .035f;
            ring.GetComponent<MeshFilter>().sharedMesh = Ring();
            ring.GetComponent<MeshRenderer>().sharedMaterial = gold;
            var bag = new GameObject("Floating Takeaway").transform;
            bag.SetParent(visual, false);
            bag.localPosition = Vector3.up * .65f;
            Part(bag, "Bag", new Vector3(0, 0, 0), new Vector3(.28f, .29f, .19f), gold);
            Part(bag, "Handle Left", new Vector3(-.065f, .19f, 0), new Vector3(.025f, .09f, .025f), cream);
            Part(bag, "Handle Right", new Vector3(.065f, .19f, 0), new Vector3(.025f, .09f, .025f), cream);
            Part(bag, "Handle Top", new Vector3(0, .235f, 0), new Vector3(.155f, .025f, .025f), cream);
            Part(bag, "Front Label", new Vector3(0, 0, -.098f), new Vector3(.16f, .09f, .008f), dark);
            Part(bag, "Label Stripe", new Vector3(0, 0, -.104f), new Vector3(.09f, .018f, .008f), cream);
            var marker = target.GetComponent<SunShiftPickupMarker>();
            if (marker == null) marker = Undo.AddComponent<SunShiftPickupMarker>(target);
            marker.floatingBag = bag;
            EditorUtility.SetDirty(marker);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(target.scene);
        }

        static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Material Material(string name, Color color)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Mesh Ring()
        {
            string path = Folder + "/Pickup Ring.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            const int count = 64;
            var vertices = new Vector3[count * 4];
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float start = i * Mathf.PI * 2 / count;
                float end = (i + .82f) * Mathf.PI * 2 / count;
                vertices[i * 4] = new Vector3(Mathf.Cos(start), 0, Mathf.Sin(start)) * .49f;
                vertices[i * 4 + 1] = new Vector3(Mathf.Cos(start), 0, Mathf.Sin(start)) * .44f;
                vertices[i * 4 + 2] = new Vector3(Mathf.Cos(end), 0, Mathf.Sin(end)) * .44f;
                vertices[i * 4 + 3] = new Vector3(Mathf.Cos(end), 0, Mathf.Sin(end)) * .49f;
                int v = i * 4;
                int t = i * 6;
                indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
                indices[t + 3] = v; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Pickup Ring", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
