using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    // Rebuilds the selected placeholder into a cast-iron manhole: recessed void, segmented rim,
    // hinged cover with grip bars, and a SunShiftSewer component wired to the city controller.
    public static class SunShiftSewerBuilder
    {
        const string MaterialFolder = "Assets/SunShift/Materials/";

        [MenuItem("Sun Shift/Build Sewer Cover From Selection")]
        public static void BuildFromSelection()
        {
            var target = Selection.activeGameObject;
            if (target == null)
            {
                EditorUtility.DisplayDialog("Sewer", "Select the placeholder object first.", "OK");
                return;
            }
            Build(target);
        }

        public static void Build(GameObject root)
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Sun Shift: stop Play mode before rebuilding the sewer.");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(root, "Build Sewer Cover");

            foreach (var filter in root.GetComponents<MeshFilter>()) Undo.DestroyObjectImmediate(filter);
            foreach (var renderer in root.GetComponents<MeshRenderer>()) Undo.DestroyObjectImmediate(renderer);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(root.transform.GetChild(i).gameObject);

            // The placeholder sits on the street, but its own collider must not catch the ground probe.
            var colliders = root.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            Physics.SyncTransforms();
            Vector3 origin = root.transform.position;
            float groundY = origin.y;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(origin.x, origin.y + 30f, origin.z), Vector3.down, out hit, 120f,
                    ~SunShiftPrototype.TreeShadowMask, QueryTriggerInteraction.Ignore))
                groundY = hit.point.y;
            // The placeholder capsule collider is not part of the authored walk/shadow lists, so it is
            // dropped rather than left standing waist high over the new cover.
            for (int i = 0; i < colliders.Length; i++) Undo.DestroyObjectImmediate(colliders[i]);

            root.transform.SetPositionAndRotation(new Vector3(origin.x, groundY, origin.z), Quaternion.identity);
            root.transform.localScale = Vector3.one;

            var iron = Material("Sewer Iron", new Color(.20f, .21f, .22f), .35f, .75f);
            var rim = Material("Sewer Rim", new Color(.42f, .43f, .42f), .12f, .30f);
            var voidMat = Material("Sewer Void", new Color(.02f, .02f, .02f), .05f, 0f);

            var t = root.transform;

            // Recessed opening: a black disc reads as depth without cutting the street mesh.
            Dish(t, "Sewer_Void", new Vector3(0f, .015f, 0f), 1.24f, .03f, voidMat);

            // Segmented cast-iron rim around the opening.
            const int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var pos = new Vector3(Mathf.Cos(a) * .68f, .045f, Mathf.Sin(a) * .68f);
                // Local X must run along the tangent, so the blocks form a ring instead of spokes.
                var rot = Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 90f, 0f);
                Block(t, "Sewer_Rim_" + i, pos, new Vector3(.30f, .09f, .12f), rim, rot);
            }

            // Hinged cover so the lid can swing clear for the entry animation.
            var hinge = new GameObject("Sewer_Lid_Hinge").transform;
            hinge.SetParent(t, false);
            hinge.localPosition = new Vector3(.70f, .02f, 0f);
            Undo.RegisterCreatedObjectUndo(hinge.gameObject, "Build Sewer Cover");

            Block(hinge, "Sewer_Hinge_Knuckle", new Vector3(0f, .04f, 0f), new Vector3(.11f, .14f, .34f), iron,
                Quaternion.identity);

            Dish(hinge, "Sewer_Lid", new Vector3(-.70f, .05f, 0f), 1.28f, .06f, iron);
            for (int i = 0; i < 3; i++)
                Block(hinge, "Sewer_Lid_Grip_" + i, new Vector3(-.70f, .085f, 0f), new Vector3(.86f, .02f, .09f),
                    rim, Quaternion.Euler(0f, i * 60f, 0f));
            Dish(hinge, "Sewer_Lid_Hub", new Vector3(-.70f, .085f, 0f), .22f, .03f, rim);

            var sewer = root.GetComponent<SunShiftSewer>();
            if (sewer == null) sewer = Undo.AddComponent<SunShiftSewer>(root);
            sewer.hinge = hinge;
            sewer.lidAngle = 100f;
            if (sewer.city == null) sewer.city = Object.FindObjectOfType<SunShiftPrototype>();

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("Sun Shift: sewer cover built at " + root.transform.position + " (F to enter, WASD to leave while shaded).", root);
        }

        static GameObject Dish(Transform parent, string name, Vector3 localPosition, float diameter, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(diameter, height * .5f, diameter);
            Dress(go, material);
            return go;
        }

        static GameObject Block(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = rotation;
            go.transform.localScale = size;
            Dress(go, material);
            return go;
        }

        static void Dress(GameObject go, Material material)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            // The cover must never shade itself: that would make the exit rule trivially true.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Undo.RegisterCreatedObjectUndo(go, "Build Sewer Cover");
        }

        static Material Material(string name, Color color, float smoothness, float metallic)
        {
            string path = MaterialFolder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
