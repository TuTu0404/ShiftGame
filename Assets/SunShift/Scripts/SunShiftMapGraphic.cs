using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SunShift
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SunShiftMapGraphic : MaskableGraphic
    {
        readonly List<Bounds> buildings = new List<Bounds>();
        readonly List<Bounds> blocks = new List<Bounds>();
        Vector3 playerPosition;
        Vector3 targetPosition;
        float heading;
        bool hasTarget;
        public float ViewWidth { get; private set; }

        public void ReadCity()
        {
            buildings.Clear();
            blocks.Clear();
            foreach (var renderer in FindObjectsOfType<MeshRenderer>())
            {
                if (!Application.isPlaying && renderer.gameObject.scene != gameObject.scene) continue;
                var bounds = renderer.bounds;
                if (renderer.name.StartsWith("Block_") && renderer.name.Contains("Ground"))
                    blocks.Add(bounds);
                if (bounds.size.y > 3 && bounds.size.x > 2 && bounds.size.z > 2)
                    buildings.Add(bounds);
            }
        }

        public void SetLocation(Transform player, Transform target)
        {
            playerPosition = player != null ? player.position : Vector3.zero;
            heading = player != null ? player.eulerAngles.y : 0;
            hasTarget = target != null;
            targetPosition = hasTarget ? target.position : playerPosition;
            ViewWidth = Mathf.Max(70, Mathf.Max(Mathf.Abs(targetPosition.x - playerPosition.x),
                Mathf.Abs(targetPosition.z - playerPosition.z)) * 1.5f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            Quad(mesh, rect, new Color32(243, 228, 199, 255));
            var center = (playerPosition + targetPosition) * .5f;
            float scale = rect.width / Mathf.Max(1, ViewWidth);
            foreach (var bounds in blocks)
            {
                var pos = Project(bounds.center, center, scale);
                Parcel(mesh, rect, new Rect(pos.x - bounds.size.x * scale * .5f,
                    pos.y - bounds.size.z * scale * .5f, bounds.size.x * scale,
                    bounds.size.z * scale), new Color32(220, 226, 195, 255), new Color32(169, 163, 126, 255));
            }
            foreach (var bounds in buildings)
            {
                var pos = Project(bounds.center, center, scale);
                Parcel(mesh, rect, new Rect(pos.x - bounds.size.x * scale * .5f,
                    pos.y - bounds.size.z * scale * .5f, bounds.size.x * scale,
                    bounds.size.z * scale), new Color32(233, 211, 163, 255), new Color32(171, 143, 104, 255));
            }
            Vector2 player = Project(playerPosition, center, scale);
            if (hasTarget)
            {
                Vector2 target = Project(targetPosition, center, scale);
                int dots = Mathf.CeilToInt(Vector2.Distance(player, target) / 9f);
                for (int i = 1; i < dots; i++)
                    Disc(mesh, Vector2.Lerp(player, target, (float)i / dots), 1.8f, new Color32(155, 90, 45, 255));
                var pin = target + Vector2.up * 15;
                var outline = new Color32(115, 78, 47, 255);
                var fill = new Color32(248, 191, 76, 255);
                Triangle(mesh, target, pin + new Vector2(-9, -3), pin + new Vector2(9, -3), outline);
                Disc(mesh, pin, 10, outline);
                Triangle(mesh, target + Vector2.up * 2, pin + new Vector2(-7, -3), pin + new Vector2(7, -3), fill);
                Disc(mesh, pin, 8.4f, fill);
                Disc(mesh, pin, 3f, new Color32(255, 246, 227, 255));
            }
            Disc(mesh, player, 11, new Color32(255, 246, 227, 255));
            Disc(mesh, player, 6, new Color32(109, 121, 81, 255));
            float angle = heading * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 side = new Vector2(forward.y, -forward.x);
            Triangle(mesh, player + forward * 17, player + forward * 8 + side * 5,
                player + forward * 8 - side * 5, new Color32(109, 121, 81, 255));
        }

        Vector2 Project(Vector3 point, Vector3 center, float scale)
            => rectTransform.rect.center + new Vector2(point.x - center.x, point.z - center.z) * scale;

        static void Parcel(VertexHelper mesh, Rect viewport, Rect parcel, Color32 fill, Color32 border)
        {
            if (!viewport.Overlaps(parcel)) return;
            Quad(mesh, parcel, border);
            if (parcel.width > 2 && parcel.height > 2)
                Quad(mesh, Rect.MinMaxRect(parcel.xMin + 1, parcel.yMin + 1, parcel.xMax - 1, parcel.yMax - 1), fill);
        }

        static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
        }

        static void Quad(VertexHelper mesh, Rect rect, Color color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector2(rect.xMin, rect.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        static void Disc(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i <= 24; i++)
            {
                float angle = i * Mathf.PI * 2 / 24;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
                if (i > 0) mesh.AddTriangle(index, index + i, index + i + 1);
            }
        }
    }
}
