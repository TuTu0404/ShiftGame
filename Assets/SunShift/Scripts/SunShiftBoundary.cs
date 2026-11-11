using UnityEngine;

namespace SunShift
{
    // Marks an invisible trigger volume on the map edge. Vehicles that touch it are removed,
    // so the boundary never shows up in play but still stops anything leaving the city.
    [RequireComponent(typeof(Collider))]
    public sealed class SunShiftBoundary : MonoBehaviour
    {
        public Color gizmoColor = new Color(1f, .35f, .2f, .8f);

        void Reset()
        {
            Collider c = GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
        }

        void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = gizmoColor;
            if (box != null) Gizmos.DrawWireCube(box.center, box.size);
            else Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
            Gizmos.matrix = previous;
        }
    }
}
