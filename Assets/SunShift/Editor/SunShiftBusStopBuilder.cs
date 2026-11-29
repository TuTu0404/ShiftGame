using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    // Replaces the placeholder massing block with a readable Chinese bus stop:
    // raised platform with a tactile edge strip, canopy shelter on steel columns,
    // back-lit advertisement panel, route board, bench and the classic blue 站牌 pole.
    // Everything is built from primitives in the local space of the selected root;
    // local +Z is the kerb side (the direction passengers wait facing).
    public static class SunShiftBusStopBuilder
    {
        const string MaterialFolder = "Assets/SunShift/Materials/";

        [MenuItem("Sun Shift/Rebuild Bus Stop From Selection")]
        public static void BuildFromSelection()
        {
            var target = Selection.activeGameObject;
            if (target == null)
            {
                EditorUtility.DisplayDialog("Bus Stop", "Select the placeholder object first.", "OK");
                return;
            }
            Build(target);
        }

        public static void Build(GameObject root)
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Sun Shift: stop Play mode before rebuilding the bus stop.");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(root, "Rebuild Bus Stop");

            // The placeholder is a stretched building mass; drop it and start from a clean pivot.
            foreach (var filter in root.GetComponents<MeshFilter>()) Undo.DestroyObjectImmediate(filter);
            foreach (var renderer in root.GetComponents<MeshRenderer>()) Undo.DestroyObjectImmediate(renderer);
            foreach (var collider in root.GetComponents<Collider>()) Undo.DestroyObjectImmediate(collider);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(root.transform.GetChild(i).gameObject);

            Physics.SyncTransforms();
            Vector3 origin = root.transform.position;
            float groundY = origin.y;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(origin.x, origin.y + 40f, origin.z), Vector3.down, out hit, 160f,
                    ~SunShiftPrototype.TreeShadowMask, QueryTriggerInteraction.Ignore))
                groundY = hit.point.y;

            root.transform.SetPositionAndRotation(new Vector3(origin.x, groundY, origin.z),
                Quaternion.Euler(0f, root.transform.eulerAngles.y, 0f));
            root.transform.localScale = Vector3.one;

            var steel = Material("Bus Stop Steel", new Color(.20f, .22f, .25f), .35f, .65f);
            var panel = Material("Bus Stop Panel", new Color(.90f, .91f, .92f), .30f, .10f);
            var accent = Material("Bus Stop Accent", new Color(.07f, .35f, .62f), .25f, .05f);
            var glass = Material("Bus Stop Glass", new Color(.80f, .85f, .88f), .40f, .10f);
            var concrete = Material("Bus Stop Concrete", new Color(.56f, .57f, .56f), .05f, 0f);
            var tactile = Material("Bus Stop Tactile", new Color(.86f, .70f, .14f), .05f, 0f);
            var timber = Material("Bus Stop Timber", new Color(.42f, .29f, .17f), .10f, 0f);
            var lamp = Material("Bus Stop Lamp", new Color(.96f, .94f, .82f), .20f, 0f, new Color(1.0f, .93f, .78f) * 1.4f);
            var poster = Material("Bus Stop Poster", new Color(.93f, .95f, .97f), .35f, 0f, new Color(.86f, .90f, 1.0f) * .8f);

            var t = root.transform;

            // Platform: the raised kerb slab passengers stand on, with a curb lip so it reads
            // as a station base instead of melting into the pavement.
            Part(t, "Platform", new Vector3(0f, .08f, 0f), new Vector3(7.2f, .16f, 2.8f), concrete, true);
            Part(t, "Platform_Curb_Front", new Vector3(0f, .07f, 1.42f), new Vector3(7.24f, .14f, .12f), panel, true);
            Part(t, "Platform_Curb_Left", new Vector3(-3.64f, .07f, 0f), new Vector3(.12f, .14f, 2.94f), panel, true);
            Part(t, "Platform_Curb_Right", new Vector3(3.64f, .07f, 0f), new Vector3(.12f, .14f, 2.94f), panel, true);
            Part(t, "Platform_Tactile_Edge", new Vector3(0f, .165f, 1.22f), new Vector3(7.2f, .03f, .34f), tactile, false);

            // Shelter frame: four square steel columns carrying the canopy.
            Part(t, "Column_Front_Left", new Vector3(-2.86f, 1.58f, 1.02f), new Vector3(.16f, 2.84f, .16f), steel, true);
            Part(t, "Column_Front_Right", new Vector3(2.86f, 1.58f, 1.02f), new Vector3(.16f, 2.84f, .16f), steel, true);
            Part(t, "Column_Back_Left", new Vector3(-2.86f, 1.58f, -1.02f), new Vector3(.16f, 2.84f, .16f), steel, true);
            Part(t, "Column_Back_Right", new Vector3(2.86f, 1.58f, -1.02f), new Vector3(.16f, 2.84f, .16f), steel, true);

            // Canopy with a deep front fascia that carries the blue station band.
            Part(t, "Canopy", new Vector3(0f, 3.08f, .10f), new Vector3(6.9f, .16f, 2.9f), panel, true);
            Part(t, "Canopy_Fascia", new Vector3(0f, 2.93f, 1.50f), new Vector3(6.9f, .42f, .12f), accent, false);
            Part(t, "Canopy_Fascia_Label", new Vector3(0f, 2.95f, 1.57f), new Vector3(3.4f, .26f, .03f), panel, false);
            Part(t, "Canopy_Rib_Left", new Vector3(-2.86f, 3.0f, .10f), new Vector3(.18f, .02f, 2.8f), steel, false);
            Part(t, "Canopy_Rib_Right", new Vector3(2.86f, 3.0f, .10f), new Vector3(.18f, .02f, 2.8f), steel, false);

            // Closed end wall: Chinese shelters usually glaze one end and leave the kerb side open.
            Part(t, "Side_Panel_Frame", new Vector3(-2.86f, 1.53f, -.02f), new Vector3(.12f, 2.74f, 2.02f), steel, true);
            Part(t, "Side_Panel_Glass", new Vector3(-2.79f, 1.48f, -.02f), new Vector3(.04f, 2.5f, 1.86f), glass, false);

            // Back wall: glazed panel plus the illuminated advertisement box.
            Part(t, "Back_Wall_Frame", new Vector3(0f, 1.95f, -1.02f), new Vector3(5.9f, 2.0f, .10f), steel, true);
            Part(t, "Back_Wall_Glass", new Vector3(0f, 1.95f, -.96f), new Vector3(5.66f, 1.78f, .04f), glass, false);
            Part(t, "Ad_Lightbox_Frame", new Vector3(-1.45f, 1.95f, -.92f), new Vector3(2.7f, 1.62f, .06f), steel, false);
            Part(t, "Ad_Lightbox_Poster", new Vector3(-1.45f, 1.95f, -.88f), new Vector3(2.5f, 1.42f, .02f), poster, false);
            Part(t, "Ad_Lightbox_Stripe", new Vector3(-1.45f, 1.30f, -.87f), new Vector3(2.5f, .18f, .02f), accent, false);
            Part(t, "Route_Board_Frame", new Vector3(1.85f, 1.95f, -.93f), new Vector3(1.62f, 1.32f, .03f), steel, false);
            Part(t, "Route_Board", new Vector3(1.85f, 1.95f, -.90f), new Vector3(1.5f, 1.2f, .02f), panel, false);

            // Bench under the back wall.
            Part(t, "Bench_Seat", new Vector3(0f, .60f, -.62f), new Vector3(3.2f, .08f, .44f), timber, true);
            Part(t, "Bench_Back", new Vector3(0f, .92f, -.83f), new Vector3(3.2f, .46f, .06f), timber, false);
            Part(t, "Bench_Leg_Left", new Vector3(-1.3f, .38f, -.62f), new Vector3(.08f, .44f, .40f), steel, true);
            Part(t, "Bench_Leg_Right", new Vector3(1.3f, .38f, -.62f), new Vector3(.08f, .44f, .40f), steel, true);

            // Standalone 站牌: tall pole, blue name board, white cap band, route list.
            Part(t, "Stop_Sign_Pole", new Vector3(4.05f, 1.70f, .95f), new Vector3(.14f, 3.4f, .14f), steel, true);
            Part(t, "Stop_Sign_Board", new Vector3(4.05f, 2.45f, .95f), new Vector3(1.28f, 1.7f, .10f), accent, true);
            Part(t, "Stop_Sign_Band", new Vector3(4.05f, 3.18f, .95f), new Vector3(1.30f, .28f, .12f), panel, false);
            Part(t, "Stop_Sign_Route_List", new Vector3(4.05f, 1.15f, .97f), new Vector3(.90f, .90f, .06f), panel, false);

            // Litter bin that every 站台 has next to the sign pole.
            Part(t, "Litter_Bin", new Vector3(3.30f, .56f, 1.05f), new Vector3(.52f, .80f, .52f), accent, true);
            Part(t, "Litter_Bin_Lid", new Vector3(3.30f, .99f, 1.05f), new Vector3(.56f, .06f, .56f), steel, false);

            // Ceiling light boxes so the shelter reads as a lit stop after dusk.
            Part(t, "Canopy_Light_Left", new Vector3(-1.6f, 2.96f, .10f), new Vector3(1.5f, .06f, .22f), lamp, false);
            Part(t, "Canopy_Light_Right", new Vector3(1.6f, 2.96f, .10f), new Vector3(1.5f, .06f, .22f), lamp, false);

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("Sun Shift: bus stop rebuilt at " + root.transform.position + " (local +Z is the kerb side).", root);
        }

        static GameObject Part(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, bool collision)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            Undo.RegisterCreatedObjectUndo(go, "Rebuild Bus Stop");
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

            // Lightbox and canopy lamps glow so the stop reads at night and in shade.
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
