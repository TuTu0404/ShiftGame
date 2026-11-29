using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    // Turns the selected paved slab into a proper crossroads: asphalt surface, zebra crossings on
    // all four approaches, stop lines, lane arrows, double-yellow centre lines running out onto the
    // streets, four signal gantries with three-lens heads and street name plates, plus corner lamps.
    // Everything is parented to the slab, so local offsets are authored from the slab centre.
    public static class SunShiftCrossroadsBuilder
    {
        const string MaterialFolder = "Assets/SunShift/Materials/";

        [MenuItem("Sun Shift/Decorate Selection As Crossroads")]
        public static void BuildFromSelection()
        {
            var target = Selection.activeGameObject;
            if (target == null)
            {
                EditorUtility.DisplayDialog("Crossroads", "Select the junction slab first.", "OK");
                return;
            }
            Build(target);
        }

        public static void Build(GameObject root)
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Sun Shift: stop Play mode before decorating the crossroads.");
                return;
            }
            if (root.transform.rotation != Quaternion.identity || root.transform.lossyScale != Vector3.one)
                Debug.LogWarning("Sun Shift: crossroads expects an unrotated, unscaled slab. Result may be skewed.");

            Undo.RegisterFullObjectHierarchyUndo(root, "Decorate Crossroads");
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(root.transform.GetChild(i).gameObject);

            var source = root.GetComponent<MeshRenderer>();
            Vector3 centre = root.transform.position;
            float halfX = source != null ? source.bounds.size.x * .5f : 6f;
            float halfZ = source != null ? source.bounds.size.z * .5f : 5f;
            float top = source != null ? source.bounds.max.y : centre.y;
            float roadHalfX = halfX + 2f;
            float roadHalfZ = halfZ + 3f;

            float streetTop = 0f;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(centre.x, centre.y + 20f, centre.z + roadHalfZ + 5f), Vector3.down,
                    out hit, 80f, ~SunShiftPrototype.TreeShadowMask, QueryTriggerInteraction.Ignore))
                streetTop = hit.point.y;

            var asphalt = Material("Road Asphalt", new Color(.23f, .24f, .25f), .08f, 0f);
            var paint = Material("Road Paint White", new Color(.93f, .93f, .90f), .12f, 0f);
            var paintYellow = Material("Road Paint Yellow", new Color(.86f, .70f, .12f), .12f, 0f);
            var steel = Material("Street Steel", new Color(.17f, .18f, .20f), .35f, .60f);
            var signBlue = Material("Street Sign Blue", new Color(.06f, .32f, .60f), .25f, .05f);
            var lampWhite = Material("Street Lamp", new Color(.95f, .93f, .84f), .20f, 0f, new Color(1f, .94f, .80f) * 1.3f);
            var red = Material("Signal Red", new Color(.55f, .10f, .10f), .25f, 0f, new Color(1f, .12f, .10f) * 2f);
            var amber = Material("Signal Amber", new Color(.60f, .42f, .08f), .25f, 0f, new Color(1f, .62f, .05f) * 1.6f);
            var green = Material("Signal Green", new Color(.10f, .50f, .22f), .25f, 0f, new Color(.15f, 1f, .35f) * 1.6f);

            var surface = Group(root.transform, "Junction_Surface");
            var marks = Group(root.transform, "Junction_Markings");
            var signals = Group(root.transform, "Junction_Signals");
            var lighting = Group(root.transform, "Junction_Lighting");

            // Asphalt cap so the slab reads as carriageway instead of pavement.
            Part(root.transform, surface, "Asphalt", new Vector3(centre.x, top + .007f, centre.z),
                new Vector3(halfX * 2f, .014f, halfZ * 2f), asphalt);

            // Zebra crossings: bars always run with the traffic they cross.
            float bandDepth = Mathf.Min(2.4f, halfZ * .6f);
            float markY = top + .017f;
            // Keep the crossing bands inside the strip the perpendicular band does not use, so the
            // four corners stay clean instead of turning into a plaid patch.
            float innerX = halfX - bandDepth - .15f;
            float barPitch = 1.14f;
            int barCountX = Mathf.Max(3, Mathf.FloorToInt((innerX * 2f) / barPitch));
            float firstX = centre.x - (barCountX - 1) * barPitch * .5f;
            for (int i = 0; i < barCountX; i++)
            {
                float x = firstX + i * barPitch;
                Part(root.transform, marks, "Zebra_North_" + i,
                    new Vector3(x, markY, centre.z + halfZ - bandDepth * .5f), new Vector3(.5f, .006f, bandDepth), paint);
                Part(root.transform, marks, "Zebra_South_" + i,
                    new Vector3(x, markY, centre.z - halfZ + bandDepth * .5f), new Vector3(.5f, .006f, bandDepth), paint);
            }

            float barPitchZ = 1.05f;
            int barCountZ = Mathf.Max(4, Mathf.FloorToInt((halfZ * 2f - 1f) / barPitchZ));
            float firstZ = centre.z - (barCountZ - 1) * barPitchZ * .5f;
            for (int i = 0; i < barCountZ; i++)
            {
                float z = firstZ + i * barPitchZ;
                Part(root.transform, marks, "Zebra_East_" + i,
                    new Vector3(centre.x + halfX - bandDepth * .5f, markY + .0035f, z), new Vector3(bandDepth, .006f, .5f), paint);
                Part(root.transform, marks, "Zebra_West_" + i,
                    new Vector3(centre.x - halfX + bandDepth * .5f, markY + .0035f, z), new Vector3(bandDepth, .006f, .5f), paint);
            }

            // Stop lines sit just outside the crossing bands, on the incoming side of each arm.
            float stopY = streetTop + .008f;
            float stopLength = roadHalfZ * .92f;
            Part(root.transform, marks, "Stop_North", new Vector3(centre.x + roadHalfX * .45f, stopY, centre.z + halfZ + .45f),
                new Vector3(stopLength, .008f, .45f), paint);
            Part(root.transform, marks, "Stop_South", new Vector3(centre.x - roadHalfX * .45f, stopY, centre.z - halfZ - .45f),
                new Vector3(stopLength, .008f, .45f), paint);
            Part(root.transform, marks, "Stop_East", new Vector3(centre.x + halfX + .35f, stopY, centre.z + roadHalfZ * .45f),
                new Vector3(.45f, .008f, roadHalfZ * .92f), paint);
            Part(root.transform, marks, "Stop_West", new Vector3(centre.x - halfX - .35f, stopY, centre.z - roadHalfZ * .45f),
                new Vector3(.45f, .008f, roadHalfZ * .92f), paint);

            // Lane arrows pointing into the junction.
            Arrow(root.transform, marks, "Arrow_North", new Vector3(centre.x + roadHalfX * .45f, stopY, centre.z + halfZ + 2.1f), 180f, paint);
            Arrow(root.transform, marks, "Arrow_South", new Vector3(centre.x - roadHalfX * .45f, stopY, centre.z - halfZ - 2.1f), 0f, paint);
            Arrow(root.transform, marks, "Arrow_East", new Vector3(centre.x + halfX + 2.1f, stopY, centre.z + roadHalfZ * .45f), -90f, paint);
            Arrow(root.transform, marks, "Arrow_West", new Vector3(centre.x - halfX - 2.1f, stopY, centre.z - roadHalfZ * .45f), 90f, paint);

            // Double yellow centre lines running out along both streets.
            float lineY = streetTop + .006f;
            float reach = 32f;
            for (int side = -1; side <= 1; side += 2)
            {
                float off = side * .16f;
                Part(root.transform, marks, "Centre_East_" + side,
                    new Vector3(centre.x + roadHalfX + reach * .5f, lineY, centre.z + off),
                    new Vector3(reach, .008f, .14f), paintYellow);
                Part(root.transform, marks, "Centre_West_" + side,
                    new Vector3(centre.x - roadHalfX - reach * .5f, lineY, centre.z + off),
                    new Vector3(reach, .008f, .14f), paintYellow);
                Part(root.transform, marks, "Centre_North_" + side,
                    new Vector3(centre.x + off, lineY, centre.z + roadHalfZ + reach * .5f),
                    new Vector3(.14f, .008f, reach), paintYellow);
                Part(root.transform, marks, "Centre_South_" + side,
                    new Vector3(centre.x + off, lineY, centre.z - roadHalfZ - reach * .5f),
                    new Vector3(.14f, .008f, reach), paintYellow);
            }

            // One signal per approach: the mast stands on the receiving corner and its arm reaches just
            // over the incoming lane, with the head facing the traffic it controls.
            Signal(root.transform, signals, "Signal_North", new Vector3(centre.x + 2.2f, top, centre.z + halfZ - .6f),
                Vector3.forward, Vector3.forward, 1.7f, steel, signBlue, red, amber, green);
            Signal(root.transform, signals, "Signal_South", new Vector3(centre.x - 2.2f, top, centre.z - halfZ + .6f),
                Vector3.back, Vector3.back, 1.7f, steel, signBlue, red, amber, green);
            Signal(root.transform, signals, "Signal_East", new Vector3(centre.x + halfX - .6f, top, centre.z + 2.4f),
                Vector3.right, Vector3.right, 1.3f, steel, signBlue, red, amber, green);
            Signal(root.transform, signals, "Signal_West", new Vector3(centre.x - halfX + .6f, top, centre.z - 2.4f),
                Vector3.left, Vector3.left, 1.3f, steel, signBlue, red, amber, green);

            // Corner lamps just outside the slab, heads aimed at the junction.
            StreetLamp(root.transform, lighting, "Lamp_NW", new Vector3(centre.x - halfX - .55f, streetTop, centre.z + halfZ + .7f), centre, steel, lampWhite);
            StreetLamp(root.transform, lighting, "Lamp_NE", new Vector3(centre.x + halfX + .55f, streetTop, centre.z + halfZ + .7f), centre, steel, lampWhite);
            StreetLamp(root.transform, lighting, "Lamp_SW", new Vector3(centre.x - halfX - .55f, streetTop, centre.z - halfZ - .7f), centre, steel, lampWhite);
            StreetLamp(root.transform, lighting, "Lamp_SE", new Vector3(centre.x + halfX + .55f, streetTop, centre.z - halfZ - .7f), centre, steel, lampWhite);

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("Sun Shift: crossroads decorated around " + centre + " (" + (halfX * 2f) + "x" + (halfZ * 2f) + "m slab).", root);
        }

        static void Signal(Transform root, Transform parent, string name, Vector3 baseWorld, Vector3 armDirection,
            Vector3 facing, float armLength, Material steel, Material sign, Material red, Material amber, Material green)
        {
            const float poleHeight = 4.8f;
            Part(root, parent, name + "_Pole", baseWorld + Vector3.up * (poleHeight * .5f),
                new Vector3(.22f, poleHeight, .22f), steel, true);

            // Street name plate on the pole, turned across the arm so it reads from the pavement.
            Vector3 plateAxis = Vector3.Cross(Vector3.up, armDirection).normalized;
            Part(root, parent, name + "_Plate", baseWorld + Vector3.up * 3.5f - armDirection * .14f,
                new Vector3(.06f, .30f, 1.10f), sign, true, Quaternion.LookRotation(plateAxis, Vector3.up));

            Vector3 armCentre = baseWorld + Vector3.up * (poleHeight - .3f) + armDirection * (armLength * .5f);
            Vector3 armSize = Mathf.Abs(armDirection.x) > .5f
                ? new Vector3(armLength, .14f, .14f)
                : new Vector3(.14f, .14f, armLength);
            Part(root, parent, name + "_Arm", armCentre, armSize, steel);

            Vector3 headPos = baseWorld + Vector3.up * (poleHeight - 1.0f) + armDirection * (armLength - .35f);
            var head = new GameObject(name + "_Head").transform;
            head.SetParent(parent, false);
            head.position = headPos;
            head.rotation = Quaternion.LookRotation(facing, Vector3.up);

            // Lenses sit almost flush so only the facing side glows, not the edges.
            LocalPart(root, head, "Housing", Vector3.zero, new Vector3(.34f, .95f, .26f), steel);
            LocalPart(root, head, "Lens_Red", new Vector3(0f, .30f, .115f), new Vector3(.17f, .17f, .05f), red);
            LocalPart(root, head, "Lens_Amber", new Vector3(0f, 0f, .115f), new Vector3(.17f, .17f, .05f), amber);
            LocalPart(root, head, "Lens_Green", new Vector3(0f, -.30f, .115f), new Vector3(.17f, .17f, .05f), green);
        }

        static void StreetLamp(Transform root, Transform parent, string name, Vector3 baseWorld, Vector3 aimAt,
            Material steel, Material lamp)
        {
            const float height = 6.2f;
            Part(root, parent, name + "_Pole", baseWorld + Vector3.up * (height * .5f),
                new Vector3(.15f, height, .15f), steel, true);

            Vector3 toCentre = aimAt - baseWorld;
            toCentre.y = 0f;
            Vector3 dir = toCentre.sqrMagnitude > .01f ? toCentre.normalized : Vector3.forward;
            Part(root, parent, name + "_Arm", baseWorld + Vector3.up * (height - .1f) + dir * .55f,
                new Vector3(.12f, .12f, 1.2f), steel, false, Quaternion.LookRotation(dir, Vector3.up));
            Part(root, parent, name + "_Head", baseWorld + Vector3.up * (height - .22f) + dir * 1.15f,
                new Vector3(.42f, .14f, .62f), lamp, false, Quaternion.LookRotation(dir, Vector3.up));
        }

        static void Arrow(Transform root, Transform parent, string name, Vector3 baseWorld, float yaw, Material paint)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 forward = rot * Vector3.forward;
            Part(root, parent, name + "_Shaft", baseWorld + forward * .1f, new Vector3(.34f, .008f, 1.35f), paint, false, rot);
            Part(root, parent, name + "_Head", baseWorld + forward * .82f, Vector3.one, paint, false, rot, ArrowHeadMesh());
        }

        // Flat triangle so the lane arrows read as arrows instead of a "Y" of rotated boxes.
        static Mesh ArrowHeadMesh()
        {
            const string path = "Assets/SunShift/Meshes/Road Arrow Head.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            var mesh = new Mesh { name = "Road Arrow Head" };
            mesh.vertices = new[]
            {
                new Vector3(-.55f, 0f, 0f),
                new Vector3(.55f, 0f, 0f),
                new Vector3(0f, 0f, .95f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(.5f, 1f) };
            mesh.triangles = new[] { 0, 2, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            System.IO.Directory.CreateDirectory("Assets/SunShift/Meshes");
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Decorate Crossroads");
            return t;
        }

        static GameObject Part(Transform root, Transform parent, string name, Vector3 worldCentre, Vector3 size,
            Material material, bool collision = false, Quaternion? rotation = null, Mesh mesh = null)
        {
            var go = GameObject.CreatePrimitive(mesh == null ? PrimitiveType.Cube : PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldCentre;
            go.transform.rotation = rotation ?? Quaternion.identity;
            go.transform.localScale = size;
            if (mesh != null) go.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            Undo.RegisterCreatedObjectUndo(go, "Decorate Crossroads");
            return go;
        }

        static GameObject LocalPart(Transform root, Transform parent, string name, Vector3 localCentre, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCentre;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            Object.DestroyImmediate(go.GetComponent<Collider>());
            Undo.RegisterCreatedObjectUndo(go, "Decorate Crossroads");
            return go;
        }

        static Material Material(string name, Color color, float smoothness, float metallic, Color? emission = null)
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

            bool glowing = emission.HasValue && emission.Value.maxColorComponent > 0f;
            if (glowing) material.EnableKeyword("_EMISSION");
            else material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glowing ? emission.Value : Color.black);
            material.globalIlluminationFlags = glowing
                ? MaterialGlobalIlluminationFlags.RealtimeEmissive
                : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
