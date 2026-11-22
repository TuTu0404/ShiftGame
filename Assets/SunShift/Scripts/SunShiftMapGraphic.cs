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
            Quad(mesh, rect, new Color32(250, 249, 243, 255));
            var center = (playerPosition + targetPosition) * .5f;
            float scale = rect.width / Mathf.Max(1, ViewWidth);
            foreach (var bounds in blocks)
            {
                var pos = Project(bounds.center, center, scale);
                Quad(mesh, new Rect(pos.x - bounds.size.x * scale * .5f,
                    pos.y - bounds.size.z * scale * .5f, bounds.size.x * scale,
                    bounds.size.z * scale), new Color32(221, 233, 221, 255));
            }
            foreach (var bounds in buildings)
            {
                var pos = Project(bounds.center, center, scale);
                Quad(mesh, new Rect(pos.x - bounds.size.x * scale * .5f,
                    pos.y - bounds.size.z * scale * .5f, bounds.size.x * scale,
                    bounds.size.z * scale), new Color32(206, 218, 216, 255));
            }
            Vector2 player = Project(playerPosition, center, scale);
            if (hasTarget)
            {
                Vector2 target = Project(targetPosition, center, scale);
                for (int i = 0; i < 24; i++)
                    Disc(mesh, Vector2.Lerp(player, target, i / 24f), 1.5f, new Color32(73, 126, 229, 255));
                Disc(mesh, target, 9, Color.white);
                Disc(mesh, target, 6, new Color32(245, 151, 36, 255));
            }
            Disc(mesh, player, 11, new Color32(196, 218, 255, 255));
            Disc(mesh, player, 6, new Color32(45, 111, 235, 255));
            float angle = heading * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 side = new Vector2(forward.y, -forward.x);
            int index = mesh.currentVertCount;
            mesh.AddVert(player + forward * 17, new Color32(45, 111, 235, 255), Vector2.zero);
            mesh.AddVert(player + forward * 8 + side * 5, new Color32(45, 111, 235, 255), Vector2.zero);
            mesh.AddVert(player + forward * 8 - side * 5, new Color32(45, 111, 235, 255), Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
        }

        Vector2 Project(Vector3 point, Vector3 center, float scale)
            => rectTransform.rect.center + new Vector2(point.x - center.x, point.z - center.z) * scale;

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
