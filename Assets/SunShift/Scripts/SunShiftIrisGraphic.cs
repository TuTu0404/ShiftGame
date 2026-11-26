using UnityEngine;
using UnityEngine.UI;

namespace SunShift
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SunShiftIrisGraphic : MaskableGraphic
    {
        public float OpenAmount { get; private set; } = 1;

        public void SetOpen(float value)
        {
            OpenAmount = Mathf.Clamp01(value);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            var center = rect.center;
            float outer = rect.size.magnitude * .5f + 4;
            float radius = outer * OpenAmount;
            const int segments = 256;
            var clear = color;
            clear.a = 0;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + direction * radius, OpenAmount == 0 ? color : clear, Vector2.zero);
                mesh.AddVert(center + direction * Mathf.Min(outer, radius + 1.5f), color, Vector2.zero);
                mesh.AddVert(center + direction * outer, color, Vector2.zero);
                if (i == 0) continue;
                int current = i * 3;
                int previous = current - 3;
                mesh.AddTriangle(previous, previous + 1, current + 1);
                mesh.AddTriangle(previous, current + 1, current);
                mesh.AddTriangle(previous + 1, previous + 2, current + 2);
                mesh.AddTriangle(previous + 1, current + 2, current + 1);
            }
        }
    }
}
