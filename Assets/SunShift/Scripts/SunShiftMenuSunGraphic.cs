using UnityEngine;
using UnityEngine.UI;

namespace SunShift
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SunShiftMenuSunGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            var center = rect.center;
            var radius = rect.size * .5f;
            mesh.AddVert(center, color, Vector2.zero);
            var edgeColor = color;
            edgeColor.a = 0;
            const int segments = 192;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + Vector2.Scale(direction, radius - Vector2.one * 1.5f), color, Vector2.zero);
                mesh.AddVert(center + Vector2.Scale(direction, radius), edgeColor, Vector2.zero);
                if (i == 0) continue;
                int current = 1 + i * 2;
                int previous = current - 2;
                mesh.AddTriangle(0, previous, current);
                mesh.AddTriangle(previous, previous + 1, current + 1);
                mesh.AddTriangle(previous, current + 1, current);
            }
        }
    }
}
