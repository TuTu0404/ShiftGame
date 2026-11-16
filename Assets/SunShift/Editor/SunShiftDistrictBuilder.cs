using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SunShift.Editor
{
    // Fills the empty bands around the authored whitebox and pushes the map out on three sides: a
    // north row, a south row, a west column and the east avenue blocks, plus the three street slabs
    // they stand on. Lot compositions are randomised from a fixed seed (towers, twins, courtyards,
    // podiums, slab rows), so the districts look built rather than stamped and still rebuild the same.
    public static class SunShiftDistrictBuilder
    {
        const string RootName = "08_DISTRICT_EXTENSION";

        // Authored ground covers x -62..78, z -45..45 (street + east avenue). The strips below close
        // the north, south and west sides, and every lot footprint stays inside them.
        const float BaseMinX = -62f, BaseMaxX = 78f, BaseMinZ = -45f, BaseMaxZ = 45f;
        const float NorthMaxZ = 73f, SouthMinZ = -73f, WestMinX = -96f;

        static readonly float[] RowX = { -40f, -24f, -8f, 8f, 24f, 40f, 56f };
        static readonly float[] WestZ = { -58.5f, -35.5f, -17f, 17f, 35.5f, 58.5f };
        static readonly float[] EastZ = { -35.5f, -17f, 17f, 35.5f };
        static readonly float[] CornerZ = { -58.5f, 58.5f };
        const float RowNorthZ = 58.5f, RowSouthZ = -58.5f, WestX = -79f, EastX = 65f;
        // Two more columns so the outer rows connect to the authored blocks instead of floating.
        const float WestInnerX = -56f, EastFarX = 72f;

        [MenuItem("Sun Shift/Extend City Whitebox")]
        public static void Extend()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Sun Shift: stop Play mode before extending the city.");
                return;
            }

            var game = Object.FindObjectOfType<SunShiftPrototype>();
            if (game == null)
            {
                Debug.LogError("Sun Shift: open the city scene first.");
                return;
            }

            // Casters and walkable slabs are discovered by layer, so the extension only has to exist
            // with the right layer on it. Rebuilding destroys the old root first, which keeps the map
            // from doubling up on a second run.
            ShadowSceneRegistration.EnsureLayers();
            var previous = GameObject.Find(RootName);
            if (previous != null) Undo.DestroyObjectImmediate(previous);

            var root = SunShiftWhitebox.Group(RootName, null);
            var streets = SunShiftWhitebox.Group("Ext_Streets", root);
            var south = SunShiftWhitebox.Group("Ext_South_Row", root);
            var north = SunShiftWhitebox.Group("Ext_North_Row", root);
            var east = SunShiftWhitebox.Group("Ext_East_Row", root);
            var west = SunShiftWhitebox.Group("Ext_West_Row", root);
            var gate = SunShiftWhitebox.Group("Ext_West_Gate", root);

            // Street slabs. They butt against the authored ground instead of overlapping it, otherwise
            // the two checker surfaces z-fight.
            Street(game, streets, "Ext_East_Avenue", BaseMaxX - 26f, BaseMaxX, BaseMinZ, BaseMaxZ);
            Street(game, streets, "Ext_North_Strip", BaseMinX, BaseMaxX, BaseMaxZ, NorthMaxZ);
            Street(game, streets, "Ext_South_Strip", BaseMinX, BaseMaxX, SouthMinZ, BaseMinZ);
            Street(game, streets, "Ext_West_Strip", WestMinX, BaseMinX, SouthMinZ, NorthMaxZ);

            // The west gate is what keeps the spawn and the boulevard in shade: at sun 0 the light
            // travels east, so a mass west of the start casts shade across the whole opening street.
            Volume(game, gate, "ExtW_Gate_Tower", new Vector3(-43f, 0f, 0f), 0f, 0f, 6f, 16f, 26f, 2);
            Volume(game, gate, "ExtW_Gate_Slab", new Vector3(-43f, 0f, -18f), 0f, 0f, 7f, 10f, 15f, 0);

            int seed = 1000;
            for (int i = 0; i < RowX.Length; i++)
            {
                BuildLot(game, south, "ExtS_" + (i + 1).ToString("00"), new Vector3(RowX[i], 0f, RowSouthZ), new System.Random(seed++));
                BuildLot(game, north, "ExtN_" + (i + 1).ToString("00"), new Vector3(RowX[i], 0f, RowNorthZ), new System.Random(seed++));
            }
            for (int i = 0; i < WestZ.Length; i++)
                BuildLot(game, west, "ExtW_" + (i + 1).ToString("00"), new Vector3(WestX, 0f, WestZ[i]), new System.Random(seed++));
            for (int i = 0; i < EastZ.Length; i++)
                BuildLot(game, east, "ExtE_" + (i + 1).ToString("00"), new Vector3(EastX, 0f, EastZ[i]), new System.Random(seed++));
            for (int i = 0; i < WestZ.Length; i++)
                BuildLot(game, west, "ExtWI_" + (i + 1).ToString("00"), new Vector3(WestInnerX, 0f, WestZ[i]), new System.Random(seed++));
            for (int i = 0; i < CornerZ.Length; i++)
                BuildLot(game, east, "ExtEF_" + (i + 1).ToString("00"), new Vector3(EastFarX, 0f, CornerZ[i]), new System.Random(seed++));

            // Boundary triggers only remove vehicles, so they move with the streets instead of the ground.
            MoveBoundary("Boundary_North", new Vector3(5f, 2f, NorthMaxZ + 2f));
            MoveBoundary("Boundary_South", new Vector3(5f, 2f, SouthMinZ - 2f));
            MoveBoundary("Boundary_West", new Vector3(WestMinX - 4f, 2f, -1f));
            MoveBoundary("Boundary_East", new Vector3(BaseMaxX + 6f, 2f, -1f));

            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("Sun Shift: district extension built - " +
                (RowX.Length * 2 + WestZ.Length * 2 + EastZ.Length + CornerZ.Length) +
                " randomised lots, " + game.ShadowColliders().Length + " registered casters, " +
                game.GroundColliders().Length + " walkable slabs, map x " + WestMinX + ".." + BaseMaxX +
                ", z " + SouthMinZ + ".." + NorthMaxZ + ".");
        }

        static void Street(SunShiftPrototype game, Transform parent, string name, float minX, float maxX, float minZ, float maxZ)
        {
            if (maxX - minX <= .1f || maxZ - minZ <= .1f) return;
            var slab = SunShiftWhitebox.Box(name + "_" + (maxX - minX).ToString("0") + "x" + (maxZ - minZ).ToString("0") + "m",
                parent, new Vector3((minX + maxX) * .5f, -.3f, (minZ + maxZ) * .5f),
                new Vector3(maxX - minX, .6f, maxZ - minZ), SunShiftWhitebox.Ground, false);
            Tag(slab, ShadowSceneRegistration.GroundLayer);
        }

        // Detection is layer based, so every generated block has to land on the ground or shadow layer
        // the prototype raycasts against.
        static void Tag(GameObject go, string layer)
        {
            int index = LayerMask.NameToLayer(layer);
            if (index >= 0) go.layer = index;
        }

        // ---------- lot composition ----------

        static void BuildLot(SunShiftPrototype game, Transform parent, string tag, Vector3 centre, System.Random rng)
        {
            int tint = rng.Next(0, 3);
            var lot = SunShiftWhitebox.Box(tag + "_Lot", parent, new Vector3(centre.x, .025f, centre.z),
                new Vector3(12f, .05f, 18f), SunShiftWhitebox.LotTint(tint), false);
            Tag(lot, ShadowSceneRegistration.GroundLayer);

            switch (rng.Next(0, 5))
            {
                case 0: Tower(game, parent, tag, centre, rng, tint); break;
                case 1: Twins(game, parent, tag, centre, rng, tint); break;
                case 2: Courtyard(game, parent, tag, centre, rng, tint); break;
                case 3: Podium(game, parent, tag, centre, rng, tint); break;
                default: SlabRow(game, parent, tag, centre, rng, tint); break;
            }
        }

        // One dominant mass, usually with a smaller setback cap on top.
        static void Tower(SunShiftPrototype game, Transform parent, string tag, Vector3 lot, System.Random rng, int tint)
        {
            float w = Range(rng, 6f, 9f), d = Range(rng, 8f, 13f), h = Range(rng, 18f, 40f);
            float ox = Range(rng, -1f, 1f) * (12f - w) * .3f;
            float oz = Range(rng, -1f, 1f) * (18f - d) * .3f;
            Volume(game, parent, tag + "_Tower", lot, ox, oz, w, d, h, tint);
            if (rng.NextDouble() < .55)
            {
                float cw = w * Range(rng, .5f, .7f), cd = d * Range(rng, .5f, .7f);
                Volume(game, parent, tag + "_Crown", lot, ox + Range(rng, -.6f, .6f), oz + Range(rng, -.6f, .6f),
                    cw, cd, Range(rng, 3f, 9f), tint, h);
            }
        }

        // Two towers with a slot between them, the classic pair on a city lot.
        static void Twins(SunShiftPrototype game, Transform parent, string tag, Vector3 lot, System.Random rng, int tint)
        {
            for (int i = 0; i < 2; i++)
            {
                float w = Range(rng, 4f, 6f), d = Range(rng, 6.5f, 9f);
                Volume(game, parent, tag + "_Tower" + i, lot, Range(rng, -1.6f, 1.6f), i == 0 ? -4.6f : 4.6f,
                    w, d, Range(rng, 12f, 32f), tint);
            }
        }

        // Four edge bars around a void: the crown reads as a block with a courtyard.
        static void Courtyard(SunShiftPrototype game, Transform parent, string tag, Vector3 lot, System.Random rng, int tint)
        {
            Volume(game, parent, tag + "_North", lot, Range(rng, -.8f, .8f), 6.2f, Range(rng, 8f, 10f), Range(rng, 3f, 4f), Range(rng, 8f, 19f), tint);
            Volume(game, parent, tag + "_South", lot, Range(rng, -.8f, .8f), -6.2f, Range(rng, 8f, 10f), Range(rng, 3f, 4f), Range(rng, 8f, 19f), tint);
            Volume(game, parent, tag + "_West", lot, -4f, Range(rng, -1f, 1f), Range(rng, 3f, 4f), Range(rng, 8f, 10f), Range(rng, 7f, 17f), tint);
            Volume(game, parent, tag + "_East", lot, 4f, Range(rng, -1f, 1f), Range(rng, 3f, 4f), Range(rng, 8f, 10f), Range(rng, 7f, 17f), tint);
        }

        // Wide low podium carrying a slimmer tower, so heights step instead of block.
        static void Podium(SunShiftPrototype game, Transform parent, string tag, Vector3 lot, System.Random rng, int tint)
        {
            float podium = Range(rng, 5f, 8f);
            Volume(game, parent, tag + "_Podium", lot, 0f, 0f, Range(rng, 10f, 11f), Range(rng, 14f, 16f), podium, tint);
            Volume(game, parent, tag + "_Tower", lot, Range(rng, -2f, 2f), Range(rng, -3f, 3f),
                Range(rng, 4f, 6f), Range(rng, 5f, 7f), Range(rng, 14f, 32f), tint, podium);
        }

        // Three parallel bars: the terraced row that fills awkward lots.
        static void SlabRow(SunShiftPrototype game, Transform parent, string tag, Vector3 lot, System.Random rng, int tint)
        {
            for (int i = -1; i <= 1; i++)
                Volume(game, parent, tag + "_Bar" + (i + 1), lot, Range(rng, -.8f, .8f), i * 5.6f,
                    Range(rng, 8f, 10f), Range(rng, 4f, 5f), Range(rng, 6f, 18f), tint);
        }

        static void Volume(SunShiftPrototype game, Transform parent, string name, Vector3 lot, float offX, float offZ,
            float w, float d, float h, int tint, float baseY = 0f)
        {
            var go = SunShiftWhitebox.Box(name, parent, new Vector3(lot.x + offX, baseY + h * .5f + .05f, lot.z + offZ),
                new Vector3(w, h, d), SunShiftWhitebox.MassingTint(tint), true);
            Tag(go, ShadowSceneRegistration.ShadowLayer);
        }

        static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        static void MoveBoundary(string name, Vector3 position)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                Debug.LogWarning("Sun Shift: boundary " + name + " was not found.");
                return;
            }
            Undo.RecordObject(go.transform, SunShiftWhitebox.UndoLabel);
            go.transform.position = position;
        }
    }
}
