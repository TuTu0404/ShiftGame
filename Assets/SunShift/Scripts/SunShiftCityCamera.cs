using UnityEngine;
using Unity.Cinemachine;

namespace SunShift
{
    // Input only. Cinemachine owns all camera position, rotation, damping and blending.
    public sealed class SunShiftCityCamera : MonoBehaviour
    {
        public CinemachineCamera followCamera;
        public CinemachineCamera overviewCamera;
        public float playSize=10.5f;
        public float overviewSize=44;
        public bool overview;
        // Runtime view size is fixed: the scroll wheel, the zoom keys and the Tab overview toggle are all disabled.
        void Start(){overview=false;Apply();}
        public void Apply()
        {
            if(followCamera==null||overviewCamera==null)return;
            followCamera.Priority=overview?10:20;
            overviewCamera.Priority=overview?20:10;
            followCamera.Lens.OrthographicSize=playSize;
            overviewCamera.Lens.OrthographicSize=overviewSize;
        }
    }
}
