using UnityEngine;
using UnityEngine.UI;

namespace SunShift
{
    public enum SunShiftPhoneApp
    {
        Clock, Settings, Weather, Chat, Browser, Camera, Food, Photos, Fitness, Satellite, Store, Checkpoint
    }

    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SunShiftPhoneIcon : MaskableGraphic
    {
        [SerializeField] SunShiftPhoneApp app;
        [SerializeField] bool locked;

        public void SetLocked(bool value)
        {
            if (locked == value) return;
            locked = value;
            SetVerticesDirty();
        }

        public void SetApp(SunShiftPhoneApp value)
        {
            if (app == value) return;
            app = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (locked)
            {
                Path(mesh, (17, 13), (47, 13), (47, 37), (17, 37), (17, 13));
                Path(mesh, (23, 37), (23, 46), (27, 51), (37, 51), (41, 46), (41, 37));
                Circle(mesh, 32, 27, 3);
                Path(mesh, (32, 24), (32, 20));
                return;
            }
            switch (app)
            {
                case SunShiftPhoneApp.Checkpoint:
                    Path(mesh, (14, 13), (50, 13), (50, 44), (43, 51), (14, 51), (14, 13));
                    Path(mesh, (23, 51), (23, 36), (40, 36), (40, 51));
                    Path(mesh, (23, 25), (30, 19), (42, 30));
                    break;
                case SunShiftPhoneApp.Store:
                    Path(mesh, (14, 14), (50, 14), (50, 44), (14, 44), (14, 14));
                    Path(mesh, (23, 44), (23, 49), (28, 54), (36, 54), (41, 49), (41, 44));
                    Path(mesh, (24, 30), (40, 30));
                    Path(mesh, (32, 22), (32, 38));
                    break;
                case SunShiftPhoneApp.Fitness:
                    Path(mesh, (18, 19), (18, 45), (24, 45), (24, 19), (18, 19));
                    Path(mesh, (40, 19), (40, 45), (46, 45), (46, 19), (40, 19));
                    Path(mesh, (24, 32), (40, 32));
                    break;
                case SunShiftPhoneApp.Satellite:
                    Path(mesh, (23, 15), (43, 15), (43, 42), (23, 42), (23, 15));
                    Path(mesh, (29, 42), (24, 53));
                    Path(mesh, (28, 35), (38, 35));
                    Circle(mesh, 32, 24, 3);
                    Path(mesh, (39, 50), (46, 46), (49, 39));
                    break;
                case SunShiftPhoneApp.Clock:
                    Circle(mesh, 32, 32, 20);
                    Path(mesh, (32, 45), (32, 32), (42, 27));
                    break;
                case SunShiftPhoneApp.Settings:
                    Circle(mesh, 32, 32, 15);
                    Circle(mesh, 32, 32, 6);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        Line(mesh, new Vector2(32, 32) + direction * 16,
                            new Vector2(32, 32) + direction * 23, 5);
                    }
                    break;
                case SunShiftPhoneApp.Weather:
                    Circle(mesh, 25, 41, 10);
                    Path(mesh, (25, 55), (25, 59));
                    Path(mesh, (11, 41), (7, 41));
                    Path(mesh, (15, 51), (11, 55));
                    Path(mesh, (35, 51), (39, 55));
                    Path(mesh, (20, 16), (15, 21), (16, 27), (23, 31), (28, 31),
                        (34, 40), (43, 41), (50, 34), (51, 28), (57, 25), (57, 20),
                        (52, 16), (20, 16));
                    break;
                case SunShiftPhoneApp.Chat:
                    Path(mesh, (26, 27), (22, 27), (14, 23), (15, 31), (10, 38),
                        (12, 46), (19, 51), (31, 51), (39, 46), (41, 41));
                    Path(mesh, (43, 15), (51, 11), (50, 18), (55, 24), (54, 32),
                        (48, 37), (36, 37), (29, 32), (28, 25), (32, 18), (43, 15));
                    Dot(mesh, 21, 40); Dot(mesh, 31, 40);
                    Dot(mesh, 36, 27); Dot(mesh, 46, 27);
                    break;
                case SunShiftPhoneApp.Browser:
                    Path(mesh, (10, 16), (24, 22), (40, 16), (54, 22), (54, 49), (40, 43),
                        (24, 49), (10, 43), (10, 16));
                    Path(mesh, (24, 22), (24, 49));
                    Path(mesh, (40, 16), (40, 43));
                    break;
                case SunShiftPhoneApp.Camera:
                    Path(mesh, (11, 17), (53, 17), (53, 44), (44, 44),
                        (39, 50), (25, 50), (20, 44), (11, 44), (11, 17));
                    Circle(mesh, 32, 31, 9);
                    break;
                case SunShiftPhoneApp.Food:
                    Path(mesh, (15, 24), (20, 16), (44, 16), (49, 24), (50, 41), (14, 41), (15, 24));
                    Path(mesh, (24, 42), (24, 46), (28, 51), (36, 51), (40, 46), (40, 42));
                    Path(mesh, (26, 29), (30, 25), (38, 33));
                    break;
                case SunShiftPhoneApp.Photos:
                    Path(mesh, (12, 17), (52, 17), (52, 47), (12, 47), (12, 17));
                    Circle(mesh, 23, 37, 4);
                    Path(mesh, (13, 20), (24, 29), (32, 23), (42, 35), (51, 26));
                    break;
            }
        }

        void Path(VertexHelper mesh, params (int x, int y)[] points)
        {
            for (int i = 1; i < points.Length; i++)
                Line(mesh, new Vector2(points[i - 1].x, points[i - 1].y),
                    new Vector2(points[i].x, points[i].y), 3.2f);
        }

        void Circle(VertexHelper mesh, float x, float y, float radius)
        {
            const int segments = 28;
            var center = new Vector2(x, y);
            var previous = center + Vector2.right * radius;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                var next = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Line(mesh, previous, next, 3);
                previous = next;
            }
        }

        void Dot(VertexHelper mesh, float x, float y)
        {
            Line(mesh, new Vector2(x - 1.7f, y), new Vector2(x + 1.7f, y), 3.4f);
        }

        void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width)
        {
            var direction = (to - from).normalized;
            var end = direction * width * .22f;
            var side = new Vector2(-direction.y, direction.x) * width * .5f;
            int index = mesh.currentVertCount;
            AddVertex(mesh, from - end - side);
            AddVertex(mesh, from - end + side);
            AddVertex(mesh, to + end + side);
            AddVertex(mesh, to + end - side);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }

        void AddVertex(VertexHelper mesh, Vector2 point)
        {
            var rect = GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.width, rect.height) / 64;
            mesh.AddVert(rect.center + (point - Vector2.one * 32) * scale, color, Vector2.zero);
        }
    }
}
