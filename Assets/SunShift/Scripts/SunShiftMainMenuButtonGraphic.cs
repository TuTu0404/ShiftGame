using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunShift
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public sealed class SunShiftMainMenuButtonGraphic : MaskableGraphic,
        ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [Range(0, 2), Tooltip("0 开始，1 键盘，2 退出。")] public int icon;
        public TMP_Text label;
        [Tooltip("编辑模式下预览选中状态。")] public bool previewSelected;
        bool selected, hovered, pressed;
        bool lastHighlighted;
        bool Highlighted => (Application.isPlaying ? selected || hovered : previewSelected) &&
            (GetComponent<Button>() == null || GetComponent<Button>().IsInteractable());

        protected override void OnEnable() { base.OnEnable(); Refresh(); }
#if UNITY_EDITOR
        protected override void OnValidate() { base.OnValidate(); Refresh(); }
#endif
        public void Refresh()
        {
            lastHighlighted = Highlighted;
            if (label != null) label.color = Highlighted ? new Color32(104, 49, 17, 255) : new Color32(255, 246, 218, 255);
            SetVerticesDirty();
        }
        void LateUpdate() { if (lastHighlighted != Highlighted) Refresh(); }
        public void OnSelect(BaseEventData data) { selected = true; Refresh(); }
        public void OnDeselect(BaseEventData data) { selected = hovered = pressed = false; Refresh(); }
        public void OnPointerEnter(PointerEventData data)
        {
            if (GetComponent<Button>() != null && !GetComponent<Button>().IsInteractable()) return;
            hovered = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
            Refresh();
        }
        public void OnPointerExit(PointerEventData data) { hovered = false; Refresh(); }
        public void OnPointerDown(PointerEventData data) { pressed = true; Refresh(); }
        public void OnPointerUp(PointerEventData data) { pressed = false; Refresh(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            bool active = Highlighted;
            var rect = GetPixelAdjustedRect();
            var shadow = rect; shadow.position += Vector2.down * 6;
            Round(mesh, shadow, 17, new Color(0, 0, 0, .35f), new Color(0, 0, 0, .35f));
            if (active)
            {
                Round(mesh, Inset(rect, -7), 23, new Color(1, .74f, .27f, .10f), new Color(1, .84f, .4f, .14f));
                Round(mesh, Inset(rect, -3), 19, new Color(1, .8f, .3f, .25f), new Color(1, .9f, .6f, .4f));
            }
            Round(mesh, rect, 16, active ? new Color32(239, 166, 53, 255) : new Color32(127, 94, 68, 255),
                active ? new Color32(255, 251, 201, 255) : new Color32(211, 183, 144, 255));
            Round(mesh, Inset(rect, 3), 13, active ? new Color32(255, 189, 47, 255) : new Color32(49, 29, 20, 255),
                active ? new Color32(255, 219, 96, 255) : new Color32(85, 57, 39, 255));
            var face = Inset(rect, 6);
            Color bottom = active ? new Color32(255, 188, 49, 255) : new Color32(59, 37, 26, 255);
            Color top = active ? new Color32(255, 224, 119, 255) : new Color32(88, 60, 42, 255);
            if (pressed) { bottom *= .9f; top *= .9f; bottom.a = top.a = 1; }
            Round(mesh, face, 10, bottom, top);
            Color ink = new Color32(255, 246, 218, 255);
            float size = Mathf.Min(38, rect.height * .45f);
            var origin = new Vector2(rect.xMin + 46, rect.center.y);
            if (icon == 0)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(origin + new Vector2(-size * .35f, -size * .5f), ink, Vector2.zero);
                mesh.AddVert(origin + new Vector2(-size * .35f, size * .5f), ink, Vector2.zero);
                mesh.AddVert(origin + new Vector2(size * .5f, 0), ink, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
            }
            else if (icon == 1)
            {
                Round(mesh, new Rect(origin.x - 21, origin.y - 15, 42, 30), 4, ink, ink);
                var key = new Color32(113, 82, 58, 255);
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 6; col++)
                        Round(mesh, new Rect(origin.x - 16 + col * 5.6f, origin.y + 2 - row * 8, 3.5f, 5), 1, key, key);
                Round(mesh, new Rect(origin.x - 12, origin.y - 11, 24, 3), 1, key, key);
            }
            else
            {
                Line(mesh, origin + new Vector2(0, -17), origin + new Vector2(17, -17), ink);
                Line(mesh, origin + new Vector2(17, -17), origin + new Vector2(17, 17), ink);
                Line(mesh, origin + new Vector2(17, 17), origin + new Vector2(0, 17), ink);
                Line(mesh, origin + new Vector2(-19, 0), origin + new Vector2(6, 0), ink);
                Line(mesh, origin + new Vector2(-10, -9), origin + new Vector2(-19, 0), ink);
                Line(mesh, origin + new Vector2(-19, 0), origin + new Vector2(-10, 9), ink);
            }
        }

        static Rect Inset(Rect rect, float value)
            => new Rect(rect.x + value, rect.y + value, Mathf.Max(0, rect.width - value * 2), Mathf.Max(0, rect.height - value * 2));
        static void Line(VertexHelper mesh, Vector2 from, Vector2 to, Color color)
        {
            Vector2 side = new Vector2(-(to - from).y, (to - from).x).normalized * 2.4f;
            int i = mesh.currentVertCount;
            mesh.AddVert(from - side, color, Vector2.zero); mesh.AddVert(from + side, color, Vector2.zero);
            mesh.AddVert(to + side, color, Vector2.zero); mesh.AddVert(to - side, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
        }
        static void Round(VertexHelper mesh, Rect rect, float radius, Color bottom, Color top)
        {
            radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * .5f);
            int center = mesh.currentVertCount;
            mesh.AddVert(rect.center, Color.Lerp(bottom, top, .5f), Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                var origin = new Vector2(corner < 2 ? rect.xMax - radius : rect.xMin + radius,
                    corner == 0 || corner == 3 ? rect.yMin + radius : rect.yMax - radius);
                for (int step = 0; step <= 12; step++)
                {
                    float angle = (corner * 90 - 90 + step * 7.5f) * Mathf.Deg2Rad;
                    var point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    mesh.AddVert(point, Color.Lerp(bottom, top, Mathf.InverseLerp(rect.yMin, rect.yMax, point.y)), Vector2.zero);
                    int current = mesh.currentVertCount - 1;
                    if (current > center + 1) mesh.AddTriangle(center, current - 1, current);
                }
            }
            mesh.AddTriangle(center, mesh.currentVertCount - 1, center + 1);
        }
    }
}
