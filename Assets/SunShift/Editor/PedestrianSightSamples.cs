using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    internal static class PedestrianSightSamples
    {
        const int Rings = 4;
        static readonly List<RaycastHit> visibleGround = new List<RaycastHit>(60);
        static PedestrianController lastPerson;
        static RatThreatTarget lastRat;
        static float lastRadius;
        static double refreshAt;

        internal static void Draw(PedestrianController person, RatThreatTarget rat)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            if (!person || !person.isActiveAndEnabled || !rat || !rat.isActiveAndEnabled ||
                !rat.city || !rat.requireLineOfSight || rat.detectionRadius <= 0f) return;

            float radius = rat.detectionRadius;
            double now = EditorApplication.timeSinceStartup;
            if (lastPerson != person || lastRat != rat || lastRadius != radius || now >= refreshAt)
            {
                Sample(person.transform.position, rat, radius);
                lastPerson = person;
                lastRat = rat;
                lastRadius = radius;
                refreshAt = now + .12;
            }

            Color previousColor = Handles.color;
            var previousDepth = Handles.zTest;
            try
            {
                Handles.zTest = CompareFunction.LessEqual;
                Handles.color = new Color(.2f, .84f, .43f, .52f);
                float dotRadius = Mathf.Min(.16f, radius * .015f);
                foreach (var ground in visibleGround)
                    Handles.DrawSolidDisc(ground.point + ground.normal * .045f, ground.normal, dotRadius);
            }
            finally
            {
                Handles.color = previousColor;
                Handles.zTest = previousDepth;
            }
        }

        static void Sample(Vector3 observer, RatThreatTarget rat, float radius)
        {
            visibleGround.Clear();
            Vector3 eye = RatThreatTarget.SightOrigin(observer);
            Vector3 targetOffset = rat.SightTarget - rat.transform.position;
            for (int ring = 1; ring <= Rings; ring++)
            {
                int count = 6 * ring;
                float distance = radius * (ring - .5f) / Rings;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + .5f * (ring % 2)) * (2f * Mathf.PI / count);
                    Vector3 sample = observer + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                    if (!rat.city.TryGround(sample, out var ground)) continue;
                    if ((ground.point - observer).sqrMagnitude > radius * radius) continue;
                    if (!rat.city.HasSightObstacle(eye, ground.point + targetOffset, out _))
                        visibleGround.Add(ground);
                }
            }
        }
    }
}
