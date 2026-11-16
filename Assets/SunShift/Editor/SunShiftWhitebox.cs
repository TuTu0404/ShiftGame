using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    // Shared whitebox primitives: unit cubes with world-scaled UVs so the 1m checker keeps its scale,
    // saved as mesh assets, plus the three city materials. Used by the district extension so the new
    // blocks read exactly like the original massing instead of a second art style.
    public static class SunShiftWhitebox
    {
        const string Root = "Assets/SunShift/";
        public const string UndoLabel = "Extend City Whitebox";

        static Material massing;
        static Material lot;
        static Material ground;

        // White massing used for every building volume.
        public static Material Massing
        {
            get { return massing != null ? massing : (massing = Mat("City White Massing", new Color(.87f, .87f, .87f))); }
        }

        // Flat grey used for block ground slabs.
        public static Material Lot
        {
            get { return lot != null ? lot : (lot = Mat("City Block Ground", new Color(.63f, .64f, .65f))); }
        }

        static readonly string[] MassingNames = { "City White Massing", "City White Massing Pale", "City White Massing Deep" };
        static readonly float[] MassingShades = { .87f, .95f, .75f };
        static readonly string[] LotNames = { "City Block Ground", "City Block Ground Pale", "City Block Ground Deep" };
        static readonly float[] LotShades = { .63f, .70f, .55f };

        // Three shades per family: enough variation that neighbouring blocks read as separate buildings
        // without turning the blockout into a colour chart. Index is wrapped, so callers can pass any int.
        public static Material MassingTint(int index)
        {
            int i = Mathf.Abs(index) % MassingNames.Length;
            float shade = MassingShades[i];
            return Mat(MassingNames[i], new Color(shade, shade, shade));
        }

        public static Material LotTint(int index)
        {
            int i = Mathf.Abs(index) % LotNames.Length;
            float shade = LotShades[i];
            return Mat(LotNames[i], new Color(shade, shade, shade));
        }

        // Checker used for street surfaces.
        public static Material Ground
        {
            get
            {
                if (ground == null)
                {
                    ground = Mat("City Road Checker", new Color(.63f, .65f, .67f));
                    var checker = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/Checker_1m.png");
                    if (checker != null) ground.SetTexture("_BaseMap", checker);
                    else Debug.LogWarning("Sun Shift: Checker_1m.png is missing, streets will be flat grey.");
                }
                return ground;
            }
        }

        public static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, UndoLabel);
            return go.transform;
        }

        // Position is the centre of the box. UVs are rebuilt from the local vertex position, which is
        // why the mesh has to be duplicated per size instead of using a scaled primitive.
        public static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Material material,
            bool cast, bool collision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = centre;

            var mesh = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            mesh.name = name;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = Vector3.Scale(vertices[i], size);
                Vector3 v = vertices[i];
                Vector3 n = normals[i];
                uv[i] = Mathf.Abs(n.y) > .5f ? new Vector2(v.x, v.z) * .5f
                    : Mathf.Abs(n.x) > .5f ? new Vector2(v.z, v.y) * .5f
                    : new Vector2(v.x, v.y) * .5f;
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, name);

            var box = go.GetComponent<BoxCollider>();
            box.size = size;
            if (!collision) Object.DestroyImmediate(box);

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            Undo.RegisterCreatedObjectUndo(go, UndoLabel);
            return go;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = Root + "Meshes/" + name + ".asset";
            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, previous);
            Object.DestroyImmediate(mesh);
            return previous;
        }

        static Material Mat(string name, Color color)
        {
            string path = Root + "Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .05f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
