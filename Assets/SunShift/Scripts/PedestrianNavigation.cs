using UnityEngine;
using UnityEngine.AI;

namespace SunShift
{
    // Authored navigation data, baked in the editor; no scene geometry is generated in Play.
    [DefaultExecutionOrder(-200)]
    public sealed class PedestrianNavigation : MonoBehaviour
    {
        public NavMeshData data;
        NavMeshDataInstance instance;
        void OnEnable() { if(data!=null) instance=NavMesh.AddNavMeshData(data); }
        void OnDisable() { if(instance.valid) instance.Remove(); }
    }
}
